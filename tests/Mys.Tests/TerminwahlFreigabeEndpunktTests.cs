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

public class TerminwahlFreigabeEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminwahlFreigabeEndpunktTests()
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
        public bool Ausfall { get; set; }

        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(Ausfall
                ? new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null)
                : new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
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

    private static async Task<HttpResponseMessage> BestaetigenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, Guid? vorschlagId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/bestaetigen", cookie,
            new { gewaehlter_vorschlag_id = vorschlagId }));
    }

    private static async Task<HttpResponseMessage> FreigebenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, object? body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/freigeben", cookie, body));
    }

    private static async Task<(
        Guid InitiativeId,
        Guid Leitung,
        Guid Mitglied,
        string CookieLeitung,
        string CookieMitglied)> VorbereitenAsync(TestAnwendung app, Guid ortId)
    {
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (mitglied, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);
        return (initiativeId, leitung, mitglied, cookieLeitung, cookieMitglied);
    }

    private static async Task<(Guid TerminwahlId, Guid VorschlagA)> WahlMitVorschlaegenAsync(
        TestAnwendung app, string cookieLeitung, Guid initiativeId)
    {
        var terminwahlId = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId, VorschlaegeBody());
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var ids = wahl.GetProperty("vorschlaege").EnumerateArray()
            .Select(e => e.GetProperty("vorschlag_id").GetGuid()).ToList();
        Assert.Equal(2, ids.Count);
        return (terminwahlId, ids[0]);
    }

    private static async Task<Guid> BestaetigteWahlAsync(
        TestAnwendung app, string cookieLeitung, Guid initiativeId)
    {
        var (terminwahlId, vorschlagA) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);
        var bestaetigt = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagA);
        Assert.Equal(HttpStatusCode.OK, bestaetigt.StatusCode);
        return terminwahlId;
    }

    [Fact]
    public async Task FreigebenBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, cookieLeitung, cookieMitglied) = await VorbereitenAsync(app, ortId);
        var terminwahlId = await BestaetigteWahlAsync(app, cookieLeitung, initiativeId);
        var vorschau = DateTimeOffset.UtcNow;

        // Gegenbeispiel: Nicht-Leitung -> 403.
        var mitglied = await FreigebenAsync(app, cookieMitglied, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.Forbidden, mitglied.StatusCode);

        // Gegenbeispiel: vorschau_bestaetigt_am fehlt -> 400.
        var ohneVorschau = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.BadRequest, ohneVorschau.StatusCode);

        // Gegenbeispiel: unbekannte Wahl -> 404.
        var unbekannt = await FreigebenAsync(app, cookieLeitung, Guid.NewGuid(),
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Beispiel: Leitung, bestaetigte Wahl, Vorschau gesetzt -> 201, neu=true.
        var erste = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var json = await erste.Content.ReadAsStringAsync();
        Guid terminId;
        using (var dokument = JsonDocument.Parse(json))
        {
            Assert.Equal(terminwahlId, dokument.RootElement.GetProperty("terminwahl_id").GetGuid());
            Assert.True(dokument.RootElement.GetProperty("neu").GetBoolean());
            terminId = dokument.RootElement.GetProperty("termin_id").GetGuid();
        }

        // Der Termin ist oeffentlich und traegt keine Namen oder Stimmen.
        var termin = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(termin);
        Assert.Equal(TerminRegeln.SichtbarkeitOeffentlich, termin!.Sichtbarkeit);
        Assert.Equal(ortId, termin.OrtId);
        Assert.Equal("Sommerfest", termin.Titel);
        Assert.DoesNotContain("Anna", termin.Titel + termin.Beschreibung);
        Assert.DoesNotContain("leitung@example.de", termin.Titel + termin.Beschreibung);

        // Wiederholung -> 200, neu=false, derselbe Termin.
        var zweite = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var json2 = await zweite.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(json2))
        {
            Assert.False(dokument.RootElement.GetProperty("neu").GetBoolean());
            Assert.Equal(terminId, dokument.RootElement.GetProperty("termin_id").GetGuid());
        }

        // Abgrenzung: bei Wiederholung kein zweiter Termin, keine zweite Freigabezeile.
        var termine = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM termin;");
        Assert.Equal(1, termine);
        var freigaben = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin_freigabe WHERE terminwahl_id = @Id;", new { Id = terminwahlId });
        Assert.Equal(1, freigaben);

        // Gegenbeispiel: offene Wahl -> 409.
        var (offeneWahl, _) = await WahlMitVorschlaegenAsync(app, cookieLeitung, initiativeId);
        var offen = await FreigebenAsync(app, cookieLeitung, offeneWahl,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.Conflict, offen.StatusCode);

        // Gegenbeispiel: ohne Sitzung -> 401.
        var ohneSitzung = await FreigebenAsync(app, null, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);
    }

    [Fact]
    public async Task RwiAusfallMeldet503UndKeineFreigabezeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, cookieLeitung, _) = await VorbereitenAsync(app, ortId);
        var terminwahlId = await BestaetigteWahlAsync(app, cookieLeitung, initiativeId);

        app.Rwi.Ausfall = true;
        var antwort = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = DateTimeOffset.UtcNow, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, antwort.StatusCode);

        var freigaben = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin_freigabe WHERE terminwahl_id = @Id;", new { Id = terminwahlId });
        Assert.Equal(0, freigaben);
    }

    [Fact]
    public async Task AbgrenzungKeinSignalR()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, cookieLeitung, _) = await VorbereitenAsync(app, ortId);
        var terminwahlId = await BestaetigteWahlAsync(app, cookieLeitung, initiativeId);

        var antwort = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = DateTimeOffset.UtcNow, titel = "Sommerfest" });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        // Abgrenzung: der Endpunkt TerminwahlEndpunkte loest selbst keinen Echtzeithinweis aus:
        // kein Hub/SignalR in seinen Typen.
        var felder = typeof(TerminwahlEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(felder, f =>
            f.FieldType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
            || f.FieldType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase));
        var methoden = typeof(TerminwahlEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));
    }
}
