using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class PwaOfflineTests
{
    private sealed class TestVersandNaht : IVersandNaht
    {
        public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
        {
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
                    services.AddSingleton<IVersandNaht>(new TestVersandNaht());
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

    private static readonly string[] HtmlSeiten =
    {
        "/anmelden.html",
        "/beitrag.html",
        "/gespraeche.html",
        "/index.html",
        "/initiative.html",
        "/konto.html",
        "/moderation.html",
        "/schreiben.html",
        "/termine.html",
        "/terminwahl.html"
    };

    [Fact]
    public async Task SwSkriptWirdAusgeliefertUndTraegtDieVorgaben()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/sw.js");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var inhalt = await antwort.Content.ReadAsStringAsync();

        Assert.Contains("offline.html", inhalt);
        Assert.Contains("mys-app-", inhalt);
        Assert.DoesNotContain("http://", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("/_content/", inhalt, StringComparison.Ordinal);
        Assert.DoesNotContain("'/api/", inhalt, StringComparison.Ordinal);
        Assert.DoesNotContain("\"/api/", inhalt, StringComparison.Ordinal);

        foreach (var pfad in HtmlSeiten)
        {
            var datei = pfad.TrimStart('/');
            Assert.DoesNotContain("'" + datei + "'", inhalt, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task OfflineSeiteWirdAusgeliefertUndIstNeutral()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/offline.html");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var inhalt = await antwort.Content.ReadAsStringAsync();

        Assert.Contains("Erneut versuchen", inhalt);
        Assert.DoesNotContain("http://", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("bootstrap", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alpine", inhalt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PwaSkriptRegistriertRelativUndNurBeiSicheremUrsprung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/js/pwa.js");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var js = await antwort.Content.ReadAsStringAsync();

        Assert.Contains("serviceWorker.register", js);
        Assert.Contains("'sw.js'", js);
        Assert.DoesNotContain("/_content/", js, StringComparison.Ordinal);
        Assert.Contains("isSecureContext", js);
    }

    [Fact]
    public async Task PwaSkriptTraegtFassungshinweisUndAbschaltHilfe()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var js = await app.Client.GetStringAsync("/js/pwa.js");

        Assert.Contains("waiting", js);
        Assert.Contains("updatefound", js);
        Assert.Contains("Aktualisieren", js);
        Assert.Contains("unregister", js);
        Assert.DoesNotContain("http://", js, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", js, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KeineAnsichtErzwingtNeuladenOderRegistriertSelbst()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in HtmlSeiten)
        {
            var html = await app.Client.GetStringAsync(pfad);
            Assert.DoesNotContain("serviceWorker.register", html, StringComparison.Ordinal);
            Assert.DoesNotContain("skipWaiting", html, StringComparison.Ordinal);
            Assert.DoesNotContain("location.reload", html, StringComparison.Ordinal);
        }

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.DoesNotContain("status >= 500", sw, StringComparison.Ordinal);
        Assert.DoesNotContain("status === 500", sw, StringComparison.Ordinal);
        Assert.DoesNotContain("status > 499", sw, StringComparison.Ordinal);
        Assert.DoesNotContain("status >= 400", sw, StringComparison.Ordinal);
        Assert.Contains("fetch(anfrage).catch", sw);
        Assert.Contains("caches.match('offline.html')", sw);

        var message = sw.IndexOf("addEventListener('message'", StringComparison.Ordinal);
        var skip = sw.IndexOf("skipWaiting()", StringComparison.Ordinal);
        Assert.True(message >= 0, "Kein message-Handler gefunden.");
        Assert.True(skip > message, "skipWaiting() steht nicht im message-Handler.");
    }

    private static string ProjektWurzel()
    {
        var verzeichnis = new DirectoryInfo(AppContext.BaseDirectory);
        while (verzeichnis != null)
        {
            if (File.Exists(Path.Combine(verzeichnis.FullName, "Mys.slnx")))
            {
                return verzeichnis.FullName;
            }
            verzeichnis = verzeichnis.Parent;
        }
        Assert.Fail("Projektwurzel mit Mys.slnx wurde oberhalb von " + AppContext.BaseDirectory + " nicht gefunden.");
        return string.Empty;
    }

    private static string[] PositivlisteAusSw(string sw)
    {
        var start = sw.IndexOf("var POSITIVLISTE = [", StringComparison.Ordinal);
        Assert.True(start >= 0, "POSITIVLISTE in sw.js nicht gefunden.");
        var ende = sw.IndexOf("];", start, StringComparison.Ordinal);
        Assert.True(ende > start, "Ende der POSITIVLISTE in sw.js nicht gefunden.");
        var block = sw.Substring(start, ende - start);
        return Regex.Matches(block, "'([^']+)'").Select(m => m.Groups[1].Value).ToArray();
    }

    [Fact]
    public async Task PositivlisteIstVollstaendig()
    {
        await using var app = new TestAnwendung(ConnectionString());
        var sw = await app.Client.GetStringAsync("/sw.js");
        var liste = PositivlisteAusSw(sw);

        var wwwroot = Path.Combine(ProjektWurzel(), "src", "Mys.Web", "wwwroot");
        Assert.True(Directory.Exists(wwwroot), "Quellordner wwwroot fehlt: " + wwwroot);

        var erwartet = new List<string>();
        var htmlAnsichten = new List<string>();
        foreach (var datei in Directory.EnumerateFiles(wwwroot, "*", SearchOption.AllDirectories))
        {
            var relativ = Path.GetRelativePath(wwwroot, datei).Replace('\\', '/');
            if (relativ == "sw.js")
            {
                continue;
            }
            if (relativ.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
                || relativ.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
                || relativ == "manifest.webmanifest"
                || relativ == "offline.html"
                || relativ.StartsWith("icons/", StringComparison.Ordinal))
            {
                erwartet.Add(relativ);
            }
            else if (relativ.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            {
                htmlAnsichten.Add(relativ);
            }
        }

        var fehlend = erwartet.Where(e => !liste.Contains(e)).OrderBy(e => e).ToArray();
        Assert.True(fehlend.Length == 0, "In sw.js fehlen: " + string.Join(", ", fehlend));

        foreach (var seite in htmlAnsichten)
        {
            // thema.html ist die Seite /thema/<tag> (MYS-13-03, A15), person.html die Seite
            // /person/<konto-kennung> (MYS-13-04, A13) und ort.html der Ortstreffpunkt
            // (MYS-13-04, A14); diese drei stehen bewusst in der Positivliste, alle uebrigen
            // HTML-Ansichten bleiben aussen vor.
            if (seite == "thema.html" || seite == "person.html" || seite == "ort.html"
                || seite == "gruppen.html" || seite == "gruppe.html" || seite == "kontakte.html")
            {
                continue;
            }

            Assert.DoesNotContain(seite, liste);
        }
    }

    [Fact]
    public async Task PositivlisteHatKeineTotenEintraege()
    {
        await using var app = new TestAnwendung(ConnectionString());
        var sw = await app.Client.GetStringAsync("/sw.js");
        var liste = PositivlisteAusSw(sw);

        Assert.NotEmpty(liste);
        Assert.Contains("app.js", liste);
        Assert.Contains("schreiben.js", liste);

        foreach (var eintrag in liste)
        {
            var antwort = await app.Client.GetAsync("/" + eintrag);
            Assert.True(antwort.StatusCode == HttpStatusCode.OK,
                "Eintrag nicht abrufbar: " + eintrag + " → " + (int)antwort.StatusCode);
        }

        var fassung = Regex.Match(sw, @"var\s+FASSUNG\s*=\s*'([^']*)'");
        Assert.True(fassung.Success, "FASSUNG in sw.js nicht gefunden.");
        Assert.False(string.IsNullOrWhiteSpace(fassung.Groups[1].Value), "FASSUNG ist leer.");
        Assert.Matches(@"var\s+CACHE_NAME\s*=\s*SPEICHER_PRAEFIX\s*\+\s*FASSUNG\s*;", sw);
    }
}
