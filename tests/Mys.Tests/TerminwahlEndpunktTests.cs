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

public class TerminwahlEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminwahlEndpunktTests()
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
        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public TestRwiZugriff Rwi { get; } = new();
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

    private static async Task<Guid> InitiativeGruendenAsync(
        TestAnwendung app, string cookie, Guid beitragId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId }));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("initiativeId").GetGuid();
    }

    private static async Task BeitretenAsync(
        TestAnwendung app, string cookie, Guid initiativeId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
    }

    private static object VorschlaegeBody(int anzahl = 2)
    {
        var liste = new List<object>();
        for (var i = 0; i < anzahl; i++)
        {
            var beginn = new DateTimeOffset(2026, 7, 1 + i, 16, 0, 0, TimeSpan.Zero);
            liste.Add(new
            {
                beginn_am = beginn,
                ende_am = beginn.AddHours(2),
                zeitzone = "Europe/Berlin"
            });
        }

        return new { vorschlaege = liste };
    }

    private static async Task<Guid> VorschlaegeAnlegenAsync(
        TestAnwendung app, string? cookie, Guid initiativeId, object body,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/terminwahl/vorschlaege", cookie, body));
        Assert.Equal(erwartet, antwort.StatusCode);
        if (erwartet != HttpStatusCode.OK)
        {
            return Guid.Empty;
        }

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("terminwahl_id").GetGuid();
    }

    private static async Task<JsonElement> WahlLesenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> StimmeAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, Guid vorschlagId, string? stimme)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Put, $"{Basis}/terminwahl/{terminwahlId}/stimmen/{vorschlagId}", cookie,
            new { stimme }));
    }

    private static async Task<HttpResponseMessage> BestaetigenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, Guid? vorschlagId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/bestaetigen", cookie,
            new { gewaehlter_vorschlag_id = vorschlagId }));
    }

    private static async Task<HttpResponseMessage> VerwerfenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/verwerfen", cookie));
    }

    private static async Task<(
        Guid InitiativeId,
        Guid Leitung,
        Guid Mitglied,
        Guid Fremd,
        string CookieLeitung,
        string CookieMitglied,
        string CookieFremd)> VorbereitenAsync(TestAnwendung app, Guid ortId)
    {
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (mitglied, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var (fremd, cookieFremd) = await RegistriereUndMeldeAnAsync(app, ortId, "fremd@example.de");
        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);
        return (initiativeId, leitung, mitglied, fremd, cookieLeitung, cookieMitglied, cookieFremd);
    }

    private static async Task<(Guid TerminwahlId, Guid VorschlagA, Guid VorschlagB)> WahlMitVorschlaegenAsync(
        TestAnwendung app, string cookieLeitung, Guid initiativeId)
    {
        var terminwahlId = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId, VorschlaegeBody());
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var ids = wahl.GetProperty("vorschlaege").EnumerateArray()
            .Select(e => e.GetProperty("vorschlag_id").GetGuid()).ToList();
        Assert.Equal(2, ids.Count);
        return (terminwahlId, ids[0], ids[1]);
    }

    [Fact]
    public async Task VorschlaegeBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, cookieMitglied, _) = await VorbereitenAsync(app, ortId);

        // Beispiel: Leitung, zwei gueltige Vorschlaege -> 200, Wahl offen.
        var terminwahlId = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody());
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        Assert.Equal("offen", wahl.GetProperty("zustand").GetString());
        Assert.Equal(2, wahl.GetProperty("vorschlaege").GetArrayLength());

        // Erneuter Aufruf nutzt die offene Wahl (kein 201, keine zweite Wahl).
        var zweite = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody());
        Assert.Equal(terminwahlId, zweite);

        // Gegenbeispiel: nur ein Vorschlag -> 400.
        await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(1), HttpStatusCode.BadRequest);

        // Gegenbeispiel: Mitglied (nicht Leitung) -> 403.
        await VorschlaegeAnlegenAsync(
            app, cookieMitglied, initiativeId, VorschlaegeBody(), HttpStatusCode.Forbidden);

        // Gegenbeispiel: ohne Sitzung -> 401.
        await VorschlaegeAnlegenAsync(
            app, null, initiativeId, VorschlaegeBody(), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task StimmeBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, leitung, _, _, cookieLeitung, cookieMitglied, cookieFremd) =
            await VorbereitenAsync(app, ortId);
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);

        // Beispiel: aktives Mitglied stimmt ja -> 200.
        var ja = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "ja");
        Assert.Equal(HttpStatusCode.OK, ja.StatusCode);

        // Zweite Stimme ueberschreibt die eigene.
        var nein = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "nein");
        Assert.Equal(HttpStatusCode.OK, nein.StatusCode);
        var wahl = await WahlLesenAsync(app, cookieMitglied, terminwahlId);
        var summe = wahl.GetProperty("summen").EnumerateArray()
            .Single(s => s.GetProperty("vorschlag_id").GetGuid() == vorschlagA);
        Assert.Equal(0, summe.GetProperty("ja").GetInt32());
        Assert.Equal(1, summe.GetProperty("nein").GetInt32());

        // Gegenbeispiel: Nicht-Mitglied -> 403.
        var fremd = await StimmeAsync(app, cookieFremd, terminwahlId, vorschlagA, "ja");
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Gegenbeispiel: ungueltige Stimme -> 400.
        var ungueltig = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "vielleicht");
        Assert.Equal(HttpStatusCode.BadRequest, ungueltig.StatusCode);

        // Gegenbeispiel: Vorschlag einer fremden Wahl -> 400.
        var beitrag2 = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiative2 = await InitiativeGruendenAsync(app, cookieLeitung, beitrag2);
        await BeitretenAsync(app, cookieMitglied, initiative2);
        var (_, fremderVorschlag, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiative2);
        var fremdeWahl = await StimmeAsync(app, cookieMitglied, terminwahlId, fremderVorschlag, "ja");
        Assert.Equal(HttpStatusCode.BadRequest, fremdeWahl.StatusCode);
    }

    [Fact]
    public async Task BestaetigenBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, leitung, _, _, cookieLeitung, cookieMitglied, _) =
            await VorbereitenAsync(app, ortId);
        var (terminwahlId, vorschlagA, vorschlagB) =
            await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);

        // Gegenbeispiel: Nicht-Leitung -> 403.
        var mitglied = await BestaetigenAsync(app, cookieMitglied, terminwahlId, vorschlagA);
        Assert.Equal(HttpStatusCode.Forbidden, mitglied.StatusCode);

        // Gegenbeispiel: fremder Vorschlag (andere Wahl) -> 400.
        var beitrag2 = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiative2 = await InitiativeGruendenAsync(app, cookieLeitung, beitrag2);
        var (_, fremderVorschlag, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiative2);
        var fremd = await BestaetigenAsync(app, cookieLeitung, terminwahlId, fremderVorschlag);
        Assert.Equal(HttpStatusCode.BadRequest, fremd.StatusCode);

        // Beispiel: Leitung bestaetigt -> 200, zustand = bestaetigt.
        var bestaetigt = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagA);
        Assert.Equal(HttpStatusCode.OK, bestaetigt.StatusCode);
        var json = await bestaetigt.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(json))
        {
            Assert.Equal("bestaetigt", dokument.RootElement.GetProperty("zustand").GetString());
            Assert.Equal(vorschlagA, dokument.RootElement.GetProperty("gewaehlter_vorschlag_id").GetGuid());
        }

        // Gegenbeispiel: anderer Vorschlag nach bestaetigt -> 409.
        var anderer = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagB);
        Assert.Equal(HttpStatusCode.Conflict, anderer.StatusCode);

        // Wiederholte Bestaetigung mit demselben Vorschlag ist idempotent.
        var wiederholt = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagA);
        Assert.Equal(HttpStatusCode.OK, wiederholt.StatusCode);
    }

    [Fact]
    public async Task VerwerfenBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, cookieMitglied, _) =
            await VorbereitenAsync(app, ortId);
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);

        // Gegenbeispiel: Nicht-Leitung -> 403.
        var mitglied = await VerwerfenAsync(app, cookieMitglied, terminwahlId);
        Assert.Equal(HttpStatusCode.Forbidden, mitglied.StatusCode);

        // Beispiel: Leitung verwirft -> 200, zustand = verworfen.
        var verworfen = await VerwerfenAsync(app, cookieLeitung, terminwahlId);
        Assert.Equal(HttpStatusCode.OK, verworfen.StatusCode);
        var json = await verworfen.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(json))
        {
            Assert.Equal("verworfen", dokument.RootElement.GetProperty("zustand").GetString());
        }

        // Gegenbeispiel: Stimme danach -> 400.
        var stimme = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "ja");
        Assert.Equal(HttpStatusCode.BadRequest, stimme.StatusCode);

        // Wiederholtes Verwerfen ist idempotent.
        var wiederholt = await VerwerfenAsync(app, cookieLeitung, terminwahlId);
        Assert.Equal(HttpStatusCode.OK, wiederholt.StatusCode);

        // Gegenbeispiel: unbekannte Kennung -> 404.
        var unbekannt = await VerwerfenAsync(app, cookieLeitung, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task LesenBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, cookieMitglied, cookieFremd) =
            await VorbereitenAsync(app, ortId);
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);
        var stimme = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "ja");
        Assert.Equal(HttpStatusCode.OK, stimme.StatusCode);

        // Beispiel: Mitglied erhaelt Vorschlaege und Summen.
        var wahl = await WahlLesenAsync(app, cookieMitglied, terminwahlId);
        Assert.Equal(terminwahlId, wahl.GetProperty("terminwahl_id").GetGuid());
        Assert.Equal(initiativeId, wahl.GetProperty("initiative_id").GetGuid());
        Assert.Equal(2, wahl.GetProperty("vorschlaege").GetArrayLength());
        var summe = wahl.GetProperty("summen").EnumerateArray()
            .Single(s => s.GetProperty("vorschlag_id").GetGuid() == vorschlagA);
        Assert.Equal(1, summe.GetProperty("ja").GetInt32());

        // Gegenbeispiel: Nicht-Mitglied -> 403.
        await WahlLesenAsync(app, cookieFremd, terminwahlId, HttpStatusCode.Forbidden);

        // Gegenbeispiel: unbekannte Kennung -> 404.
        await WahlLesenAsync(app, cookieMitglied, Guid.NewGuid(), HttpStatusCode.NotFound);

        // Gegenbeispiel: ohne Sitzung -> 401.
        await WahlLesenAsync(app, null, terminwahlId, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AbgrenzungKeinRwiAufruf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, cookieMitglied, _) =
            await VorbereitenAsync(app, ortId);
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);

        Assert.Equal(HttpStatusCode.OK,
            (await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagA, "ja")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagA)).StatusCode);
        await WahlLesenAsync(app, cookieMitglied, terminwahlId);

        var (terminwahlId2, _, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);
        Assert.Equal(HttpStatusCode.OK,
            (await VerwerfenAsync(app, cookieLeitung, terminwahlId2)).StatusCode);

        // Abgrenzung: kein RWI-Aufruf.
        Assert.Equal(0, app.Rwi.Aufrufe);
    }

    [Fact]
    public async Task VorschlaegeMitOffsetWerdenUtc()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, leitung, _, _, cookieLeitung, _, _) = await VorbereitenAsync(app, ortId);

        // Beispiel: zwei Vorschlaege mit +01:00 -> 200, in UTC gespeichert und gelesen.
        var offset = TimeSpan.FromHours(1);
        var beginn = new DateTimeOffset(2027, 1, 10, 9, 0, 0, offset);
        var body = new
        {
            vorschlaege = new[]
            {
                new { beginn_am = beginn, ende_am = beginn.AddHours(2), zeitzone = "Europe/Berlin" },
                new { beginn_am = beginn.AddDays(1), ende_am = beginn.AddDays(1).AddHours(2), zeitzone = "Europe/Berlin" }
            }
        };
        var terminwahlId = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId, body);
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var vorschlaege = wahl.GetProperty("vorschlaege").EnumerateArray().ToList();
        Assert.Equal(2, vorschlaege.Count);
        var erster = vorschlaege.Single(v =>
            v.GetProperty("beginn_am").GetDateTimeOffset() == new DateTimeOffset(2027, 1, 10, 8, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateTimeOffset(2027, 1, 10, 10, 0, 0, TimeSpan.Zero),
            erster.GetProperty("ende_am").GetDateTimeOffset());

        // Gegenbeispiel: Vorschlag mit Z -> 200, unveraenderter Zeitpunkt.
        var beitrag2 = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiative2 = await InitiativeGruendenAsync(app, cookieLeitung, beitrag2);
        var zBody = new
        {
            vorschlaege = new[]
            {
                new
                {
                    beginn_am = new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero),
                    ende_am = new DateTimeOffset(2027, 1, 10, 11, 0, 0, TimeSpan.Zero),
                    zeitzone = "Europe/Berlin"
                },
                new
                {
                    beginn_am = new DateTimeOffset(2027, 1, 11, 9, 0, 0, TimeSpan.Zero),
                    ende_am = new DateTimeOffset(2027, 1, 11, 11, 0, 0, TimeSpan.Zero),
                    zeitzone = "Europe/Berlin"
                }
            }
        };
        var wahl2Id = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiative2, zBody);
        var wahl2 = await WahlLesenAsync(app, cookieLeitung, wahl2Id);
        var ersterZ = wahl2.GetProperty("vorschlaege").EnumerateArray().Single(v =>
            v.GetProperty("beginn_am").GetDateTimeOffset() == new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateTimeOffset(2027, 1, 10, 11, 0, 0, TimeSpan.Zero),
            ersterZ.GetProperty("ende_am").GetDateTimeOffset());
    }
}
