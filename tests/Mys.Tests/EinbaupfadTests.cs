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

public class EinbaupfadTests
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

        public TestAnwendung(string connectionString, string? pfadbasis = null)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                if (pfadbasis is not null)
                {
                    builder.UseSetting("MeetYourStreet:Pfadbasis", pfadbasis);
                }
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

    [Fact]
    public async Task UnterpfadLiefertOberflaecheUndApi()
    {
        await using var app = new TestAnwendung(ConnectionString(), "/verein/mys");

        var index = await app.Client.GetAsync("/verein/mys/index.html");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        var html = await index.Content.ReadAsStringAsync();
        Assert.DoesNotContain("href=\"/", html, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"/", html, StringComparison.Ordinal);

        var appJs = await app.Client.GetAsync("/verein/mys/app.js");
        Assert.Equal(HttpStatusCode.OK, appJs.StatusCode);
        var js = await appJs.Content.ReadAsStringAsync();
        Assert.DoesNotContain("'/api/mys/v1'", js, StringComparison.Ordinal);
        Assert.Contains("api/mys/v1", js, StringComparison.Ordinal);

        var meta = await app.Client.GetAsync("/verein/mys/api/mys/v1/meta");
        Assert.Equal(HttpStatusCode.OK, meta.StatusCode);

        var negotiate = await app.Client.PostAsync("/verein/mys/api/mys/v1/realtime/negotiate", null);
        Assert.NotEqual(HttpStatusCode.NotFound, negotiate.StatusCode);
    }

    [Fact]
    public async Task OhnePfadbasisBleibtAllesAnDerWurzel()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var wurzel = await app.Client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, wurzel.StatusCode);

        var meta = await app.Client.GetAsync("/api/mys/v1/meta");
        Assert.Equal(HttpStatusCode.OK, meta.StatusCode);
    }
}
