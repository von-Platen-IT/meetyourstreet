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

public class OberflaecheTests
{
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
        {
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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

    private static int Zaehle(string text, string muster)
    {
        var anzahl = 0;
        var start = 0;
        while (true)
        {
            var index = text.IndexOf(muster, start, StringComparison.Ordinal);
            if (index < 0)
            {
                return anzahl;
            }
            anzahl++;
            start = index + muster.Length;
        }
    }

    private static readonly string[] BibliotheksPfade =
    {
        "/lib/bootstrap/bootstrap.min.css",
        "/lib/bootstrap/bootstrap.bundle.min.js",
        "/lib/alpinejs/alpine.min.js",
        "/lib/signalr/signalr.min.js"
    };

    private static readonly string[] EigenePfade =
    {
        "/",
        "/app.css",
        "/app.js",
        "/js/echtzeit.js",
        "/beitrag.html",
        "/beitrag.js",
        "/thema.html",
        "/thema.js",
        "/person.html",
        "/person.js",
        "/ort.html",
        "/ort.js",
        "/gruppen.html",
        "/gruppen.js",
        "/gruppe.html",
        "/gruppe.js",
        "/initiative.html",
        "/initiative.js",
        "/schreiben.html",
        "/schreiben.js",
        "/anmelden.html",
        "/anmelden.js",
        "/konto.html",
        "/konto.js",
        "/gespraeche.html",
        "/gespraeche.js",
        "/kontaktanfragen.html",
        "/kontaktanfragen.js",
        "/blockierungen.html",
        "/blockierungen.js",
        "/termine.html",
        "/termine.js",
        "/terminwahl.html",
        "/terminwahl.js",
        "/moderation.html",
        "/moderation.js"
    };

    [Fact]
    public async Task StartseiteWirdAusgeliefertUndUnbekannteDateiIst404()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var start = await app.Client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        Assert.Equal("text/html", start.Content.Headers.ContentType?.MediaType);

        var html = await start.Content.ReadAsStringAsync();
        Assert.Contains("Für dich", html);
        Assert.Contains("Nachrichten", html);
        Assert.Contains("Regionale Neuigkeiten", html);
        Assert.Contains("Ort wechseln", html);
        Assert.Contains("Filter", html);
        Assert.Contains("Ältere laden", html);

        var unbekannt = await app.Client.GetAsync("/gibtesnicht.html");
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        var verzeichnis = await app.Client.GetAsync("/lib/");
        Assert.Equal(HttpStatusCode.NotFound, verzeichnis.StatusCode);
    }

    [Fact]
    public async Task EigeneUndOertlicheBibliotheksdateienSindErreichbar()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in EigenePfade.Concat(BibliotheksPfade))
        {
            var antwort = await app.Client.GetAsync(pfad);
            Assert.True(antwort.StatusCode == HttpStatusCode.OK, $"{pfad} lieferte {antwort.StatusCode}.");
        }
    }

    [Fact]
    public async Task AusgelieferteDateienTragenKeineAdresseUndKeineBetreiberangabe()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in EigenePfade.Concat(BibliotheksPfade))
        {
            var antwort = await app.Client.GetAsync(pfad);
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
            var inhalt = await antwort.Content.ReadAsStringAsync();

            Assert.DoesNotContain("http://", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Impressum", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Betreiber", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Anschrift", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("meetyourstreet.de", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Orsbeck", inhalt, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var pfad in EigenePfade)
        {
            var inhalt = await app.Client.GetStringAsync(pfad);
            Assert.DoesNotContain("innerHTML", inhalt, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task BeitragsseiteWirdAusgeliefertUndUnbekannterBeitragIst404()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/beitrag.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);

        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Beitrag", html);
        Assert.Contains("Zurück zur Nachbarschaft", html);
        Assert.Contains("Antworten", html);

        var skript = await app.Client.GetAsync("/beitrag.js");
        Assert.Equal(HttpStatusCode.OK, skript.StatusCode);

        var unbekannt = await app.Client.GetAsync($"/api/mys/v1/beitraege/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task ThementreffpunktSeiteUmschalterLeereMeldungUndLinkbildung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/thema.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("nur mein Ort", html);
        Assert.Contains("überall", html);
        Assert.Contains("Zu diesem Thema gibt es noch keine Beiträge.", html);
        Assert.Contains("x-hashtagtext", html);

        var skript = await app.Client.GetStringAsync("/thema.js");
        Assert.Contains("/themen/", skript);
        Assert.Contains("ueberall", skript);
        Assert.Contains("ort_id", skript);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);

        // /thema/<tag> liefert dieselbe Seite aus (A15-Adresse).
        var pfad = await app.Client.GetAsync("/thema/hilfe");
        Assert.Equal(HttpStatusCode.OK, pfad.StatusCode);
        Assert.Equal("text/html", pfad.Content.Headers.ContentType?.MediaType);
        var pfadHtml = await pfad.Content.ReadAsStringAsync();
        Assert.Contains("nur mein Ort", pfadHtml);

        // sw.js: Fassung erhoeht, thema.html/thema.js in der Positivliste.
        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("var FASSUNG = 'v30';", sw);
        Assert.Contains("'thema.html'", sw);
        Assert.Contains("'thema.js'", sw);

        // Linkbildung: #wort -> /thema/wort, a#b bleibt Text (Textknoten, kein HTML).
        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("setzeTextMitHashtags", appJs);
        Assert.Contains("normiereTag", appJs);
        Assert.Contains("'thema/'", appJs);
        Assert.Contains("istTrennzeichen(text.charAt(i - 1))", appJs);
        Assert.Contains("document.createTextNode", appJs);
        Assert.DoesNotContain("innerHTML", appJs, StringComparison.Ordinal);

        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("x-hashtagtext", beitragHtml);
        var startHtml = await app.Client.GetStringAsync("/");
        Assert.Contains("x-hashtagtext", startHtml);
    }

    [Fact]
    public async Task AntwortformularWirdAusgeliefertUndAntwortOhneSitzungIst401()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/beitrag.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("<textarea", html);
        Assert.Contains("Reichweite:", html);
        Assert.Contains("Mit der Adresse auch außerhalb lesbar.", html);
        Assert.Contains("Antwort senden", html);

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("crypto.randomUUID", skript);
        Assert.Contains("/antworten", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var antwort = await app.Client.PostAsync(
            $"/api/mys/v1/beitraege/{Guid.NewGuid()}/antworten",
            new StringContent(
                "{\"text\":\"Das ist eine Antwort.\",\"idempotenz_schluessel\":\"" + Guid.NewGuid() + "\"}",
                System.Text.Encoding.UTF8,
                "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, antwort.StatusCode);
    }

    [Fact]
    public async Task SchreibseiteWirdAusgeliefertUndAushangOhneSitzungIst401()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/schreiben.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("<textarea", html);
        Assert.Contains("Nachricht", html);
        Assert.Contains("Frage", html);
        Assert.Contains("Gesuch", html);
        Assert.Contains("Biete", html);
        Assert.Contains("Verschenke", html);
        Assert.Contains("Termin", html);
        Assert.Contains("Warnung", html);
        Assert.Contains("Verloren/Gefunden", html);
        Assert.Contains("Öffentlich — mit der Adresse auch außerhalb lesbar.", html);
        Assert.Contains("Senden", html);
        Assert.DoesNotContain("Aushang", html);

        var skript = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("crypto.randomUUID", skript);
        Assert.Contains("/beitraege", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("/schreiben.html", start);

        var aushang = await app.Client.PostAsync(
            "/api/mys/v1/beitraege",
            new StringContent(
                "{\"text\":\"Das ist ein Aushang.\",\"art\":\"Nachricht\",\"idempotenz_schluessel\":\"" + Guid.NewGuid() + "\"}",
                System.Text.Encoding.UTF8,
                "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, aushang.StatusCode);
    }

    [Fact]
    public async Task AnmeldeseiteWirdAusgeliefertUndKontoWegeOhneSitzung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/anmelden.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Anmelden", html);
        Assert.Contains("Konto anlegen", html);
        Assert.Contains("Passwort vergessen", html);
        Assert.Contains("E-Mail", html);
        Assert.Contains("Anzeigename", html);
        Assert.Contains("Abmelden", html);

        var skript = await app.Client.GetStringAsync("/anmelden.js");
        Assert.Contains("/konto/anmeldung", skript);
        Assert.Contains("/konto/registrierung", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("/anmelden.html", start);

        var anmeldung = await app.Client.PostAsync(
            "/api/mys/v1/konto/anmeldung",
            new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, anmeldung.StatusCode);

        var abmeldung = await app.Client.PostAsync(
            "/api/mys/v1/konto/abmeldung",
            new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, abmeldung.StatusCode);
    }

    [Fact]
    public async Task KontoseiteWirdAusgeliefertUndKontoWegeOhneSitzung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/konto.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Mein Konto", html);
        Assert.Contains("Anzeigename", html);
        Assert.Contains("Ort wechseln", html);
        Assert.Contains("Sitzungen", html);
        Assert.Contains("Konto endgültig löschen", html);
        Assert.Contains("Abmelden", html);

        var skript = await app.Client.GetStringAsync("/konto.js");
        Assert.Contains("/konto/anzeigename", skript);
        Assert.Contains("/konto/wohnort", skript);
        Assert.Contains("/konto/ortsbestaetigung", skript);
        Assert.Contains("/konto/sitzungen", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var anmelden = await app.Client.GetStringAsync("/anmelden.html");
        Assert.Contains("/konto.html", anmelden);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("/konto.html", start);

        var sitzungen = await app.Client.GetAsync("/api/mys/v1/konto/sitzungen");
        Assert.Equal(HttpStatusCode.Unauthorized, sitzungen.StatusCode);

        var loeschen = await app.Client.DeleteAsync("/api/mys/v1/konto/konto");
        Assert.Equal(HttpStatusCode.Unauthorized, loeschen.StatusCode);
    }

    [Fact]
    public async Task SitzungAbmeldenOhneSitzungIst401UndKontoJsNutztNeuenWeg()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/konto.js");
        Assert.Contains("/konto/sitzungen/", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var abmelden = await app.Client.DeleteAsync($"/api/mys/v1/konto/sitzungen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, abmelden.StatusCode);
    }

    [Fact]
    public async Task GespraechsseiteWirdAusgeliefertUndKontaktWegeOhneSitzung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/gespraeche.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Anfragen", html);
        Assert.Contains("Gespräche", html);

        var skript = await app.Client.GetStringAsync("/gespraeche.js");
        Assert.Contains("/kontaktanfragen", skript);
        Assert.Contains("/gespraeche/", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("/gespraeche.html", start);

        var beitrag = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains(">Ich helfe</button>", beitrag);
        Assert.DoesNotContain("disabled aria-disabled=\"true\">Ich helfe", beitrag);

        var anfrage = await app.Client.PostAsync(
            "/api/mys/v1/kontaktanfragen",
            new StringContent(
                "{\"bezugBeitragId\":\"" + Guid.NewGuid() + "\"}",
                System.Text.Encoding.UTF8,
                "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, anfrage.StatusCode);

        var anfragen = await app.Client.GetAsync("/api/mys/v1/kontaktanfragen");
        Assert.Equal(HttpStatusCode.Unauthorized, anfragen.StatusCode);

        var gespraeche = await app.Client.GetAsync("/api/mys/v1/gespraeche");
        Assert.Equal(HttpStatusCode.Unauthorized, gespraeche.StatusCode);

        var nachrichten = await app.Client.GetAsync($"/api/mys/v1/gespraeche/{Guid.NewGuid()}/nachrichten");
        Assert.Equal(HttpStatusCode.Unauthorized, nachrichten.StatusCode);
    }

    [Fact]
    public async Task TerminseiteWirdAusgeliefertUndKalenderOhneSitzung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/termine.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Veranstaltungen", html);
        Assert.Contains("Heute im Ort", html);

        var skript = await app.Client.GetStringAsync("/termine.js");
        Assert.Contains("/termine", skript);
        Assert.Contains("/beitraege", skript);
        Assert.Contains("Warnung", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var termine = await app.Client.GetAsync($"/api/mys/v1/termine?ort_id={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, termine.StatusCode);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("/termine.html", start);
        Assert.DoesNotContain("disabled\" aria-disabled=\"true\">Veranstaltungen", start);
    }

    [Fact]
    public async Task MetaLiefertKopfquelle()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/api/mys/v1/meta");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var root = dokument.RootElement;
        Assert.True(root.TryGetProperty("mys", out var mys));
        Assert.True(root.TryGetProperty("rwi", out var rwi));
        Assert.True(mys.GetBoolean());
        Assert.True(rwi.ValueKind == JsonValueKind.True || rwi.ValueKind == JsonValueKind.False);
    }

    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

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

    private static async Task ModeratorRolleAnlegenAsync(Guid kontoId)
    {
        var repository = new RolleRepository(Db());
        Guid rolleId;
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var vorhanden = await connection.ExecuteScalarAsync<Guid?>(
                "SELECT rolle_id FROM rolle WHERE name = @Name;",
                new { Name = ModerationsRegeln.RolleModerator });
            rolleId = vorhanden ?? await repository.AnlegenAsync(ModerationsRegeln.RolleModerator, "Moderation");
        }

        await repository.ZuordnenAsync(kontoId, rolleId);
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

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
                new
                {
                    Status = bestaetigt
                        ? KontoRegeln.OrtszugehoerigkeitBestaetigt
                        : KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
                    Id = kontoId
                });
        }

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        return (kontoId, cookie!);
    }

    [Fact]
    public async Task ModerationsseiteWirdAusgeliefertUndMeldeeingangNurFuerModerator()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/moderation.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        Assert.Equal("text/html", seite.Content.Headers.ContentType?.MediaType);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Moderation", html);
        Assert.Contains("Meldungen", html);

        var skript = await app.Client.GetStringAsync("/moderation.js");
        Assert.Contains("/meldungen", skript);
        Assert.Contains("entscheidung", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var start = await app.Client.GetStringAsync("/");
        Assert.DoesNotContain("/moderation.html", start);

        var ohneSitzung = await app.Client.GetAsync($"{Basis}/meldungen");
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var (_, cookieOhneRolle) = await RegistriereUndMeldeAnAsync(app, ortId, "ohne@example.de");
        var ohneRolle = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen", cookieOhneRolle));
        Assert.Equal(HttpStatusCode.Forbidden, ohneRolle.StatusCode);

        var (moderator, cookieModerator) = await RegistriereUndMeldeAnAsync(app, ortId, "moderator@example.de");
        await ModeratorRolleAnlegenAsync(moderator);
        var mitRolle = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen", cookieModerator));
        Assert.Equal(HttpStatusCode.OK, mitRolle.StatusCode);
    }

    [Fact]
    public async Task BeitragsseiteZusagenUndZusagelisteNurFuerVerfasser()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("/zusagen", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var (verfasser, cookieVerfasser) = await RegistriereUndMeldeAnAsync(app, ortId, "verfasser@example.de");
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);
        var (_, cookieDritter) = await RegistriereUndMeldeAnAsync(app, ortId, "dritter@example.de");

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);

        // Ohne Sitzung: 401.
        var ohneSitzung = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}/zusagen");
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        // Konto ohne bestaetigte Ortszugehoerigkeit: 403.
        var unbestaetigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}/zusagen", cookieUnbestaetigt));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigt.StatusCode);

        // Ein Dritter sagt zu; der Verfasser sieht die Liste mit anzeigename.
        var zusage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/zusagen", cookieDritter));
        Assert.Equal(HttpStatusCode.Created, zusage.StatusCode);

        var verfasserListe = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}/zusagen", cookieVerfasser));
        Assert.Equal(HttpStatusCode.OK, verfasserListe.StatusCode);
        var json = await verfasserListe.Content.ReadAsStringAsync();
        Assert.Contains("anzeigename", json);
        Assert.Contains("Anna", json);

        // Ein Dritter: 403.
        var dritter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}/zusagen", cookieDritter));
        Assert.Equal(HttpStatusCode.Forbidden, dritter.StatusCode);
    }

    [Fact]
    public async Task BeitragsseiteBearbeitenUndLoeschenNurFuerVerfasser()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("'PATCH'", skript);
        Assert.Contains("'DELETE'", skript);
        Assert.Contains("/beitraege/", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var (verfasser, cookieVerfasser) = await RegistriereUndMeldeAnAsync(app, ortId, "verfasser@example.de");
        var (_, cookieDritter) = await RegistriereUndMeldeAnAsync(app, ortId, "dritter@example.de");

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);

        // Einzelbeitrag: eigener_beitrag true fuer den Verfasser, false fuer einen Dritten.
        var verfasserSicht = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}", cookieVerfasser));
        Assert.Equal(HttpStatusCode.OK, verfasserSicht.StatusCode);
        using (var dokument = JsonDocument.Parse(await verfasserSicht.Content.ReadAsStringAsync()))
        {
            Assert.True(dokument.RootElement.GetProperty("beitrag").GetProperty("eigener_beitrag").GetBoolean());
        }

        var dritterSicht = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}", cookieDritter));
        Assert.Equal(HttpStatusCode.OK, dritterSicht.StatusCode);
        using (var dokument = JsonDocument.Parse(await dritterSicht.Content.ReadAsStringAsync()))
        {
            Assert.False(dokument.RootElement.GetProperty("beitrag").GetProperty("eigener_beitrag").GetBoolean());
        }

        // PATCH ohne Sitzung: 401.
        var patchOhneSitzung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", null, new { text = "Ein neuer Text fuer den Aushang." }));
        Assert.Equal(HttpStatusCode.Unauthorized, patchOhneSitzung.StatusCode);

        // PATCH eines fremden Beitrags: 403.
        var patchFremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookieDritter, new { text = "Ein neuer Text fuer den Aushang." }));
        Assert.Equal(HttpStatusCode.Forbidden, patchFremd.StatusCode);

        // PATCH des eigenen Beitrags mit gueltigem Text: 200 mit bearbeitet_am.
        var patchEigen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookieVerfasser, new { text = "Ein neuer Text fuer den Aushang." }));
        Assert.Equal(HttpStatusCode.OK, patchEigen.StatusCode);
        using (var dokument = JsonDocument.Parse(await patchEigen.Content.ReadAsStringAsync()))
        {
            Assert.Equal(beitragId, dokument.RootElement.GetProperty("beitrag_id").GetGuid());
            Assert.NotEqual(JsonValueKind.Null, dokument.RootElement.GetProperty("bearbeitet_am").ValueKind);
        }

        // DELETE eines fremden Beitrags: 403.
        var deleteFremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragId}", cookieDritter));
        Assert.Equal(HttpStatusCode.Forbidden, deleteFremd.StatusCode);

        // DELETE des eigenen Beitrags: 204.
        var deleteEigen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragId}", cookieVerfasser));
        Assert.Equal(HttpStatusCode.NoContent, deleteEigen.StatusCode);
    }

    [Fact]
    public async Task BeitragsseiteBlockierenUndAufheben()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("'/sperren'", skript);
        Assert.Contains("bezugBeitragId", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var (verfasser, cookieVerfasser) = await RegistriereUndMeldeAnAsync(app, ortId, "verfasser@example.de");
        var (_, cookieNachbar) = await RegistriereUndMeldeAnAsync(app, ortId, "nachbar@example.de");

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);

        // Blockieren ohne Sitzung: 401.
        var ohneSitzung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", null, new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        // Nachbar blockiert den Verfasser ueber den Beitrag: 201 mit sperreId.
        var blockieren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieNachbar, new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.Created, blockieren.StatusCode);
        Guid sperreId;
        using (var dokument = JsonDocument.Parse(await blockieren.Content.ReadAsStringAsync()))
        {
            sperreId = dokument.RootElement.GetProperty("sperreId").GetGuid();
            Assert.NotEqual(Guid.Empty, sperreId);
        }

        // Aufheben einer fremden Sperre: 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sperren/{sperreId}", cookieVerfasser));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Aufheben der eigenen Sperre: 204.
        var eigen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sperren/{sperreId}", cookieNachbar));
        Assert.Equal(HttpStatusCode.NoContent, eigen.StatusCode);

        // Blockieren des eigenen Beitrags: 400.
        var eigener = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieVerfasser, new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.BadRequest, eigener.StatusCode);

        // Unbekannter Beitrag: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieNachbar, new { bezugBeitragId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task SperrenBestehtBereits_409()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (verfasser, _) = await RegistriereUndMeldeAnAsync(app, ortId, "verfasser@example.de");
        var (_, cookieNachbar) = await RegistriereUndMeldeAnAsync(app, ortId, "nachbar@example.de");

        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);

        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieNachbar, new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);

        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieNachbar, new { bezugBeitragId = beitragId }));
        Assert.Equal(HttpStatusCode.Conflict, zweite.StatusCode);

        var direkt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieNachbar, new { blockiertesKontoId = verfasser }));
        Assert.Equal(HttpStatusCode.Conflict, direkt.StatusCode);
    }

    [Fact]
    public async Task InitiativeGruendenOberflaeche_A3()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("Initiative gründen", beitragHtml);
        Assert.Contains("beitrag.eigener_beitrag === true && !beitrag.initiative_id", beitragHtml);
        Assert.Contains("Öffentlich sichtbar wird nur der Beitrag; die Gruppe bleibt intern.", beitragHtml);
        Assert.Contains("initiative_titel", beitragHtml);
        Assert.Contains("/initiative.html?id=", beitragHtml);
        Assert.Contains("dankeUmschalten()", beitragHtml);
        Assert.DoesNotContain("(folgt)", beitragHtml);

        var beitragJs = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("'/initiativen'", beitragJs);
        Assert.Contains("ursprung_beitrag_id", beitragJs);
        Assert.DoesNotContain("localStorage", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", beitragJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", beitragJs, StringComparison.OrdinalIgnoreCase);

        // Gegenbeispiel: ohne Sitzung ist Gruenden 401.
        var ohneSitzung = await app.Client.PostAsJsonAsync(
            $"{Basis}/initiativen", new { ursprung_beitrag_id = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);
    }

    [Fact]
    public async Task BeitrittOberflaeche_A3()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("beitrag.initiative_id", beitragHtml);
        Assert.Contains("beitrag.initiative_mitglied", beitragHtml);
        Assert.Contains("beitrittUmschalten()", beitragHtml);
        Assert.Contains("dankeUmschalten()", beitragHtml);
        Assert.DoesNotContain("(folgt)", beitragHtml);
        Assert.DoesNotContain("disabled aria-disabled=\"true\">Beitritt", beitragHtml);

        var beitragJs = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("'/initiativen/'", beitragJs);
        Assert.Contains("'/mitglieder'", beitragJs);
        Assert.Contains("initiative_id", beitragJs);
        Assert.Contains("initiative_mitglied", beitragJs);
        Assert.DoesNotContain("localStorage", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", beitragJs, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", beitragJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", beitragJs, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InitiativeOberflaeche_A10()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var initiativeHtml = await app.Client.GetStringAsync("/initiative.html");
        Assert.Contains("Zurück zur Nachbarschaft", initiativeHtml);
        Assert.Contains("Weiterempfehlen", initiativeHtml);
        Assert.Contains("Erneut versuchen", initiativeHtml);
        Assert.Contains("Zum Beitrag", initiativeHtml);
        Assert.Contains("Zum Ergebnis", initiativeHtml);
        Assert.Contains("Öffentlich sichtbar ist nur der Beitrag; die Gruppe bleibt intern.", initiativeHtml);
        Assert.Contains("Diese Initiative nimmt keine neuen Mitglieder auf.", initiativeHtml);
        Assert.Contains("Beitritt", initiativeHtml);
        Assert.Contains("Austritt", initiativeHtml);

        var initiativeJs = await app.Client.GetStringAsync("/initiative.js");
        Assert.Contains("'/initiativen/'", initiativeJs);
        Assert.Contains("ursprung_beitrag_id", initiativeJs);
        Assert.Contains("ergebnis_beitrag_id", initiativeJs);
        Assert.Contains("titel", initiativeJs);
        Assert.Contains("ziel", initiativeJs);
        Assert.Contains("zustand", initiativeJs);
        Assert.Contains("/beitrag.html?id=", initiativeJs);
        Assert.Contains("'aktiv'", initiativeJs);
        Assert.Contains("'/mitglieder'", initiativeJs);
        Assert.DoesNotContain("localStorage", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", initiativeJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", initiativeJs, StringComparison.OrdinalIgnoreCase);

        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("/initiative.html?id=", beitragHtml);

        // Gegenbeispiel: Gast liest A10 ohne Konto; unbekannte Initiative ist 404, nicht 401.
        var gast = await app.Client.GetAsync($"{Basis}/initiativen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, gast.StatusCode);
    }

    [Fact]
    public async Task InitiativgruendenNimmtDieNutzlastDerOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoId);

        // Beispiel: genau die Nutzlast der Seite (ursprung_beitrag_id, titel, ziel) -> 201 mit initiativeId.
        var beispiel = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId, titel = "Mein Titel", ziel = "Mein Ziel" }));
        Assert.Equal(HttpStatusCode.Created, beispiel.StatusCode);
        using (var dokument = JsonDocument.Parse(await beispiel.Content.ReadAsStringAsync()))
        {
            Assert.NotEqual(Guid.Empty, dokument.RootElement.GetProperty("initiativeId").GetGuid());
        }

        // Gegenbeispiel: abweichende Schreibweise ohne Unterstrich -> 400.
        var gegenbeispiel = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprungBeitragId = beitragId, titel = "Mein Titel", ziel = "Mein Ziel" }));
        Assert.Equal(HttpStatusCode.BadRequest, gegenbeispiel.StatusCode);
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

    [Fact]
    public async Task ErgebnisVeroeffentlichenNimmtDieNutzlastDerOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitragId);

        var text = "Die Initiative hat den Platz erfolgreich begruent.";
        var vorschau = DateTimeOffset.UtcNow;
        var schluessel = "ergebnis-" + Guid.NewGuid();

        // Beispiel: genau die Nutzlast der Seite (text, vorschau_bestaetigt_am, idempotenz_schluessel) -> 201 mit beitrag_id.
        var beispiel = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookieLeitung,
            new { text, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.Created, beispiel.StatusCode);
        Guid ergebnisBeitragId;
        using (var dokument = JsonDocument.Parse(await beispiel.Content.ReadAsStringAsync()))
        {
            ergebnisBeitragId = dokument.RootElement.GetProperty("beitrag_id").GetGuid();
            Assert.NotEqual(Guid.Empty, ergebnisBeitragId);
        }

        // Wiederholung mit gleichem Schluessel und Text -> 200.
        var wiederholung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookieLeitung,
            new { text, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.OK, wiederholung.StatusCode);

        // Gegenbeispiel: ohne vorschau_bestaetigt_am -> 400.
        var ohneVorschau = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookieLeitung,
            new { text, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.BadRequest, ohneVorschau.StatusCode);

        // Gegenbeispiel: Nicht-Leitung -> 403.
        var nichtLeitung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookieMitglied,
            new { text, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.Forbidden, nichtLeitung.StatusCode);

        // Gegenbeispiel: unbekannte Initiative -> 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{Guid.NewGuid()}/ergebnis", cookieLeitung,
            new { text, vorschau_bestaetigt_am = vorschau, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task InitiativeAbschliessenUndWeiterfuehrenUeberDieOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitragId);

        // Gegenbeispiel: Nicht-Leitung abschliessen -> 403.
        var nichtLeitung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieMitglied));
        Assert.Equal(HttpStatusCode.Forbidden, nichtLeitung.StatusCode);

        // Gegenbeispiel: weiterfuehren aus aktiv -> 409.
        var ausAktiv = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/weiterfuehren", cookieLeitung));
        Assert.Equal(HttpStatusCode.Conflict, ausAktiv.StatusCode);

        // Beispiel: Leitung, POST abschliessen ohne Inhalt -> 200, zustand = abgeschlossen.
        var abschluss = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieLeitung));
        Assert.Equal(HttpStatusCode.OK, abschluss.StatusCode);
        using (var dokument = JsonDocument.Parse(await abschluss.Content.ReadAsStringAsync()))
        {
            Assert.Equal("abgeschlossen", dokument.RootElement.GetProperty("zustand").GetString());
        }

        // Beispiel: danach POST weiterfuehren ohne Inhalt -> 200, zustand = aktiv.
        var weiter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/weiterfuehren", cookieLeitung));
        Assert.Equal(HttpStatusCode.OK, weiter.StatusCode);
        using (var dokument = JsonDocument.Parse(await weiter.Content.ReadAsStringAsync()))
        {
            Assert.Equal("aktiv", dokument.RootElement.GetProperty("zustand").GetString());
        }

        // Beispiel: bei vorhandenem Ergebnisbeitrag sendet die Seite ergebnis_beitrag_id mit.
        var text = "Die Initiative hat den Platz erfolgreich begruent.";
        var ergebnis = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/ergebnis", cookieLeitung,
            new
            {
                text,
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                idempotenz_schluessel = "ergebnis-" + Guid.NewGuid()
            }));
        Assert.Equal(HttpStatusCode.Created, ergebnis.StatusCode);
        Guid ergebnisBeitragId;
        using (var dokument = JsonDocument.Parse(await ergebnis.Content.ReadAsStringAsync()))
        {
            ergebnisBeitragId = dokument.RootElement.GetProperty("beitrag_id").GetGuid();
        }

        var abschlussMitErgebnis = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieLeitung,
            new { ergebnis_beitrag_id = ergebnisBeitragId }));
        Assert.Equal(HttpStatusCode.OK, abschlussMitErgebnis.StatusCode);
        using (var dokument = JsonDocument.Parse(await abschlussMitErgebnis.Content.ReadAsStringAsync()))
        {
            Assert.Equal("abgeschlossen", dokument.RootElement.GetProperty("zustand").GetString());
        }
    }

    [Fact]
    public async Task LeitungsbereichNurFuerDieLeitung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var initiativeHtml = await app.Client.GetStringAsync("/initiative.html");
        Assert.Contains("initiative && initiative.leitung === true", initiativeHtml);
        Assert.Contains("Vorschau anzeigen", initiativeHtml);
        Assert.Contains("Ergebnis veröffentlichen", initiativeHtml);
        Assert.Contains("Öffentlich sichtbar ist nur dieser Text; die Gruppe bleibt intern.", initiativeHtml);
        Assert.Contains("Initiative abschließen", initiativeHtml);
        Assert.Contains("Weiterführen", initiativeHtml);
        Assert.Contains("initiative.zustand === 'abgeschlossen'", initiativeHtml);

        var initiativeJs = await app.Client.GetStringAsync("/initiative.js");
        Assert.Contains("vorschau_bestaetigt_am", initiativeJs);
        Assert.Contains("idempotenz_schluessel", initiativeJs);
        Assert.Contains("ergebnis_beitrag_id", initiativeJs);
        Assert.Contains("'/ergebnis'", initiativeJs);
        Assert.Contains("'/abschliessen'", initiativeJs);
        Assert.Contains("'/weiterfuehren'", initiativeJs);
        Assert.Contains("randomUUID", initiativeJs);
        Assert.DoesNotContain("localStorage", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", initiativeJs, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", initiativeJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", initiativeJs, StringComparison.OrdinalIgnoreCase);

        // Gast und Mitglied sehen den Leitungsbereich nicht: der Bereich haengt an leitung === true.
        var gast = await app.Client.GetAsync($"{Basis}/initiativen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, gast.StatusCode);
    }

    [Fact]
    public async Task StichwortsucheOberflaeche_A2()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("Stichwortsuche", start);
        Assert.Contains("id=\"stichwort\"", start);
        Assert.Contains("Suchen", start);
        Assert.Contains("Filter zurücksetzen", start);
        Assert.Contains("Zu diesem Stichwort gibt es in diesem Ort und Zeitraum keinen Beitrag.", start);

        // Die Startseitenlogik liegt in app.js (E-MYS-59); sie sendet genau /suche?q= mit encodeURIComponent.
        var skript = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("/suche?q=", skript);
        Assert.Contains("encodeURIComponent", skript);
        Assert.Contains("treffer", skript);
        Assert.Contains("sucheZuruecksetzen", skript);

        // Gegenbeispiel: keine absolute Adresse, kein innerHTML, kein window.confirm.
        Assert.DoesNotContain("innerHTML", start, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", start, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", start, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", start, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", start, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SchreibseiteA4TextZuerstUndFreiwilligeAngaben()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/schreiben.html");
        var textStelle = html.IndexOf("id=\"aushang-text\"", StringComparison.Ordinal);
        var artStelle = html.IndexOf("id=\"aushang-art\"", StringComparison.Ordinal);
        Assert.True(textStelle >= 0, "Textfeld fehlt.");
        Assert.True(artStelle >= 0, "Art-Auswahl fehlt.");
        Assert.True(textStelle < artStelle, "Das Textfeld muss vor der Art-Auswahl stehen.");
        Assert.Contains("autofocus", html);
        Assert.Contains("<option value=\"nicht_bestimmt\" selected>", html);
        Assert.Contains("Senden", html);
        Assert.DoesNotContain("Aushang", html);
        Assert.DoesNotContain("Thema", html);
        Assert.Contains("Ort (freiwillig)", html);
        Assert.Contains("Zeit (freiwillig)", html);
        Assert.Contains("Meinen Standort verwenden", html);
        Assert.Contains("Zeit löschen", html);

        var skript = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("ortNachbarnLaden", skript);
        Assert.Contains("nicht_bestimmt", skript);
        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("/nachbarn", appJs);
        Assert.Contains("geolocation", appJs);
        Assert.DoesNotContain("Aushang", skript);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SwFassungIstV18()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("var FASSUNG = 'v30';", sw);
    }

    [Fact]
    public async Task StartseiteFuerDichMitNachrichtenblockUndGaesteSatz()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.Contains("Für dich", html);
        Assert.Contains("Nachrichten", html);
        Assert.Contains("Regionale Neuigkeiten", html);
        Assert.Contains("Melde dich an, um Nachrichten zu sehen.", html);
        Assert.DoesNotContain("fetch(", html);

        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("if (this.konto)", appJs);
        Assert.Contains("nachrichtenLaden", appJs);
        Assert.Contains("/gespraeche", appJs);
    }

    [Fact]
    public async Task GespraechsseiteWertetKennungAusUndSetztLesestand()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/gespraeche.js");
        Assert.Contains("'gespraech'", skript);
        Assert.Contains("/gelesen", skript);
    }

    [Fact]
    public async Task SchreibseiteComposerMitChipsUndSenden()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/schreiben.html");

        Assert.Contains("aria-label=\"Senden\"", html);
        Assert.Equal(1, Zaehle(html, "<textarea"));
        Assert.Equal(1, Zaehle(html, "id=\"aushang-text\""));
        Assert.Contains("Art:", html);
        Assert.Contains("Ort:", html);
        Assert.Contains("Zeit:", html);
        Assert.Contains("Reichweite:", html);
        Assert.Contains("Keine Angabe", html);
        Assert.Contains("Standard", html);
        Assert.DoesNotContain(">Speichern<", html);
        Assert.DoesNotContain("Speichern</button>", html);

        var skript = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("/konto/voreinstellungen", skript);
        Assert.Contains("PATCH", skript);
        Assert.Contains("vorlaeufig", skript);
        Assert.Contains("bestaetigung", skript);
        Assert.Contains("enterGedrueckt", skript);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnzeigeNichtBestimmtOhneArtAbzeichen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("nicht_bestimmt", appJs);
        Assert.Contains("artAbzeichen", appJs);
        Assert.Contains("ortZeile", appJs);
        Assert.Contains("zeitZeile", appJs);

        var beitragJs = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("artAbzeichen", beitragJs);
        Assert.Contains("ortZeile", beitragJs);
        Assert.Contains("zeitZeile", beitragJs);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("artAbzeichen", start);
        Assert.Contains("artLabel", start);
        Assert.Contains("ortZeile", start);
        Assert.Contains("zeitZeile", start);

        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("artAbzeichen", beitragHtml);
        Assert.Contains("ortZeile", beitragHtml);
        Assert.Contains("zeitZeile", beitragHtml);
        Assert.Contains("bearbeiten-art", beitragHtml);
        Assert.Contains("bearbeiten-ort", beitragHtml);
        Assert.Contains("bearbeiten-zeit", beitragHtml);
    }

    [Fact]
    public async Task VorlageOberflaeche_A4()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/schreiben.html");
        Assert.Contains("Wer hat Lust auf", html);
        Assert.Contains("Spaziergang", html);
        Assert.Contains("Spieleabend", html);
        Assert.Contains("Gemeinsame Fahrt", html);
        Assert.Contains("Eine private Abholadresse gehört in das Gespräch, nicht in den Beitrag.", html);

        var skript = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("vorlageSetzen", skript);

        // Gegenbeispiel: keine absolute Adresse, kein localStorage, kein innerHTML, kein window.confirm.
        Assert.DoesNotContain("localStorage", html, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", html, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", html, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("localStorage", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("window.confirm", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        // Ein Klick auf eine Vorlage sendet nichts: der Vorlagenpfad enthaelt kein fetch.
        var start = skript.IndexOf("vorlageSetzen(text)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var ende = skript.IndexOf("darfSchreiben()", start, StringComparison.Ordinal);
        Assert.True(ende > start);
        var vorlagenpfad = skript[start..ende];
        Assert.DoesNotContain("fetch", vorlagenpfad, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignalrBibliothekWirdAusgeliefert()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/lib/signalr/signalr.min.js");
        Assert.Contains("HubConnectionBuilder", skript);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EchtzeitSkriptRegistriertBehandlungVorStartUndTraegtKeineInhalte()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/js/echtzeit.js");
        Assert.Contains("mys:hinweis", skript);
        Assert.Contains("mys:abgleich", skript);
        Assert.Contains("Changed", skript);
        Assert.Contains("detail: { bereich: bereich }", skript);
        Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);

        var behandlung = skript.IndexOf("on('Changed'", StringComparison.Ordinal);
        var start = skript.IndexOf("verbindung.start()", StringComparison.Ordinal);
        Assert.True(behandlung >= 0, "Changed-Behandlung fehlt.");
        Assert.True(start > behandlung, "Die Behandlung muss vor dem Start registriert werden.");
    }

    [Fact]
    public async Task EchtzeitAnsichtenLadenSignalrUndEchtzeitSkript()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in new[]
                 {
                     "/", "/beitrag.html", "/gespraeche.html",
                     "/initiative.html", "/termine.html", "/terminwahl.html"
                 })
        {
            var html = await app.Client.GetStringAsync(pfad);
            Assert.Contains("/lib/signalr/signalr.min.js", html);
            Assert.Contains("/js/echtzeit.js", html);
        }
    }

    [Fact]
    public async Task StartseiteWirdKomprimiertAusgeliefert()
    {
        await using var app = new TestAnwendung(ConnectionString());

        using var anfrage = new HttpRequestMessage(HttpMethod.Get, "/");
        anfrage.Headers.AcceptEncoding.ParseAdd("gzip, br");
        var antwort = await app.Client.SendAsync(anfrage);
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Contains(antwort.Content.Headers.ContentEncoding, e => e == "gzip" || e == "br");

        var ohne = await app.Client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, ohne.StatusCode);
        Assert.Empty(ohne.Content.Headers.ContentEncoding);
    }

    [Fact]
    public async Task StartseiteLaedtEchtzeitUndBootstrapNachErsterAnzeige()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.DoesNotContain("<script src=\"./lib/signalr/signalr.min.js\"", html);
        Assert.DoesNotContain("<script src=\"./js/echtzeit.js\"", html);
        Assert.DoesNotContain("<script src=\"./lib/bootstrap/bootstrap.bundle.min.js\"", html);
        Assert.Contains("<script src=\"./lib/alpinejs/alpine.min.js\"", html);
        Assert.Contains("./lib/signalr/signalr.min.js", html);
        Assert.Contains("./js/echtzeit.js", html);
        Assert.Contains("./lib/bootstrap/bootstrap.bundle.min.js", html);
        Assert.Contains("DOMContentLoaded", html);
    }

    [Fact]
    public async Task EchtzeitAnsichtenReagierenAufBereicheUndAbgleich()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var erwartet = new Dictionary<string, string[]>
        {
            ["/termine.js"] = new[] { "calendar" },
            ["/terminwahl.js"] = new[] { "calendar", "poll" },
            ["/initiative.js"] = new[] { "board" }
        };

        foreach (var eintrag in erwartet)
        {
            var skript = await app.Client.GetStringAsync(eintrag.Key);
            Assert.Contains("document.addEventListener('mys:hinweis'", skript);
            Assert.Contains("mys:abgleich", skript);
            foreach (var bereich in eintrag.Value)
            {
                Assert.Contains("'" + bereich + "'", skript);
            }
            Assert.DoesNotContain("http://", skript, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", skript, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("innerHTML", skript, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task BereichsleisteFuehrtZuHilfeUndAktiv()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.Contains("href=\"./index.html?bereich=hilfe\"", html);
        Assert.Contains("href=\"./index.html?bereich=aktiv\"", html);
        Assert.DoesNotContain("nav-link disabled\" aria-disabled=\"true\">Nachbarschaftshilfe", html);
        Assert.DoesNotContain("nav-link disabled\" aria-disabled=\"true\">Gemeinsam aktiv", html);
        Assert.Contains("x-text=\"bereichTitel\"", html);
        Assert.Contains("Noch keine Gesuche oder Angebote in deiner Nachbarschaft.", html);
        Assert.Contains("Noch nichts Gemeinsames in deiner Nachbarschaft.", html);
    }

    [Fact]
    public async Task BereichsartenWerdenAusAbfrageGelesen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("location.search", skript);
        Assert.Contains("bereichLesen", skript);
        Assert.Contains("bereichArten", skript);
        Assert.Contains("bereichSetzen", skript);
        Assert.Contains("'Gesuch', 'Biete', 'Verschenke'", skript);
        Assert.Contains("'Frage', 'Termin'", skript);
        Assert.Contains("this.gewaehlteArten = this.bereichArten();", skript);
        Assert.DoesNotContain("this.gewaehlteArten = [];", skript);
    }

    [Fact]
    public async Task SchreibenKnopfFuehrtMitBereichZuA4()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.Contains("schreiben.html?bereich=hilfe", html);
        Assert.Contains("schreiben.html?bereich=aktiv", html);
    }

    [Fact]
    public async Task SchreibseiteKenntBereichsartUndRueckweg()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("bereichLesen", skript);
        Assert.Contains("bereichArt", skript);
        Assert.Contains("'Gesuch'", skript);
        Assert.Contains("'Frage'", skript);
        Assert.Contains("this.bereichArt() || this.voreinstellungen.art", skript);
        Assert.Contains("zurueckAdresse", skript);

        var html = await app.Client.GetStringAsync("/schreiben.html");
        Assert.Contains(":href=\"zurueckAdresse\"", html);
        Assert.DoesNotContain("href=\"./\"", html);
    }

    [Fact]
    public async Task DankeKnopfIstBedienbarUndOhneZaehler()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("@click=\"dankeUmschalten()\"", html);
        Assert.Contains("x-text=\"dankeGesagt ? 'Danke gesagt' : 'Danke'\"", html);
        Assert.Contains(":aria-pressed", html);
        Assert.DoesNotContain(">Danke <span class=\"small\">(folgt)</span>", html);
    }

    [Fact]
    public async Task DankeOhneAblage()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("dankeGesagt: false", skript);
        var start = skript.IndexOf("dankeUmschalten() {", StringComparison.Ordinal);
        Assert.True(start >= 0, "dankeUmschalten fehlt.");
        var ende = skript.IndexOf("},", start, StringComparison.Ordinal);
        Assert.True(ende > start, "Ende von dankeUmschalten fehlt.");
        var rumpf = skript.Substring(start, ende - start);
        Assert.DoesNotContain("fetch(", rumpf, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", rumpf, StringComparison.Ordinal);
        Assert.DoesNotContain("Mys.", rumpf, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KontaktanfragenSeiteWirdAusgeliefert()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/kontaktanfragen.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("Kontaktanfragen", html);
        Assert.Contains("Annehmen", html);
        Assert.Contains("Ablehnen", html);
        Assert.Contains("Zurückziehen", html);
        Assert.Contains("Keine offenen Kontaktanfragen", html);
    }

    [Fact]
    public async Task KontaktanfragenSkriptUndSwFassung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetAsync("/kontaktanfragen.js");
        Assert.Equal(HttpStatusCode.OK, skript.StatusCode);

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("kontaktanfragen.js", sw);
        Assert.Contains("var FASSUNG = 'v30';", sw);
    }

    [Fact]
    public async Task KontaktanfragenLinkInStartUndGespraechen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("./kontaktanfragen.html", start);

        var gespraeche = await app.Client.GetStringAsync("/gespraeche.html");
        Assert.Contains("./kontaktanfragen.html", gespraeche);
    }

    [Fact]
    public async Task BlockierungenSeiteSkriptSwUndKontoVerweis()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/blockierungen.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var html = await seite.Content.ReadAsStringAsync();
        Assert.Contains("<h1 class=\"h4 mb-0\">Blockierte Personen</h1>", html);
        Assert.Contains("Freigeben", html);
        Assert.Contains("Du hast niemanden blockiert.", html);

        var skript = await app.Client.GetAsync("/blockierungen.js");
        Assert.Equal(HttpStatusCode.OK, skript.StatusCode);

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("blockierungen.js", sw);
        Assert.Contains("var FASSUNG = 'v30';", sw);

        var konto = await app.Client.GetStringAsync("/konto.html");
        Assert.Contains("./blockierungen.html", konto);
    }

    [Fact]
    public async Task BeitragBearbeitenFormularHatReichweiteUndSkriptSendetKreis()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("bearbeitenKreis", html);
        Assert.Contains("Öffentlich — mit der Adresse auch außerhalb lesbar.", html);

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("bearbeitenKreis", skript);
        Assert.Contains("kreis: this.bearbeitenKreis", skript);

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("var FASSUNG = 'v30';", sw);
    }

    [Fact]
    public async Task UngelesenAmOrtZeigtHinweisUndRuftDienst()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.Contains("ungelesenAmOrt", html);

        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("/ungelesen", appJs);
        Assert.Contains("/gelesen", appJs);
    }

    [Fact]
    public async Task LeihangeboteInDerNachbarschaftshilfe()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/");
        Assert.Contains("Fähigkeiten und Leihangebote", html);
        Assert.Contains("bereich === 'hilfe'", html);

        var appJs = await app.Client.GetStringAsync("/app.js");
        Assert.Contains("/leihangebote", appJs);

        var schreibenHtml = await app.Client.GetStringAsync("/schreiben.html");
        Assert.Contains("Leihangebot", schreibenHtml);

        var schreibenJs = await app.Client.GetStringAsync("/schreiben.js");
        var beitragAufruf = schreibenJs.IndexOf("'/beitraege'", StringComparison.Ordinal);
        var leihAufruf = schreibenJs.IndexOf("/leihangebot", StringComparison.Ordinal);
        Assert.True(beitragAufruf >= 0, "Beitragsaufruf fehlt.");
        Assert.True(leihAufruf > beitragAufruf, "Leihangebot-Aufruf muss nach dem Beitragsaufruf stehen.");
        Assert.Contains("Das Leihangebot konnte nicht gespeichert werden.", schreibenJs);
    }

    [Fact]
    public async Task LeihangebotAmBeitragAnzeigenUndZurueckziehen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("beitrag.leihangebot", html);
        Assert.Contains("Leihangebot zurückziehen", html);
        Assert.Contains("@click=\"leihangebotZurueckziehen()\"", html);
        Assert.Contains("'Fähigkeit' : 'Leihe'", html);

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("leihangebotZurueckziehen()", skript);
        Assert.Contains("'/leihangebote/'", skript);
        Assert.Contains("credentials: 'same-origin'", skript);
    }

    [Fact]
    public async Task PersoenlicherUndOrtstreffpunktSeitenSchalterUndKennzeichnung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var personHtml = await app.Client.GetStringAsync("/person.html");
        Assert.Contains("Noch keine Beiträge.", personHtml);
        Assert.Contains("Alle Beiträge des Ortes", personHtml);
        Assert.Contains("x-hashtagtext", personHtml);

        var personJs = await app.Client.GetStringAsync("/person.js");
        Assert.Contains("/personen/", personJs);
        Assert.Contains("/beitraege", personJs);
        Assert.DoesNotContain("innerHTML", personJs, StringComparison.Ordinal);

        var ortHtml = await app.Client.GetStringAsync("/ort.html");
        Assert.Contains("Noch keine Beiträge in diesem Ort.", ortHtml);
        Assert.Contains("Nur auf dem Ortstreffpunkt", ortHtml);
        Assert.Contains("Ort wählen", ortHtml);
        Assert.Contains("x-hashtagtext", ortHtml);

        var ortJs = await app.Client.GetStringAsync("/ort.js");
        Assert.Contains("/beitraege", ortJs);
        Assert.Contains("nur_ort=1", ortJs);
        Assert.DoesNotContain("innerHTML", ortJs, StringComparison.Ordinal);

        // /person/<kennung> liefert person.html.
        var pfad = await app.Client.GetAsync($"/person/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, pfad.StatusCode);
        Assert.Equal("text/html", pfad.Content.Headers.ContentType?.MediaType);
        var pfadHtml = await pfad.Content.ReadAsStringAsync();
        Assert.Contains("Noch keine Beiträge.", pfadHtml);

        // Schalter im Composer und Vorauswahl.
        var schreibenHtml = await app.Client.GetStringAsync("/schreiben.html");
        Assert.Contains("Nur auf dem Ortstreffpunkt veröffentlichen", schreibenHtml);
        Assert.Contains("Bleibt über die Adresse öffentlich lesbar — nur nicht auf deinem persönlichen Treffpunkt.", schreibenHtml);
        var schreibenJs = await app.Client.GetStringAsync("/schreiben.js");
        Assert.Contains("nur_ort", schreibenJs);
        Assert.Contains("treffpunktart", schreibenJs);
        Assert.Contains("persoenlich_und_ort", schreibenJs);

        // Kennzeichnung am Einzelbeitrag.
        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        Assert.Contains("Nur auf dem Ortstreffpunkt", beitragHtml);
        Assert.Contains("verfasser_konto_id", beitragHtml);

        // sw.js: Fassung erhöht, neue Dateien in der Positivliste.
        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("var FASSUNG = 'v30';", sw);
        Assert.Contains("'person.html'", sw);
        Assert.Contains("'person.js'", sw);
        Assert.Contains("'ort.html'", sw);
        Assert.Contains("'ort.js'", sw);

        // Nav-Eintrag.
        var startHtml = await app.Client.GetStringAsync("/");
        Assert.Contains("Ortstreffpunkt", startHtml);
        Assert.Contains("./ort.html", startHtml);
    }

    [Fact]
    public async Task OrtstreffpunktRelevanzFilterStichwortsucheUndLesungsaufruf()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var ortHtml = await app.Client.GetStringAsync("/ort.html");
        Assert.Contains(
            "Zuerst, was in den letzten 24 Stunden kam. Danach die meistgelesenen Beiträge, dann die von gut vernetzten Nachbarn, dann die neuesten.",
            ortHtml);
        Assert.Contains("Zeitachse", ortHtml);
        Assert.Contains("Alle Zeiträume", ortHtml);
        Assert.Contains("Letzte 7 Tage", ortHtml);
        Assert.Contains("Älter", ortHtml);
        Assert.Contains(">Art<", ortHtml);
        Assert.Contains("Stichwort", ortHtml);
        Assert.Contains("Suchen", ortHtml);
        Assert.Contains("Filter zurücksetzen", ortHtml);
        Assert.Contains("Suche läuft …", ortHtml);
        Assert.Contains("Weitere laden", ortHtml);
        Assert.Contains("Nur auf dem Ortstreffpunkt", ortHtml);
        Assert.DoesNotContain("Ältere laden", ortHtml);

        var ortJs = await app.Client.GetStringAsync("/ort.js");
        Assert.Contains("ordnung", ortJs);
        Assert.Contains("'relevanz'", ortJs);
        Assert.Contains("seite", ortJs);
        Assert.Contains("hatMehr", ortJs);
        Assert.Contains("weitereLaden", ortJs);
        Assert.Contains("/suche?q=", ortJs);
        Assert.Contains("artLabel", ortJs);
        Assert.Contains("zeitraumBerechnen", ortJs);
        Assert.DoesNotContain("innerHTML", ortJs, StringComparison.Ordinal);

        // Lesung zaehlt beim Oeffnen der Beitragsseite, nicht in Listen.
        var beitragJs = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("/lesung", beitragJs);
        Assert.Contains("lesungVermerken", beitragJs);
        Assert.Contains("verfasser_konto_id", beitragJs);
        foreach (var liste in new[] { "/app.js", "/ort.js", "/thema.js", "/person.js" })
        {
            var skript = await app.Client.GetStringAsync(liste);
            Assert.DoesNotContain("/lesung", skript, StringComparison.Ordinal);
        }

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("var FASSUNG = 'v30';", sw);
    }
}
