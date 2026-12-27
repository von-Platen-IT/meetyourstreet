using System.Net;
using System.Linq;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class PwaTests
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

    [Fact]
    public async Task ManifestWirdAusgeliefertUndTraegtDieVorgaben()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/manifest.webmanifest");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var inhalt = await antwort.Content.ReadAsStringAsync();

        Assert.Contains("\"start_url\"", inhalt);
        Assert.Contains("\"scope\"", inhalt);
        Assert.Contains("\"display\": \"standalone\"", inhalt);
        Assert.Contains("\"lang\": \"de\"", inhalt);
        Assert.Contains("\"name\": \"MeetYourStreet\"", inhalt);
        Assert.Contains("\"short_name\": \"Nachbarschaft\"", inhalt);
        Assert.Contains("192x192", inhalt);
        Assert.Contains("512x512", inhalt);
        Assert.Contains("maskable", inhalt);
        Assert.DoesNotContain("konto", inhalt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("?", inhalt);
    }

    [Fact]
    public async Task JedeSeiteLaedtManifestSymboleThemeColorUndPwaSkript()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in HtmlSeiten)
        {
            var antwort = await app.Client.GetAsync(pfad);
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
            var html = await antwort.Content.ReadAsStringAsync();

            Assert.Contains("rel=\"manifest\"", html);
            Assert.Contains("rel=\"apple-touch-icon\"", html);
            Assert.Contains("name=\"theme-color\"", html);
            Assert.Contains("js/pwa.js", html);
            Assert.Contains("manifest.webmanifest", html);
            Assert.Contains("icons/icon-192.png", html);
            Assert.Contains("icons/apple-touch-icon.png", html);
            Assert.Contains("apple-mobile-web-app-capable", html);
            Assert.Contains("apple-mobile-web-app-title", html);
            Assert.Equal(1, Zaehle(html, "rel=\"manifest\""));
            Assert.DoesNotContain("http://", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", html, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("/icons/icon-192.png", 192)]
    [InlineData("/icons/icon-512.png", 512)]
    [InlineData("/icons/maskable-192.png", 192)]
    [InlineData("/icons/maskable-512.png", 512)]
    [InlineData("/icons/apple-touch-icon.png", 180)]
    public async Task SymboleSindAbrufbarUndTragenDieMasse(string pfad, int erwartet)
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync(pfad);
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var bytes = await antwort.Content.ReadAsByteArrayAsync();

        Assert.True(bytes.Length >= 24, $"{pfad} ist zu kurz.");
        byte[] signatur = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        Assert.Equal(signatur, bytes.Take(8).ToArray());

        var breite = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        var hoehe = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        Assert.Equal(erwartet, breite);
        Assert.Equal(erwartet, hoehe);
    }

    [Fact]
    public async Task PwaSkriptIstFreiwilligUndOhneFremdeAdressen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await app.Client.GetAsync("/js/pwa.js");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var js = await antwort.Content.ReadAsStringAsync();

        Assert.Contains("beforeinstallprompt", js);
        Assert.Contains("Zum Home-Bildschirm", js);
        Assert.DoesNotContain("http://", js, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", js, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"/", js);
        Assert.DoesNotContain("href=\"/", js);
    }

    [Fact]
    public async Task KeineAnsichtLoestDenInstallationshinweisSelbsttaetigAus()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var js = await app.Client.GetStringAsync("/js/pwa.js");
        var klick = js.IndexOf("addEventListener('click'", StringComparison.Ordinal);
        var prompt = js.IndexOf("prompt()", StringComparison.Ordinal);
        Assert.True(klick >= 0, "Kein Klick-Handler gefunden.");
        Assert.True(prompt > klick, "prompt() wird nicht erst im Klick-Handler aufgerufen.");

        foreach (var pfad in HtmlSeiten)
        {
            var html = await app.Client.GetStringAsync(pfad);
            Assert.DoesNotContain("beforeinstallprompt", html);
            Assert.DoesNotContain("prompt(", html);
        }
    }
}
