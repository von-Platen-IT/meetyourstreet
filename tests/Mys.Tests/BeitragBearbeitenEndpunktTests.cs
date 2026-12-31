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

public class BeitragBearbeitenEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";
    private const string NeuerText = "Ein berichtigter Aushang fuer den Ort.";

    static BeitragBearbeitenEndpunktTests()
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

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly Func<RwiKarte, RwiKartenAnlage> _anlage;
        private readonly RwiWiderrufErgebnis _widerruf;

        public RwiDoppel(
            Func<RwiKarte, RwiKartenAnlage> anlage,
            RwiWiderrufErgebnis widerruf)
        {
            _anlage = anlage;
            _widerruf = widerruf;
        }

        public int AnzahlKartenAnlage { get; private set; }
        public int AnzahlKartenWiderruf { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            AnzahlKartenAnlage++;
            return Task.FromResult(_anlage(karte));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            AnzahlKartenWiderruf++;
            return Task.FromResult(_widerruf);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public RwiDoppel Rwi { get; }
        public HttpClient Client { get; }

        public TestAnwendung(
            string connectionString,
            Func<RwiKarte, RwiKartenAnlage>? rwiAnlage = null,
            RwiWiderrufErgebnis widerruf = RwiWiderrufErgebnis.Bestaetigt)
        {
            Rwi = new RwiDoppel(
                rwiAnlage ?? (_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid())),
                widerruf);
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
                    services.AddSingleton<IRwiZugriff>(Rwi);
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
                        "DROP TABLE IF EXISTS konto_voreinstellung CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, beitrag, konto_extern, konto_rolle, rolle, rwi_nachhol, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort CASCADE;");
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

    private static async Task<HttpResponseMessage> AushangAnlegenAsync(
        TestAnwendung app, string? cookie, string? text, string? art, string? schluessel)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = schluessel }));
    }

    private static async Task<Guid> LeseBeitragIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<HttpResponseMessage> BearbeitenAsync(
        TestAnwendung app, string? cookie, Guid beitragId, string? text)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookie, new { text }));
    }

    private static async Task<HttpResponseMessage> LoeschenAsync(
        TestAnwendung app, string? cookie, Guid beitragId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragId}", cookie));
    }

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(
        TestAnwendung app, string cookie, string schluessel)
    {
        var antwort = await AushangAnlegenAsync(app, cookie, GueltigerText, "Nachricht", schluessel);
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        return await LeseBeitragIdAsync(antwort);
    }

    [Fact]
    public async Task Bearbeiten_eigener_Beitrag_200_und_fremder_403()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookieA, "schluessel-1");
        var repository = new BeitragRepository(Db());
        var vorher = await repository.LesenAsync(beitragId);

        // Gegenbeispiel: fremder Beitrag -> 403, Text unveraendert.
        var fremd = await BearbeitenAsync(app, cookieB, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);
        var nachFremd = await repository.LesenAsync(beitragId);
        Assert.Equal(GueltigerText, nachFremd!.Text);
        Assert.Null(nachFremd.BearbeitetAm);

        // Beispiel: eigener Beitrag -> 200; Text geaendert, bearbeitet_am/zuletzt_geaendert_am gesetzt,
        // Zustand bleibt veroeffentlicht, Kennungen unveraendert.
        var eigen = await BearbeitenAsync(app, cookieA, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, eigen.StatusCode);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(NeuerText, gelesen!.Text);
        Assert.NotNull(gelesen.BearbeitetAm);
        Assert.True(gelesen.ZuletztGeaendertAm >= vorher!.ZuletztGeaendertAm);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen.Zustand);
        Assert.Equal(vorher.BeitragId, gelesen.BeitragId);
        Assert.Equal(vorher.RwiKennung, gelesen.RwiKennung);
        Assert.Equal(vorher.RwiAdresse, gelesen.RwiAdresse);
    }

    [Fact]
    public async Task Bearbeiten_wiederholt_gleicher_Text_bearbeitet_am_unveraendert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");
        var repository = new BeitragRepository(Db());

        var erster = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, erster.StatusCode);
        var nachErstem = await repository.LesenAsync(beitragId);

        // Beispiel: gleicher Text -> 200, bearbeitet_am unveraendert.
        var zweiter = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, zweiter.StatusCode);
        var nachZweitem = await repository.LesenAsync(beitragId);
        Assert.Equal(nachErstem!.BearbeitetAm, nachZweitem!.BearbeitetAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);

        // Gegenbeispiel: anderer Text -> bearbeitet_am neu.
        var dritter = await BearbeitenAsync(app, cookie, beitragId, "Ein dritter berichtigter Text fuer den Ort.");
        Assert.Equal(HttpStatusCode.OK, dritter.StatusCode);
        var nachDrittem = await repository.LesenAsync(beitragId);
        Assert.True(nachDrittem!.BearbeitetAm > nachZweitem.BearbeitetAm);
    }

    [Fact]
    public async Task Bearbeiten_kein_RWI_Aufruf_Anlegen_genau_eine_Kartenanlage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");

        // Gegenbeispiel: Anlegen -> Kartenanlage genau 1.
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
        Assert.Equal(0, app.Rwi.AnzahlKartenWiderruf);

        // Beispiel: Bearbeitung -> 200, 0 Kartenanlagen und 0 Widerrufe.
        var bearbeiten = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, bearbeiten.StatusCode);
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
        Assert.Equal(0, app.Rwi.AnzahlKartenWiderruf);
    }

    [Fact]
    public async Task Bearbeiten_Eingabe_400_und_gueltiger_Text_200()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");

        // Beispiel: leerer Text -> 400.
        var leer = await BearbeitenAsync(app, cookie, beitragId, "");
        Assert.Equal(HttpStatusCode.BadRequest, leer.StatusCode);

        // Beispiel: zu kurzer Text (9 Zeichen) -> 400.
        var zuKurz = await BearbeitenAsync(app, cookie, beitragId, "123456789");
        Assert.Equal(HttpStatusCode.BadRequest, zuKurz.StatusCode);

        // Gegenbeispiel: gueltiger Text (10-2.000 Zeichen) -> 200.
        var gueltig = await BearbeitenAsync(app, cookie, beitragId, "1234567890");
        Assert.Equal(HttpStatusCode.OK, gueltig.StatusCode);
    }

    [Fact]
    public async Task Bearbeiten_unbekannt_404_widerrufen_404_eigener_200()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");

        // Beispiel: zufaellige Kennung -> 404.
        var unbekannt = await BearbeitenAsync(app, cookie, Guid.NewGuid(), NeuerText);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Beispiel: eigener widerrufener Beitrag -> 404.
        var widerrufenId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");
        var loeschen = await LoeschenAsync(app, cookie, widerrufenId);
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);
        var widerrufen = await BearbeitenAsync(app, cookie, widerrufenId, NeuerText);
        Assert.Equal(HttpStatusCode.NotFound, widerrufen.StatusCode);

        // Gegenbeispiel: eigener veroeffentlichter Beitrag -> 200.
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-2");
        var eigen = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, eigen.StatusCode);
    }

    [Fact]
    public async Task Bearbeiten_ohne_Sitzung_401_und_mit_Sitzung_kein_401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");

        var ohneSitzung = await BearbeitenAsync(app, null, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var mitSitzung = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.NotEqual(HttpStatusCode.Unauthorized, mitSitzung.StatusCode);
        Assert.Equal(HttpStatusCode.OK, mitSitzung.StatusCode);
    }

    [Fact]
    public async Task Bearbeiten_ohne_bestaetigte_Ortszugehoerigkeit_200_und_Anlegen_403()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");

        // Ortszugehoerigkeit entziehen.
        await connection.ExecuteAsync(
            "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
            new { Status = KontoRegeln.OrtszugehoerigkeitAbgelehnt, Id = kontoId });

        // Gegenbeispiel: Anlegen im selben Zustand -> 403 (DarfSchreiben).
        var anlegen = await AushangAnlegenAsync(app, cookie, GueltigerText, "Nachricht", "schluessel-2");
        Assert.Equal(HttpStatusCode.Forbidden, anlegen.StatusCode);

        // Beispiel: Bearbeiten des eigenen Beitrags -> 200.
        var bearbeiten = await BearbeitenAsync(app, cookie, beitragId, NeuerText);
        Assert.Equal(HttpStatusCode.OK, bearbeiten.StatusCode);
        var repository = new BeitragRepository(Db());
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(NeuerText, gelesen!.Text);
    }
}
