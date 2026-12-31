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

public class GespraechLesestandTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static GespraechLesestandTests()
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
            "DROP TABLE IF EXISTS konto_voreinstellung CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, beitrag, konto_extern, konto_rolle, rolle, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort CASCADE;");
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

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(Guid ortId, Guid kontoId)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = DateTimeOffset.UtcNow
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
        TestAnwendung app, Guid ortId, string email, bool bestaetigt = true)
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

        if (bestaetigt)
        {
            await using var connection = new NpgsqlConnection(ConnectionString());
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
                new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });
        }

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
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookie,
            new { anKontoId }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("kontaktanfrageId").GetGuid();
    }

    private static async Task<Guid> GespraechStartenAsync(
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

    private static async Task<Guid> NachrichtSendenAsync(
        TestAnwendung app, string cookie, Guid gespraechId, string text, string schluessel)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookie,
            new { text, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("nachrichtId").GetGuid();
    }

    private static async Task<JsonElement> GespraechEintragAsync(
        TestAnwendung app, string cookie, Guid gespraechId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("gespraechId").GetGuid() == gespraechId)
            .Clone();
    }

    [Fact]
    public async Task UngelesenZaehltFremdeNachrichtenUndLiefertVorschau()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        await connection.ExecuteAsync(
            "UPDATE konto SET anzeigename = @Name WHERE konto_id = @Id;",
            new { Name = "Bernd", Id = b });

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, b);
        await NachrichtSendenAsync(app, cookieB, gespraechId, "Erste Nachricht", "s-1");
        await NachrichtSendenAsync(app, cookieB, gespraechId, "Zweite Nachricht", "s-2");

        var eintrag = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal(2, eintrag.GetProperty("ungelesen").GetInt32());
        Assert.Equal("Zweite Nachricht", eintrag.GetProperty("letzteNachricht").GetString());
        Assert.NotEqual(JsonValueKind.Null, eintrag.GetProperty("letzteNachrichtAm").ValueKind);
        Assert.Equal("Bernd", eintrag.GetProperty("titel").GetString());
    }

    [Fact]
    public async Task EigeneNachrichtZaehltNichtMit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, b);
        await NachrichtSendenAsync(app, cookieA, gespraechId, "Eigene Nachricht", "s-1");
        await NachrichtSendenAsync(app, cookieB, gespraechId, "Fremde Nachricht", "s-2");

        var eintrag = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal(1, eintrag.GetProperty("ungelesen").GetInt32());
    }

    [Fact]
    public async Task GeloeschteNachrichtZaehltNichtUndIstKeineVorschau()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, b);
        var nachrichtId = await NachrichtSendenAsync(app, cookieB, gespraechId, "Wird geloescht", "s-1");
        var loeschen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/nachrichten/{nachrichtId}", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        var eintrag = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal(0, eintrag.GetProperty("ungelesen").GetInt32());
        Assert.Equal(JsonValueKind.Null, eintrag.GetProperty("letzteNachricht").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, eintrag.GetProperty("letzteNachrichtAm").ValueKind);
    }

    [Fact]
    public async Task GelesenMarkierenSetztLesestandIdempotentUndNurVorwaerts()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, b);
        await NachrichtSendenAsync(app, cookieB, gespraechId, "Hallo", "s-1");

        var vorher = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal(1, vorher.GetProperty("ungelesen").GetInt32());

        var gelesen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/gelesen", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, gelesen.StatusCode);

        var nachher = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal(0, nachher.GetProperty("ungelesen").GetInt32());

        // Erneuter Aufruf ist idempotent.
        var wiederholt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/gelesen", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, wiederholt.StatusCode);

        // Eine schon gesetzte Zeit faellt nicht zurueck.
        var zukunft = DateTimeOffset.UtcNow.AddHours(1);
        await connection.ExecuteAsync(
            "UPDATE gespraech_teilnehmer SET zuletzt_gelesen_am = @Zeit WHERE gespraech_id = @G AND konto_id = @K AND gueltig_bis IS NULL;",
            new { Zeit = zukunft, G = gespraechId, K = a });
        var nochmal = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/gelesen", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, nochmal.StatusCode);
        var gespeichert = await connection.ExecuteScalarAsync<DateTimeOffset>(
            "SELECT zuletzt_gelesen_am FROM gespraech_teilnehmer WHERE gespraech_id = @G AND konto_id = @K AND gueltig_bis IS NULL;",
            new { G = gespraechId, K = a });
        Assert.True(gespeichert >= zukunft);
    }

    [Fact]
    public async Task GelesenMarkierenFremdUndUnbekanntIst404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, b);

        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/gelesen", cookieC));
        Assert.Equal(HttpStatusCode.NotFound, fremd.StatusCode);

        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{Guid.NewGuid()}/gelesen", cookieA));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task GelesenMarkierenOhneBestaetigungIst403UndOhneSitzung401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);

        var ohneSitzung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{Guid.NewGuid()}/gelesen", null));
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var unbestaetigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{Guid.NewGuid()}/gelesen", cookieUnbestaetigt));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigt.StatusCode);
    }

    [Fact]
    public async Task GruppenraumTraegtTitelDerInitiative()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var initiativeId = Guid.NewGuid();
        var gespraechId = Guid.NewGuid();
        var jetzt = DateTimeOffset.UtcNow;
        await connection.ExecuteAsync(
            """
            INSERT INTO initiative (initiative_id, ursprung_beitrag_id, titel, ziel, zustand, leitung_konto_id, erstellt_am)
            VALUES (@InitiativeId, @BeitragId, 'Gartenprojekt', 'Ziel', 'aktiv', @Leitung, @Jetzt);
            INSERT INTO gespraech (gespraech_id, art, initiative_id, zustand, erstellt_am)
            VALUES (@GespraechId, 'gruppe', @InitiativeId, 'aktiv', @Jetzt);
            INSERT INTO gespraech_teilnehmer (gespraech_id, konto_id, rolle, gueltig_von)
            VALUES (@GespraechId, @KontoId, 'mitglied', @Jetzt);
            """,
            new
            {
                InitiativeId = initiativeId,
                BeitragId = beitragId,
                Leitung = a,
                GespraechId = gespraechId,
                KontoId = a,
                Jetzt = jetzt
            });

        var eintrag = await GespraechEintragAsync(app, cookieA, gespraechId);
        Assert.Equal("Gartenprojekt", eintrag.GetProperty("titel").GetString());
    }
}
