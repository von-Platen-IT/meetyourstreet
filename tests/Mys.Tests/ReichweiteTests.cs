using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// Reichweite eines Beitrags (E-MYS-158, WP-12-14): Spalte beitrag.kreis, Herkunft aus der
/// Konto-Voreinstellung, serverseitiger Filter in Liste und Suche und die ausdrueckliche
/// Grenze, dass die Adresse weiterhin offen bleibt (kein Zugriffsschutz).
/// </summary>
public class ReichweiteTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static ReichweiteTests()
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

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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
                    services.RemoveAll<IRwiZugriff>();
                    services.AddSingleton<IRwiZugriff>(new TestRwiZugriff());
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

    private static async Task<Guid> BeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        string text,
        string kreis,
        DateTimeOffset? veroeffentlichtAm = null)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Kreis = kreis,
            Text = text,
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = veroeffentlichtAm ?? DateTimeOffset.UtcNow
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
        TestAnwendung app, Guid ortId, string email, string anzeigename)
    {
        var registrierung = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename, ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var json = await registrierung.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();

        var token = app.Naht.Auftraege.Last().Token;
        var bestaetigung = await app.Client.PostAsJsonAsync($"{KontoBasis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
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

    private static async Task<List<Guid>> PinnwandIdsAsync(TestAnwendung app, string? cookie, Guid ortId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege?ort_id={ortId}&limit=50", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
    }

    private static async Task<List<Guid>> SucheIdsAsync(TestAnwendung app, string? cookie, Guid ortId, string q)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/suche?q={Uri.EscapeDataString(q)}&ort_id={ortId}", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("treffer").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
    }

    [Fact]
    public async Task SpalteKreisVorhandenMitVorgabewertNachbarschaft()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var spalte = await connection.QuerySingleOrDefaultAsync<(string? Default, string? Nullable, string? Typ)>(
            """
            SELECT column_default AS "Default", is_nullable AS "Nullable", data_type AS "Typ"
            FROM information_schema.columns
            WHERE table_name = 'beitrag' AND column_name = 'kreis';
            """);

        Assert.NotNull(spalte.Default);
        Assert.Contains("nachbarschaft", spalte.Default);
        Assert.Equal("NO", spalte.Nullable);
        Assert.Equal("text", spalte.Typ);
    }

    [Fact]
    public async Task BeitragUebernimmtHeimatortAusDerVoreinstellung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var patch = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{KontoBasis}/voreinstellungen", cookie,
            new { empfaengerkreis = "heimatort" }));
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        var anlegen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text = "Ein Beitrag mit Reichweite Heimatort.", art = "Nachricht", idempotenz_schluessel = "r-1" }));
        Assert.Equal(HttpStatusCode.Created, anlegen.StatusCode);

        using var dokument = JsonDocument.Parse(await anlegen.Content.ReadAsStringAsync());
        var beitragId = dokument.RootElement.GetProperty("beitrag_id").GetGuid();
        Assert.Equal("heimatort", dokument.RootElement.GetProperty("kreis").GetString());

        var gespeichert = await connection.ExecuteScalarAsync<string>(
            "SELECT kreis FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal("heimatort", gespeichert);
    }

    [Fact]
    public async Task FilterZeigtFremdemOrtNurNachbarschaftInListeUndSuche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Orsbeck");

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortB, "bernd@example.de", "Bernd");

        var heimatortBeitrag = await BeitragAnlegenAsync(
            ortB, berndId, "Reichweitentest Heimatort aus Ort B.", "heimatort");
        var nachbarschaftBeitrag = await BeitragAnlegenAsync(
            ortB, berndId, "Reichweitentest Nachbarschaft aus Ort B.", "nachbarschaft");

        // Anna (Heimatort A) sieht in Ort B nur den nachbarschaft-Beitrag.
        var listeAnna = await PinnwandIdsAsync(app, annaCookie, ortB);
        Assert.Contains(nachbarschaftBeitrag, listeAnna);
        Assert.DoesNotContain(heimatortBeitrag, listeAnna);

        var sucheAnna = await SucheIdsAsync(app, annaCookie, ortB, "Reichweitentest");
        Assert.Contains(nachbarschaftBeitrag, sucheAnna);
        Assert.DoesNotContain(heimatortBeitrag, sucheAnna);

        // Im eigenen Heimatort A zeigt Anna beide Werte (hier: beide Beitraege in A).
        var heimatortInA = await BeitragAnlegenAsync(
            ortA, annaId, "Reichweitentest Heimatort in A.", "heimatort");
        var nachbarschaftInA = await BeitragAnlegenAsync(
            ortA, annaId, "Reichweitentest Nachbarschaft in A.", "nachbarschaft");
        var listeEigenerOrt = await PinnwandIdsAsync(app, annaCookie, ortA);
        Assert.Contains(heimatortInA, listeEigenerOrt);
        Assert.Contains(nachbarschaftInA, listeEigenerOrt);

        // Gast bleibt ungefiltert und sieht in Ort B beide Beitraege.
        var listeGast = await PinnwandIdsAsync(app, null, ortB);
        Assert.Contains(heimatortBeitrag, listeGast);
        Assert.Contains(nachbarschaftBeitrag, listeGast);
    }

    [Fact]
    public async Task HeimatortBeitragBleibtAlsGastUeberAdresseLesbar()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Orsbeck");

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortB, "bernd@example.de", "Bernd");

        var heimatortBeitrag = await BeitragAnlegenAsync(
            ortB, berndId, "Reichweitentest Heimatort bleibt offen.", "heimatort");

        // Kein Zugriffsschutz: die Adresse bleibt fuer Gaeste mit 200 lesbar.
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{heimatortBeitrag}", null));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
    }
}
