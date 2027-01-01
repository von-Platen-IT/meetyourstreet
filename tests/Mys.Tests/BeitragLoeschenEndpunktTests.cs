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

public class BeitragLoeschenEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";

    static BeitragLoeschenEndpunktTests()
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
    public async Task Loeschen_eigener_Beitrag_204_und_fremder_403()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookieA, "schluessel-1");

        // Gegenbeispiel: fremder Beitrag -> 403, unveraendert.
        var fremd = await LoeschenAsync(app, cookieB, beitragId);
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);
        var repository = new BeitragRepository(Db());
        var nachFremd = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, nachFremd!.Zustand);
        Assert.Equal(GueltigerText, nachFremd.Text);
        Assert.NotNull(nachFremd.VerfasserKontoId);

        // Beispiel: eigener Beitrag -> 204; widerrufen, Text/Verfasser leer, nicht auf der Pinnwand.
        var eigen = await LoeschenAsync(app, cookieA, beitragId);
        Assert.Equal(HttpStatusCode.NoContent, eigen.StatusCode);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
        Assert.NotNull(gelesen.WiderrufenAm);
        Assert.Null(gelesen.Text);
        Assert.Null(gelesen.VerfasserKontoId);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen.WiderrufStatus);
        var pinnwand = await repository.PinnwandAsync(ortId, null, null, 10);
        Assert.Empty(pinnwand);
    }

    [Fact]
    public async Task Loeschen_wiederholt_204_ohne_weitere_Aenderung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");
        var repository = new BeitragRepository(Db());

        var erster = await LoeschenAsync(app, cookie, beitragId);
        Assert.Equal(HttpStatusCode.NoContent, erster.StatusCode);
        var nachErstem = await repository.LesenAsync(beitragId);

        var zweiter = await LoeschenAsync(app, cookie, beitragId);
        Assert.Equal(HttpStatusCode.NoContent, zweiter.StatusCode);
        var nachZweitem = await repository.LesenAsync(beitragId);

        Assert.Equal(nachErstem!.WiderrufenAm, nachZweitem!.WiderrufenAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);
        Assert.Equal(1, app.Rwi.AnzahlKartenWiderruf);
    }

    [Fact]
    public async Task Loeschen_unbekannt_404_und_eigener_kein_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");

        var unbekannt = await LoeschenAsync(app, cookie, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");
        var eigen = await LoeschenAsync(app, cookie, beitragId);
        Assert.NotEqual(HttpStatusCode.NotFound, eigen.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, eigen.StatusCode);
    }

    [Fact]
    public async Task Loeschen_ohne_Sitzung_401_und_mit_Sitzung_kein_401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(app, cookie, "schluessel-1");

        var ohneSitzung = await LoeschenAsync(app, null, beitragId);
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var mitSitzung = await LoeschenAsync(app, cookie, beitragId);
        Assert.NotEqual(HttpStatusCode.Unauthorized, mitSitzung.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, mitSitzung.StatusCode);
    }

    [Fact]
    public async Task Loeschen_rwi_ausfall_204_ausstehend_und_bestaetigt_204_bestaetigt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        // Beispiel: RWI-Ausfall -> weiterhin 204, widerruf_status = ausstehend.
        await using (var appAusfall = new TestAnwendung(
            ConnectionString(), widerruf: RwiWiderrufErgebnis.Ausfall))
        {
            var (_, cookie) = await RegistriereUndMeldeAnAsync(appAusfall, ortId, "ausfall@example.de");
            var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(appAusfall, cookie, "schluessel-ausfall");

            var antwort = await LoeschenAsync(appAusfall, cookie, beitragId);
            Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);

            var repository = new BeitragRepository(Db());
            var gelesen = await repository.LesenAsync(beitragId);
            Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
            Assert.Equal(BeitragRegeln.WiderrufStatusAusstehend, gelesen.WiderrufStatus);
            Assert.Null(gelesen.Text);
            Assert.Null(gelesen.VerfasserKontoId);
        }

        // Gegenbeispiel: RWI bestaetigt -> 204, widerruf_status = bestaetigt.
        await using (var appBestaetigt = new TestAnwendung(
            ConnectionString(), widerruf: RwiWiderrufErgebnis.Bestaetigt))
        {
            var (_, cookie) = await RegistriereUndMeldeAnAsync(appBestaetigt, ortId, "bestaetigt@example.de");
            var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(appBestaetigt, cookie, "schluessel-bestaetigt");

            var antwort = await LoeschenAsync(appBestaetigt, cookie, beitragId);
            Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);

            var repository = new BeitragRepository(Db());
            var gelesen = await repository.LesenAsync(beitragId);
            Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
            Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen.WiderrufStatus);
        }
    }

    [Fact]
    public async Task Loeschen_ohne_bestaetigte_Ortszugehoerigkeit_204_und_Anlegen_403()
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

        // Beispiel: Loeschen des eigenen Beitrags -> 204.
        var loeschen = await LoeschenAsync(app, cookie, beitragId);
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        var repository = new BeitragRepository(Db());
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
        Assert.Null(gelesen.Text);
        Assert.Null(gelesen.VerfasserKontoId);
    }
}
