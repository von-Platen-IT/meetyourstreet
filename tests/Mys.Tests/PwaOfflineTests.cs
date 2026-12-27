using System.Net;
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
        "/terminwahl.html",
        "/thema.html"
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
}
