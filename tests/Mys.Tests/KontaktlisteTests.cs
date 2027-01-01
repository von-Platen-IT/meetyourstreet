using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// Prüfungen WP-13-07: Kontaktliste und idempotentes Öffnen des Einzelgesprächs
/// (datastructure.md § 60, uistructure.md A17, E-MYS-195).
/// </summary>
public class KontaktlisteTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static KontaktlisteTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestVersandNaht : IVersandNaht
    {
        public List<VersandAuftrag> Auftraege { get; } = new();

        public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
        {
            Auftraege.Add(auftrag);
            return Task.CompletedTask;
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IVersandNaht>();
                    services.AddSingleton<IVersandNaht>(Naht);
                });
            });

            Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
        }
    }

    private static string ConnectionString()
    {
        return Environment.GetEnvironmentVariable("MYS_TEST_CONNECTION")
            ?? throw new InvalidOperationException("MYS_TEST_CONNECTION fehlt.");
    }

    private static MysDb Db() => new(ConnectionString());

    private static string Schema()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mys.Tests.mys-schema.sql")
            ?? throw new InvalidOperationException("Schema-Ressource fehlt.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task SchemaAnwendenAsync(NpgsqlConnection connection)
    {
        await connection.ExecuteAsync(
                        "DROP TABLE IF EXISTS konto_verbundenheit, konto_voreinstellung CASCADE; DROP TABLE IF EXISTS ort_lesestand CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, leihangebot, beitrag_hashtag, beitrag_lesung, hashtag, beitrag, konto_extern, konto_rolle, rolle, rwi_knoten_nachhol, rwi_nachhol, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort, gruppe_mitglied, gruppe CASCADE;");
        await connection.ExecuteAsync("DROP FUNCTION IF EXISTS mys_ort_plz_land_pruefen() CASCADE;");
        await connection.ExecuteAsync(Schema());
    }

    private static async Task<Guid> OrtAnlegenAsync(string geonamesId = "2813786", string name = "Wassenberg")
    {
        var repository = new OrtRepository(Db());
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = "DE",
            Name = name,
            NameNormalisiert = name.ToLowerInvariant(),
            FeatureClass = "P",
            FeatureCode = "PPL",
            AnkerLat = 51.09,
            AnkerLon = 6.15,
            RasterZelle = Rasterzelle.Berechne(51.09, 6.15),
            UmkreisM = 8000,
            GueltigVon = DateTimeOffset.UtcNow,
            ZuletztGesehenAm = DateTimeOffset.UtcNow
        });
    }

    private static string? LeseSitzungCookie(HttpResponseMessage antwort)
    {
        if (!antwort.Headers.TryGetValues("Set-Cookie", out var werte))
        {
            return null;
        }

        foreach (var wert in werte)
        {
            if (wert.StartsWith("mys_sitzung=", StringComparison.Ordinal))
            {
                var ende = wert.IndexOf(';');
                var paar = ende >= 0 ? wert[..ende] : wert;
                return paar["mys_sitzung=".Length..];
            }
        }

        return null;
    }

    private static HttpRequestMessage MitCookie(HttpMethod methode, string pfad, string? cookie, object? body = null)
    {
        var request = new HttpRequestMessage(methode, pfad);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"mys_sitzung={cookie}");
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static async Task<(Guid KontoId, string Cookie)> RegistriereUndMeldeAnAsync(
        TestAnwendung app, Guid ortId, string email)
    {
        var registrierung = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var json = await registrierung.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();

        var token = app.Naht.Auftraege.Last().Token;
        var bestaetigung = await app.Client.PostAsJsonAsync($"{KontoBasis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
            new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        return (kontoId, cookie!);
    }

    private static async Task<Guid> KontaktanfrageStellenAsync(
        TestAnwendung app, string cookie, Guid anKontoId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookie, new { anKontoId }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("kontaktanfrageId").GetGuid();
    }

    private static async Task<Guid> KontaktAnnehmenAsync(
        TestAnwendung app, string cookieA, string cookieB, Guid b)
    {
        var anfrageId = await KontaktanfrageStellenAsync(app, cookieA, b);
        var angenommen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, angenommen.StatusCode);
        var json = await angenommen.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("gespraechId").GetGuid();
    }

    private static async Task<JsonElement> KontakteLesenAsync(TestAnwendung app, string cookie)
    {
        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/kontakte", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public async Task Leere_Liste_und_ohne_Sitzung_401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var ohneSitzung = await app.Client.GetAsync($"{Basis}/kontakte");
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);
        var ohneSitzungGespraech = await app.Client.PostAsync(
            $"{Basis}/kontakte/{Guid.NewGuid()}/gespraech", null);
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzungGespraech.StatusCode);

        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var daten = await KontakteLesenAsync(app, cookieA);
        Assert.Empty(daten.GetProperty("kontakte").EnumerateArray());
        Assert.False(daten.GetProperty("hatMehr").GetBoolean());
    }

    [Fact]
    public async Task Angenommene_Anfrage_ergibt_genau_einen_Kontakt_in_beiden_Richtungen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (c, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");
        var (d, cookieD) = await RegistriereUndMeldeAnAsync(app, ortId, "d@example.de");
        var (e, _) = await RegistriereUndMeldeAnAsync(app, ortId, "e@example.de");

        var gespraechId = await KontaktAnnehmenAsync(app, cookieA, cookieB, b);

        // Offen, abgelehnt und zurueckgezogen erscheinen nicht.
        await KontaktanfrageStellenAsync(app, cookieA, c);
        var abgelehnt = await KontaktanfrageStellenAsync(app, cookieA, d);
        var ablehnen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{abgelehnt}/ablehnen", cookieD));
        Assert.Equal(HttpStatusCode.OK, ablehnen.StatusCode);
        var zurueck = await KontaktanfrageStellenAsync(app, cookieA, e);
        var zurueckziehen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{zurueck}/zurueckziehen", cookieA));
        Assert.Equal(HttpStatusCode.OK, zurueckziehen.StatusCode);

        var listeA = await KontakteLesenAsync(app, cookieA);
        var kontaktA = Assert.Single(listeA.GetProperty("kontakte").EnumerateArray());
        Assert.Equal(b, kontaktA.GetProperty("kontoId").GetGuid());
        Assert.Equal(gespraechId, kontaktA.GetProperty("gespraechId").GetGuid());
        Assert.True(kontaktA.GetProperty("schreibbar").GetBoolean());
        Assert.False(kontaktA.GetProperty("gesperrtVonGegenueber").GetBoolean());

        var listeB = await KontakteLesenAsync(app, cookieB);
        var kontaktB = Assert.Single(listeB.GetProperty("kontakte").EnumerateArray());
        Assert.Equal(a, kontaktB.GetProperty("kontoId").GetGuid());
        Assert.Equal(gespraechId, kontaktB.GetProperty("gespraechId").GetGuid());
    }

    [Fact]
    public async Task Gespraech_oeffnen_ist_idempotent_und_nicht_Kontakt_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (c, _) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var gespraechId = await KontaktAnnehmenAsync(app, cookieA, cookieB, b);

        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontakte/{b}/gespraech", cookieA));
        Assert.Equal(HttpStatusCode.OK, erste.StatusCode);
        var ersteJson = await erste.Content.ReadAsStringAsync();
        using var ersteDok = JsonDocument.Parse(ersteJson);
        Assert.Equal(gespraechId, ersteDok.RootElement.GetProperty("gespraechId").GetGuid());

        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontakte/{b}/gespraech", cookieA));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var zweiteJson = await zweite.Content.ReadAsStringAsync();
        using var zweiteDok = JsonDocument.Parse(zweiteJson);
        Assert.Equal(gespraechId, zweiteDok.RootElement.GetProperty("gespraechId").GetGuid());

        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech WHERE kontaktanfrage_id IS NOT NULL;");
        Assert.Equal(1L, anzahl);

        // Kein angenommener Kontakt: 404.
        var keinKontakt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontakte/{c}/gespraech", cookieA));
        Assert.Equal(HttpStatusCode.NotFound, keinKontakt.StatusCode);
    }

    [Fact]
    public async Task Sperre_wirkt_auf_Liste_und_Gespraech_oeffnen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        await KontaktAnnehmenAsync(app, cookieA, cookieB, b);

        var sperren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieA, new { blockiertesKontoId = b }));
        Assert.Equal(HttpStatusCode.Created, sperren.StatusCode);

        var listeA = await KontakteLesenAsync(app, cookieA);
        var kontaktA = Assert.Single(listeA.GetProperty("kontakte").EnumerateArray());
        Assert.False(kontaktA.GetProperty("schreibbar").GetBoolean());
        Assert.False(kontaktA.GetProperty("gesperrtVonGegenueber").GetBoolean());

        var listeB = await KontakteLesenAsync(app, cookieB);
        var kontaktB = Assert.Single(listeB.GetProperty("kontakte").EnumerateArray());
        Assert.False(kontaktB.GetProperty("schreibbar").GetBoolean());
        Assert.True(kontaktB.GetProperty("gesperrtVonGegenueber").GetBoolean());

        var gespraech = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontakte/{b}/gespraech", cookieA));
        Assert.Equal(HttpStatusCode.Forbidden, gespraech.StatusCode);
    }
}
