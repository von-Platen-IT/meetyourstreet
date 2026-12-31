using System.Net;
using System.Net.Http.Json;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class WortwahlTests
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

    [Fact]
    public async Task KeinStufe1WortInDenSeiten()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in new[]
                 {
                     "/", "/schreiben.html", "/beitrag.html",
                     "/initiative.html", "/termine.html", "/gespraeche.html"
                 })
        {
            var antwort = await app.Client.GetAsync(pfad);
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
            var html = await antwort.Content.ReadAsStringAsync();

            Assert.DoesNotContain("Aushang", html);
            Assert.DoesNotContain("Pinnwand", html);
        }
    }

    [Fact]
    public async Task KeinStufe1WortInDenSkripten()
    {
        await using var app = new TestAnwendung(ConnectionString());

        foreach (var pfad in new[]
                 {
                     "/app.js", "/schreiben.js", "/beitrag.js",
                     "/initiative.js", "/termine.js", "/gespraeche.js"
                 })
        {
            var antwort = await app.Client.GetAsync(pfad);
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
            var skript = await antwort.Content.ReadAsStringAsync();

            Assert.DoesNotContain("Aushang", skript);
            Assert.DoesNotContain("Pinnwand", skript);
        }
    }

    [Fact]
    public async Task GegenprobeNeuesWortIstDa()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var schreiben = await app.Client.GetStringAsync("/schreiben.html");
        Assert.Contains("Beitrag schreiben", schreiben);
        Assert.Contains("Neuer Beitrag", schreiben);
        Assert.Contains("aria-label=\"Dein Beitrag\"", schreiben);

        var initiative = await app.Client.GetStringAsync("/initiative.html");
        Assert.Contains("Zum Beitrag", initiative);

        var start = await app.Client.GetStringAsync("/");
        Assert.Contains("Schreib den ersten Beitrag.", start);
    }
}
