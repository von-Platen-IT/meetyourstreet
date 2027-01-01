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

public class InitiativeErgebnisEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string Ergebnistext = "Die Initiative hat den Platz erfolgreich begruent.";

    static InitiativeErgebnisEndpunktTests()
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

    private static async Task<HttpResponseMessage> ErgebnisAsync(
        TestAnwendung app, string? cookie, Guid initiativeId, object? body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookie, body));
    }

    private static async Task<(
        Guid InitiativeId,
        Guid UrsprungBeitragId,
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
        return (initiativeId, beitrag, leitung, mitglied, cookieLeitung, cookieMitglied);
    }

    [Fact]
    public async Task ErgebnisBeispielWiederholungUndWeiterverwenden()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, ursprungBeitragId, _, _, cookieLeitung, cookieMitglied) =
            await VorbereitenAsync(app, ortId);
        var vorschau = DateTimeOffset.UtcNow;
        var schluessel = "ergebnis-" + Guid.NewGuid();

        // Gegenbeispiel: ohne Sitzung -> 401.
        var ohneSitzung = await ErgebnisAsync(app, null, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        // Gegenbeispiel: einfaches Mitglied (nicht Leitung) -> 403.
        var mitglied = await ErgebnisAsync(app, cookieMitglied, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.Forbidden, mitglied.StatusCode);

        // Gegenbeispiel: unbekannte Initiative -> 404.
        var unbekannt = await ErgebnisAsync(app, cookieLeitung, Guid.NewGuid(),
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Gegenbeispiel: vorschau_bestaetigt_am fehlt -> 400.
        var ohneVorschau = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = Ergebnistext, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.BadRequest, ohneVorschau.StatusCode);

        // Gegenbeispiel: Text zu kurz -> 400.
        var zuKurz = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = "kurz", vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.BadRequest, zuKurz.StatusCode);

        // Gegenbeispiel: idempotenz_schluessel fehlt -> 400.
        var ohneSchluessel = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau });
        Assert.Equal(HttpStatusCode.BadRequest, ohneSchluessel.StatusCode);

        // Beispiel: Leitung, aktive Initiative, gueltiger Text + Vorschau + Schluessel -> 201, neu=true.
        var erste = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        Guid beitragId;
        using (var dokument = JsonDocument.Parse(await erste.Content.ReadAsStringAsync()))
        {
            Assert.Equal(initiativeId, dokument.RootElement.GetProperty("initiative_id").GetGuid());
            Assert.True(dokument.RootElement.GetProperty("neu").GetBoolean());
            beitragId = dokument.RootElement.GetProperty("beitrag_id").GetGuid();
        }

        // Der Ergebnisbeitrag ist veroeffentlicht, traegt genau den Text und Art/Ort des Ursprungsbeitrags.
        var ursprung = await new BeitragRepository(Db()).LesenAsync(ursprungBeitragId);
        var ergebnisBeitrag = await new BeitragRepository(Db()).LesenAsync(beitragId);
        Assert.NotNull(ursprung);
        Assert.NotNull(ergebnisBeitrag);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, ergebnisBeitrag!.Zustand);
        Assert.Equal(Ergebnistext, ergebnisBeitrag.Text);
        Assert.Equal(ursprung!.Art, ergebnisBeitrag.Art);
        Assert.Equal(ursprung.OrtId, ergebnisBeitrag.OrtId);

        // initiative.ergebnis_beitrag_id ist genau diese Kennung.
        var gespeichert = await new InitiativeRepository(Db(), new GespraechRepository(Db()))
            .LesenAsync(initiativeId);
        Assert.NotNull(gespeichert);
        Assert.Equal(beitragId, gespeichert!.ErgebnisBeitragId);

        // Wiederholung mit demselben Schluessel und Text -> 200, neu=false, dieselbe beitrag_id.
        var zweite = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel });
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        using (var dokument = JsonDocument.Parse(await zweite.Content.ReadAsStringAsync()))
        {
            Assert.False(dokument.RootElement.GetProperty("neu").GetBoolean());
            Assert.Equal(beitragId, dokument.RootElement.GetProperty("beitrag_id").GetGuid());
        }

        // In der Datenbank weiterhin genau zwei Beitraege (Ursprung + Ergebnis).
        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(2, anzahl);

        // Gegenbeispiel: anderer Schluessel -> 409, kein zweiter Ergebnisbeitrag.
        var andererSchluessel = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new { text = Ergebnistext, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel + "-x" });
        Assert.Equal(HttpStatusCode.Conflict, andererSchluessel.StatusCode);

        // Gegenbeispiel: anderer Text -> 409, kein zweiter Ergebnisbeitrag.
        var andererText = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new
            {
                text = "Ein ganz anderer Ergebnistext fuer die Initiative.",
                vorschau_bestaetigt_am = vorschau,
                idempotenz_schluessel = schluessel
            });
        Assert.Equal(HttpStatusCode.Conflict, andererText.StatusCode);

        var anzahlNachKonflikt = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(2, anzahlNachKonflikt);
        var ergebnisAnzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, ergebnisAnzahl);

        // Weiterverwenden: Abschliessen mit ergebnisBeitragId -> 200, zustand = abgeschlossen.
        var abschluss = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieLeitung,
            new { ergebnis_beitrag_id = beitragId }));
        Assert.Equal(HttpStatusCode.OK, abschluss.StatusCode);
        using (var dokument = JsonDocument.Parse(await abschluss.Content.ReadAsStringAsync()))
        {
            Assert.Equal(InitiativeRegeln.ZustandAbgeschlossen,
                dokument.RootElement.GetProperty("zustand").GetString());
        }
    }

    [Fact]
    public async Task GeschlosseneInitiativeMeldet409()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, _) = await VorbereitenAsync(app, ortId);

        await connection.ExecuteAsync(
            "UPDATE initiative SET zustand = @Zustand, geschlossen_am = @Jetzt WHERE initiative_id = @Id;",
            new { Zustand = InitiativeRegeln.ZustandGeschlossen, Jetzt = DateTimeOffset.UtcNow, Id = initiativeId });

        var antwort = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new
            {
                text = Ergebnistext,
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                idempotenz_schluessel = "ergebnis-" + Guid.NewGuid()
            });
        Assert.Equal(HttpStatusCode.Conflict, antwort.StatusCode);
    }

    [Fact]
    public async Task RwiAusfallMeldet503UndErgebnisBleibtLeer()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, _) = await VorbereitenAsync(app, ortId);

        app.Rwi.Ausfall = true;
        var antwort = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new
            {
                text = Ergebnistext,
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                idempotenz_schluessel = "ergebnis-" + Guid.NewGuid()
            });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, antwort.StatusCode);

        var ergebnisBeitragId = await connection.ExecuteScalarAsync<Guid?>(
            "SELECT ergebnis_beitrag_id FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Null(ergebnisBeitragId);
    }

    [Fact]
    public async Task AbgrenzungKeinSignalR()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (initiativeId, _, _, _, cookieLeitung, _) = await VorbereitenAsync(app, ortId);

        var antwort = await ErgebnisAsync(app, cookieLeitung, initiativeId,
            new
            {
                text = Ergebnistext,
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                idempotenz_schluessel = "ergebnis-" + Guid.NewGuid()
            });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        // Abgrenzung: der Endpunkt InitiativeEndpunkte loest selbst keinen Echtzeithinweis aus:
        // kein Hub/SignalR in seinen Typen.
        var felder = typeof(InitiativeEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(felder, f =>
            f.FieldType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
            || f.FieldType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase));
        var methoden = typeof(InitiativeEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));
    }
}
