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

public class KontoVoreinstellungenOberflaecheTests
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

    private static string Abschnitt(string html)
    {
        var start = html.IndexOf("Meine Voreinstellungen", StringComparison.Ordinal);
        Assert.True(start >= 0, "Abschnitt „Meine Voreinstellungen“ fehlt.");
        var ende = html.IndexOf("Erscheinungsbild", start, StringComparison.Ordinal);
        Assert.True(ende > start, "Abschnitt „Erscheinungsbild“ fehlt nach den Voreinstellungen.");
        return html.Substring(start, ende - start);
    }

    [Fact]
    public async Task KontoSeiteZeigtVoreinstellungenMitAllenOptionen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/konto.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var html = await seite.Content.ReadAsStringAsync();

        Assert.Contains("Meine Voreinstellungen", html);
        Assert.Contains("voreinstellung-art", html);
        Assert.Contains("zeitVon", html);
        Assert.Contains("zeitBis", html);
        Assert.Contains("value=\"heimatort\"", html);
        Assert.Contains("value=\"nachbarschaft\"", html);

        foreach (var art in new[]
                 {
                     "nicht_bestimmt", "Nachricht", "Frage", "Gesuch", "Biete",
                     "Verschenke", "Termin", "Warnung", "Verloren/Gefunden"
                 })
        {
            Assert.Contains($"value=\"{art}\"", html);
        }
    }

    [Fact]
    public async Task KontoSkriptSprichtVoreinstellungenMitGetUndPatchAn()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/konto.js");

        var treffer = Regex.Matches(skript, Regex.Escape("'/konto/voreinstellungen'"));
        Assert.True(treffer.Count >= 2, "GET und PATCH auf /konto/voreinstellungen erwartet.");
        Assert.Contains("method: 'PATCH'", skript);
        Assert.Contains("voreinstellungenLaden()", skript);
        Assert.Contains("voreinstellungenSpeichern()", skript);
    }

    [Fact]
    public async Task ServiceWorkerTraegtFassungV18()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/sw.js");

        Assert.Contains("var FASSUNG = 'v20';", skript);
    }

    [Fact]
    public async Task VoreinstellungsAbschnittHatKeineAbsoluteAdresseUndKeineKontoKennung()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/konto.html");
        var abschnitt = Abschnitt(html);

        Assert.DoesNotContain("http", abschnitt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("konto_id", abschnitt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("kontoId", abschnitt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VoreinstellungsAbschnittNutztKeineAltenWoerter()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/konto.html");
        var abschnitt = Abschnitt(html);

        Assert.DoesNotContain("Aushang", abschnitt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Pinnwand", abschnitt, StringComparison.OrdinalIgnoreCase);
    }
}
