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

public class HilfeEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static HilfeEndpunktTests()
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

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(
        Guid ortId, Guid kontoId, bool veroeffentlicht = true)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = veroeffentlicht
                ? BeitragRegeln.ZustandVeroeffentlicht
                : BeitragRegeln.ZustandEntwurf,
            VeroeffentlichungsStatus = veroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = veroeffentlicht ? DateTimeOffset.UtcNow : null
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

    private static async Task<Guid> HilfegesuchEroeffnenAsync(
        TestAnwendung app, string cookie, Guid beitragId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/hilfegesuch", cookie,
            new { hinweis = "Brauche Hilfe beim Tragen." }));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("hilfegesuchId").GetGuid();
    }

    [Fact]
    public async Task EroeffnenUndOffeneListe()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var entwurfA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a, veroeffentlicht: false);

        // Eigener, veroeffentlichter Beitrag: 201.
        var id = await HilfegesuchEroeffnenAsync(app, cookieA, beitragA, HttpStatusCode.Created);

        // Zweiter Aufruf: 200 mit demselben Hilfegesuch, keine zweite Zeile.
        var zweite = await HilfegesuchEroeffnenAsync(app, cookieA, beitragA, HttpStatusCode.OK);
        Assert.Equal(id, zweite);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM hilfegesuch WHERE beitrag_id = @B;", new { B = beitragA });
        Assert.Equal(1, anzahl);

        // Fremder Beitrag: 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/hilfegesuch", cookieB,
            new { hinweis = "Fremd." }));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Unveroeffentlichter eigener Beitrag: 403.
        var entwurf = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{entwurfA}/hilfegesuch", cookieA,
            new { hinweis = "Entwurf." }));
        Assert.Equal(HttpStatusCode.Forbidden, entwurf.StatusCode);

        // Offene Liste: nur stand = gesucht erscheint.
        var offen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/hilfegesuche", cookieB));
        Assert.Equal(HttpStatusCode.OK, offen.StatusCode);
        Assert.Contains(id.ToString(), await offen.Content.ReadAsStringAsync());

        // Stand auf hilfe_gefunden: verschwindet aus der offenen Liste (Gegenprobe).
        var gefunden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{id}", cookieA,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.OK, gefunden.StatusCode);

        var offenDanach = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/hilfegesuche", cookieB));
        Assert.Equal(HttpStatusCode.OK, offenDanach.StatusCode);
        Assert.DoesNotContain(id.ToString(), await offenDanach.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StandSetzenNurSuchendePersonUndUebergaenge()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var id = await HilfegesuchEroeffnenAsync(app, cookieA, beitragA);

        // Ein Dritter: 403.
        var dritter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{id}", cookieC,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.Forbidden, dritter.StatusCode);

        // Unzulaessiger Uebergang gesucht -> erledigt: 409.
        var unzulaessig = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{id}", cookieA,
            new { stand = HilfeRegeln.StandErledigt }));
        Assert.Equal(HttpStatusCode.Conflict, unzulaessig.StatusCode);

        // Zulaessig: gesucht -> hilfe_gefunden -> erledigt; geschlossen_am gesetzt.
        var gefunden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{id}", cookieA,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.OK, gefunden.StatusCode);

        var erledigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{id}", cookieA,
            new { stand = HilfeRegeln.StandErledigt }));
        Assert.Equal(HttpStatusCode.OK, erledigt.StatusCode);

        var geschlossen = await connection.ExecuteScalarAsync<bool>(
            "SELECT geschlossen_am IS NOT NULL FROM hilfegesuch WHERE hilfegesuch_id = @Id;", new { Id = id });
        Assert.True(geschlossen);

        // Unbekanntes Hilfegesuch: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{Guid.NewGuid()}", cookieA,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task ZusageUndZusageliste()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        // Neu: 201.
        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/zusagen", cookieB));
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteJson = await erste.Content.ReadAsStringAsync();
        using var ersteDok = JsonDocument.Parse(ersteJson);
        var zusageId = ersteDok.RootElement.GetProperty("zusageId").GetGuid();

        // Doppelte Betoetigung: 200, keine zweite Zusage.
        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/zusagen", cookieB));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
            new { B = beitragA, K = b });
        Assert.Equal(1, anzahl);

        // Ruecknahme: 204, wiederholt 204.
        var zurueck = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragA}/zusagen", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, zurueck.StatusCode);
        var zurueckWiederholt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragA}/zusagen", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, zurueckWiederholt.StatusCode);

        // Erneutes Zusagen reaktiviert dieselbe Zeile.
        var reaktiviert = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/zusagen", cookieB));
        Assert.Equal(HttpStatusCode.OK, reaktiviert.StatusCode);
        var reaktiviertJson = await reaktiviert.Content.ReadAsStringAsync();
        using var reaktiviertDok = JsonDocument.Parse(reaktiviertJson);
        Assert.Equal(zusageId, reaktiviertDok.RootElement.GetProperty("zusageId").GetGuid());
        var anzahlDanach = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
            new { B = beitragA, K = b });
        Assert.Equal(1, anzahlDanach);

        // Zusageliste: Verfasser 200 mit Liste; Dritter 403 (Gegenprobe).
        var listeA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}/zusagen", cookieA));
        Assert.Equal(HttpStatusCode.OK, listeA.StatusCode);
        Assert.Contains(zusageId.ToString(), await listeA.Content.ReadAsStringAsync());

        var listeC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}/zusagen", cookieC));
        Assert.Equal(HttpStatusCode.Forbidden, listeC.StatusCode);
    }

    [Fact]
    public async Task OhneSitzungUndOhneBestaetigteOrtszugehoerigkeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        // Ohne Sitzung: 401.
        var ohneSitzungPost = await app.Client.PostAsJsonAsync(
            $"{Basis}/beitraege/{Guid.NewGuid()}/hilfegesuch", new { hinweis = "x" });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzungPost.StatusCode);
        var ohneSitzungListe = await app.Client.GetAsync($"{Basis}/hilfegesuche");
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzungListe.StatusCode);

        // Unbestaetigte Ortszugehoerigkeit: Schreibvorgaenge 403.
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        var eroeffnen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/hilfegesuch", cookieUnbestaetigt,
            new { hinweis = "x" }));
        Assert.Equal(HttpStatusCode.Forbidden, eroeffnen.StatusCode);

        var zusagen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/zusagen", cookieUnbestaetigt));
        Assert.Equal(HttpStatusCode.Forbidden, zusagen.StatusCode);

        var zuruecknehmen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragA}/zusagen", cookieUnbestaetigt));
        Assert.Equal(HttpStatusCode.Forbidden, zuruecknehmen.StatusCode);

        var stand = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{Guid.NewGuid()}", cookieUnbestaetigt,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.Forbidden, stand.StatusCode);
    }

    [Fact]
    public void KeinRwiZugriffInHilfeEndpunkten()
    {
        var felder = typeof(HilfeEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task EroeffnenLiefertEchteZeitpunkte()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        // Beispiel: POST -> 201, echte Zeitpunkte, stimmen mit der Zeile ueberein.
        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/hilfegesuch", cookieA,
            new { hinweis = "Brauche Hilfe." }));
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteJson = await erste.Content.ReadAsStringAsync();
        using var ersteDok = JsonDocument.Parse(ersteJson);
        var hilfegesuchId = ersteDok.RootElement.GetProperty("hilfegesuchId").GetGuid();
        var eroeffnetAm = ersteDok.RootElement.GetProperty("eroeffnetAm").GetDateTimeOffset();
        var standGeaendertAm = ersteDok.RootElement.GetProperty("standGeaendertAm").GetDateTimeOffset();
        Assert.NotEqual(default(DateTimeOffset), eroeffnetAm);
        Assert.NotEqual(default(DateTimeOffset), standGeaendertAm);

        var zeile = await connection.QuerySingleAsync<HilfegesuchEintrag>(
            "SELECT * FROM hilfegesuch WHERE hilfegesuch_id = @Id;", new { Id = hilfegesuchId });
        Assert.Equal(zeile.EroeffnetAm, eroeffnetAm);
        Assert.Equal(zeile.StandGeaendertAm, standGeaendertAm);

        // Zweiter Aufruf -> 200, derselbe hilfegesuchId und dieselben Zeitpunkte.
        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/hilfegesuch", cookieA,
            new { hinweis = "Brauche Hilfe." }));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var zweiteJson = await zweite.Content.ReadAsStringAsync();
        using var zweiteDok = JsonDocument.Parse(zweiteJson);
        Assert.Equal(hilfegesuchId, zweiteDok.RootElement.GetProperty("hilfegesuchId").GetGuid());
        Assert.Equal(eroeffnetAm, zweiteDok.RootElement.GetProperty("eroeffnetAm").GetDateTimeOffset());
        Assert.Equal(standGeaendertAm, zweiteDok.RootElement.GetProperty("standGeaendertAm").GetDateTimeOffset());

        // Gegenbeispiel: fremder Beitrag -> 403 kein_recht.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragA}/hilfegesuch", cookieB,
            new { hinweis = "Fremd." }));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);
        Assert.Contains("kein_recht", await fremd.Content.ReadAsStringAsync());
    }
}
