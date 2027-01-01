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
/// Abnahme im Zusammenspiel (README § 7.2, Fall Orsbeck): Leitung, Mitglied, Gast und
/// unbeteiligtes Konto in einem Ort. Prueft Sichtbarkeit auf Endpunkt-Ebene und die an
/// das RWI uebermittelten Daten (E30, E29). Nutzt nur bestehende Endpunkte und Tabellen.
/// </summary>
public class ZusammenspielTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static ZusammenspielTests()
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
        public RwiKarte? LetzteKarte { get; private set; }
        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            LetzteKarte = karte;
            Aufrufe++;
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public RwiDoppel Rwi { get; } = new();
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

    private static async Task<Guid> AushangSchreibenAsync(
        TestAnwendung app, string cookie, string text)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art = "Nachricht", idempotenz_schluessel = Guid.NewGuid().ToString() }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<Guid> InitiativeGruendenAsync(
        TestAnwendung app, string cookie, Guid beitragId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("initiativeId").GetGuid();
    }

    private static async Task BeitretenAsync(TestAnwendung app, string cookie, Guid initiativeId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookie));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
    }

    private static object VorschlaegeBody()
    {
        var liste = new List<object>();
        for (var i = 0; i < 2; i++)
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

    private static async Task<(Guid TerminwahlId, List<Guid> VorschlagIds)> VorschlaegeAnlegenAsync(
        TestAnwendung app, string cookie, Guid initiativeId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/terminwahl/vorschlaege", cookie,
            VorschlaegeBody()));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Guid terminwahlId;
        using (var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync()))
        {
            terminwahlId = dokument.RootElement.GetProperty("terminwahl_id").GetGuid();
        }

        var lesen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookie));
        Assert.Equal(HttpStatusCode.OK, lesen.StatusCode);
        using (var dokument = JsonDocument.Parse(await lesen.Content.ReadAsStringAsync()))
        {
            var ids = dokument.RootElement.GetProperty("vorschlaege").EnumerateArray()
                .Select(e => e.GetProperty("vorschlag_id").GetGuid()).ToList();
            Assert.Equal(2, ids.Count);
            return (terminwahlId, ids);
        }
    }

    private static async Task StimmeAbgebenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId, Guid vorschlagId, string stimme)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Put, $"{Basis}/terminwahl/{terminwahlId}/stimmen/{vorschlagId}", cookie,
            new { stimme }));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
    }

    private static async Task BestaetigenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId, Guid vorschlagId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/bestaetigen", cookie,
            new { gewaehlter_vorschlag_id = vorschlagId }));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
    }

    private static async Task<(Guid TerminId, Guid TerminBeitragId)> FreigebenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/freigeben", cookie,
            new
            {
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                titel = "Offenes Treffen am Platz",
                beschreibung = "Alle Nachbarn sind willkommen."
            }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        Guid terminId;
        using (var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync()))
        {
            terminId = dokument.RootElement.GetProperty("termin_id").GetGuid();
        }

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var beitragId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT beitrag_id FROM termin WHERE termin_id = @T;", new { T = terminId });
        return (terminId, beitragId);
    }

    private static async Task<Guid> ErgebnisVeroeffentlichenAsync(
        TestAnwendung app, string cookie, Guid initiativeId, string text)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookie,
            new
            {
                text,
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                idempotenz_schluessel = "ergebnis-" + Guid.NewGuid()
            }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<Guid> GruppenraumIdAsync(Guid initiativeId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        return await connection.ExecuteScalarAsync<Guid>(
            "SELECT gespraech_id FROM gespraech WHERE initiative_id = @I;", new { I = initiativeId });
    }

    [Fact]
    public async Task Initiative_SichtbarkeitFuerGastUndUnbeteiligten_UndRwiDaten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitungId, cookieLeitung) = await RegistriereUndMeldeAnAsync(
            app, ortId, "leitung@example.de", "Leitung Person");
        var (mitgliedId, cookieMitglied) = await RegistriereUndMeldeAnAsync(
            app, ortId, "mitglied@example.de", "Mitglied Person");
        var (_, cookieUnbeteiligt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbeteiligt@example.de", "Unbeteiligt Person");

        // Aushang ueber den Endpunkt (loest genau einen RWI-Aufruf aus).
        var beitragId = await AushangSchreibenAsync(
            app, cookieLeitung, "Wir wollen den Platz gemeinsam begruenen.");
        Assert.Equal(1, app.Rwi.Aufrufe);

        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitragId);
        await BeitretenAsync(app, cookieMitglied, initiativeId);

        var (terminwahlId, vorschlagIds) = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId);
        await StimmeAbgebenAsync(app, cookieMitglied, terminwahlId, vorschlagIds[0], TerminwahlRegeln.StimmeJa);
        await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagIds[0]);
        var (terminId, terminBeitragId) = await FreigebenAsync(app, cookieLeitung, terminwahlId);
        var ergebnisBeitragId = await ErgebnisVeroeffentlichenAsync(
            app, cookieLeitung, initiativeId, "Der Platz wurde erfolgreich begruent.");

        var gruppenraumId = await GruppenraumIdAsync(initiativeId);

        // --- Beispiel: Gast (ohne Cookie) sieht Aushang, freigegebenen Termin und Ergebnis. ---
        var gastAushang = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}");
        Assert.Equal(HttpStatusCode.OK, gastAushang.StatusCode);
        var gastTermin = await app.Client.GetAsync($"{Basis}/beitraege/{terminBeitragId}");
        Assert.Equal(HttpStatusCode.OK, gastTermin.StatusCode);
        var gastErgebnis = await app.Client.GetAsync($"{Basis}/beitraege/{ergebnisBeitragId}");
        Assert.Equal(HttpStatusCode.OK, gastErgebnis.StatusCode);

        // --- Beispiel: unbeteiligtes Konto (im selben Ort, nicht Mitglied) sieht dasselbe. ---
        var unbAushang = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.OK, unbAushang.StatusCode);
        var unbTermine = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get,
            $"{Basis}/termine?ort_id={ortId}&von=2026-07-01&bis=2026-07-02&zeitzone=Europe/Berlin",
            cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.OK, unbTermine.StatusCode);
        Assert.Contains(terminId.ToString(), await unbTermine.Content.ReadAsStringAsync());
        var unbErgebnis = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{ergebnisBeitragId}", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.OK, unbErgebnis.StatusCode);

        // --- Gegenprobe: Gast sieht weder Zusageliste noch Stimmen/Summen noch Gruppenraum. ---
        var gastZusagen = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}/zusagen");
        Assert.Equal(HttpStatusCode.Unauthorized, gastZusagen.StatusCode);
        var gastWahl = await app.Client.GetAsync($"{Basis}/terminwahl/{terminwahlId}");
        Assert.Equal(HttpStatusCode.Unauthorized, gastWahl.StatusCode);
        var gastRaum = await app.Client.GetAsync($"{Basis}/gespraeche/{gruppenraumId}/nachrichten");
        Assert.Equal(HttpStatusCode.Unauthorized, gastRaum.StatusCode);

        // --- Gegenprobe: unbeteiligtes Konto wird abgewiesen (403), sieht keine Interna. ---
        var unbZusagen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}/zusagen", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.Forbidden, unbZusagen.StatusCode);
        var unbWahl = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.Forbidden, unbWahl.StatusCode);
        var unbRaum = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gruppenraumId}/nachrichten", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.Forbidden, unbRaum.StatusCode);

        // Initiative selbst ist oeffentlich lesbar, aber ohne Mitgliedschaft ohne Interna.
        var unbInitiative = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/initiativen/{initiativeId}", cookieUnbeteiligt));
        Assert.Equal(HttpStatusCode.OK, unbInitiative.StatusCode);
        using (var dokument = JsonDocument.Parse(await unbInitiative.Content.ReadAsStringAsync()))
        {
            Assert.False(dokument.RootElement.GetProperty("mitglied").GetBoolean());
            Assert.False(dokument.RootElement.GetProperty("leitung").GetBoolean());
            Assert.Equal(JsonValueKind.Null, dokument.RootElement.GetProperty("terminwahl_id").ValueKind);
        }

        // --- Gegenbeispiel: Mitglied sieht Summen und Gruppenraum. ---
        var mitgliedWahl = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookieMitglied));
        Assert.Equal(HttpStatusCode.OK, mitgliedWahl.StatusCode);
        Assert.Contains("summen", await mitgliedWahl.Content.ReadAsStringAsync());
        var mitgliedRaum = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gruppenraumId}/nachrichten", cookieMitglied));
        Assert.Equal(HttpStatusCode.OK, mitgliedRaum.StatusCode);

        // --- RWI-Datenpruefung (E30, E29): Karte ohne personenbezogene Kennung. ---
        Assert.NotNull(app.Rwi.LetzteKarte);
        var karte = app.Rwi.LetzteKarte!;
        Assert.Contains($"/b/{ergebnisBeitragId:D}", karte.Url);
        Assert.DoesNotContain("leitung@example.de", karte.Url);
        Assert.DoesNotContain("Leitung Person", karte.Url);
        Assert.DoesNotContain(leitungId.ToString(), karte.Url);
        Assert.DoesNotContain(mitgliedId.ToString(), karte.Url);

        // RWI-Aufrufe entsprechen genau den veroeffentlichten oeffentlichen Beitraegen
        // (Aushang, Terminbeitrag, Ergebnisbeitrag), nicht den internen Vorgaengen.
        var veroeffentlicht = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE zustand = @Z;",
            new { Z = BeitragRegeln.ZustandVeroeffentlicht });
        Assert.Equal(3, veroeffentlicht);
        Assert.Equal(veroeffentlicht, app.Rwi.Aufrufe);
    }

    [Fact]
    public async Task HilfeOhneGruppe_M23AnfrageOhneFreitext_UndZusageBelegtKeineTeilnahme()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (suchendeId, cookieSuchende) = await RegistriereUndMeldeAnAsync(
            app, ortId, "suchende@example.de", "Suchende Person");
        var (helferId, cookieHelfer) = await RegistriereUndMeldeAnAsync(
            app, ortId, "helfer@example.de", "Helfer Person");
        var (_, cookieDritter) = await RegistriereUndMeldeAnAsync(
            app, ortId, "dritter@example.de", "Dritter Person");

        var beitragId = await AushangSchreibenAsync(
            app, cookieSuchende, "Ich brauche Hilfe beim Tragen eines Schranks.");
        Assert.Equal(1, app.Rwi.Aufrufe);

        // Hilfe eroeffnen.
        var eroeffnen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/hilfegesuch", cookieSuchende,
            new { hinweis = "Samstagvormittag waere gut." }));
        Assert.Equal(HttpStatusCode.Created, eroeffnen.StatusCode);
        Guid hilfegesuchId;
        using (var dokument = JsonDocument.Parse(await eroeffnen.Content.ReadAsStringAsync()))
        {
            hilfegesuchId = dokument.RootElement.GetProperty("hilfegesuchId").GetGuid();
        }

        // Offene Liste: nur "gesucht" erscheint.
        var offen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/hilfegesuche", cookieHelfer));
        Assert.Equal(HttpStatusCode.OK, offen.StatusCode);
        var offenText = await offen.Content.ReadAsStringAsync();
        Assert.Contains(hilfegesuchId.ToString(), offenText);
        Assert.Contains(HilfeRegeln.StandGesucht, offenText);

        // Stand aendern: nur die suchende Person (Dritter und Helfer -> 403).
        var dritter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{hilfegesuchId}", cookieDritter,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.Forbidden, dritter.StatusCode);
        var helferStand = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{hilfegesuchId}", cookieHelfer,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.Forbidden, helferStand.StatusCode);

        // Suchende setzt hilfe_gefunden -> verschwindet aus der offenen Liste.
        var gefunden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{hilfegesuchId}", cookieSuchende,
            new { stand = HilfeRegeln.StandHilfeGefunden }));
        Assert.Equal(HttpStatusCode.OK, gefunden.StatusCode);
        var offenDanach = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/hilfegesuche", cookieHelfer));
        Assert.DoesNotContain(hilfegesuchId.ToString(), await offenDanach.Content.ReadAsStringAsync());

        // Erledigt und Wiedereroeffnen.
        var erledigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{hilfegesuchId}", cookieSuchende,
            new { stand = HilfeRegeln.StandErledigt }));
        Assert.Equal(HttpStatusCode.OK, erledigt.StatusCode);
        var wieder = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/hilfegesuche/{hilfegesuchId}", cookieSuchende,
            new { stand = HilfeRegeln.StandGesucht }));
        Assert.Equal(HttpStatusCode.OK, wieder.StatusCode);
        var offenWieder = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/hilfegesuche", cookieHelfer));
        Assert.Contains(hilfegesuchId.ToString(), await offenWieder.Content.ReadAsStringAsync());

        // Kontaktaufnahme ist eine Anfrage nach M23 ohne privaten Freitext.
        var anfrage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieHelfer,
            new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.Created, anfrage.StatusCode);
        Guid kontaktanfrageId;
        using (var dokument = JsonDocument.Parse(await anfrage.Content.ReadAsStringAsync()))
        {
            kontaktanfrageId = dokument.RootElement.GetProperty("kontaktanfrageId").GetGuid();
        }

        var anfrageZeile = await connection.QuerySingleAsync<KontaktanfrageEintrag>(
            "SELECT * FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
            new { Id = kontaktanfrageId });
        Assert.Equal(helferId, anfrageZeile.VonKontoId);
        Assert.Equal(suchendeId, anfrageZeile.AnKontoId);
        Assert.Equal(beitragId, anfrageZeile.BezugBeitragId);
        Assert.Null(anfrageZeile.Hinweis);
        var spalten = (await connection.QueryAsync<string>(
            "SELECT column_name FROM information_schema.columns WHERE table_name = 'kontaktanfrage';")).ToHashSet();
        Assert.DoesNotContain("text", spalten);
        Assert.DoesNotContain("nachricht", spalten);

        // Eine oeffentliche Antwort erteilt keine private Kontaktfreigabe.
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/antworten", cookieHelfer,
            new { text = "Ich kann am Samstag helfen.", idempotenz_schluessel = Guid.NewGuid().ToString() }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var gespraecheNachAntwort = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech;");
        Assert.Equal(0, gespraecheNachAntwort);

        // Zusage belegt keine Teilnahme: kein Gespraech, kein Gruppenraum.
        var zusage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/zusagen", cookieHelfer));
        Assert.Equal(HttpStatusCode.Created, zusage.StatusCode);
        var gespraecheNachZusage = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech;");
        Assert.Equal(0, gespraecheNachZusage);
        var eigeneGespraeche = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookieHelfer));
        Assert.Equal(HttpStatusCode.OK, eigeneGespraeche.StatusCode);
        Assert.Equal("[]", (await eigeneGespraeche.Content.ReadAsStringAsync()).Trim());

        // RWI: nur die veroeffentlichten oeffentlichen Beitraege (Aushang + Antwort),
        // nicht Hilfegesuch, Kontaktanfrage oder Zusage.
        var veroeffentlicht = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE zustand = @Z;",
            new { Z = BeitragRegeln.ZustandVeroeffentlicht });
        Assert.Equal(2, veroeffentlicht);
        Assert.Equal(veroeffentlicht, app.Rwi.Aufrufe);
        Assert.NotNull(app.Rwi.LetzteKarte);
        Assert.DoesNotContain("helfer@example.de", app.Rwi.LetzteKarte!.Url);
        Assert.DoesNotContain("Helfer Person", app.Rwi.LetzteKarte!.Url);
        Assert.DoesNotContain(helferId.ToString(), app.Rwi.LetzteKarte!.Url);
    }
}
