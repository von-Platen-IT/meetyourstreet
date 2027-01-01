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

public class VerlaufOberflaecheTests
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

    [Fact]
    public async Task BeitragsseiteZeigtEingabezeileUndKeinenAntwortSendenKnopf()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync("/beitrag.html");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var html = await seite.Content.ReadAsStringAsync();

        Assert.Contains("<textarea rows=\"1\"", html);
        Assert.Contains("aria-label=\"Antwort senden\"", html);
        Assert.DoesNotContain(">Antwort senden<", html);
        Assert.Contains("Reichweite:", html);
        Assert.Contains("Mit der Adresse auch außerhalb lesbar.", html);
    }

    [Fact]
    public async Task BeitragsSkriptRechnetTagestrennerUndRuecktAntwortenEin()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");

        Assert.Contains("Heute", skript);
        Assert.Contains("Gestern", skript);
        Assert.Contains("elternbeitrag_id", skript);
        Assert.Contains("verlaufMitTrennern", skript);
        Assert.Contains("eingerueckt", skript);
    }

    [Fact]
    public async Task BeitragsSkriptBehandeltEnterUndUmschaltEnter()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        var html = await app.Client.GetStringAsync("/beitrag.html");

        Assert.Contains("@keydown", html);
        Assert.Contains("eingabeTaste", skript);
        Assert.Contains("shiftKey", skript);
        Assert.Contains("preventDefault", skript);
    }

    [Fact]
    public async Task VorlaeufigeBlaseWirdVorDemSendenGesetztUndNachErfolgVerworfen()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");

        var start = skript.IndexOf("async antwortSenden()", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var vorlaeufig = skript.IndexOf("this.vorlaeufig = {", start, StringComparison.Ordinal);
        var fetch = skript.IndexOf("await fetch(", start, StringComparison.Ordinal);
        Assert.True(vorlaeufig >= 0);
        Assert.True(fetch >= 0);
        Assert.True(vorlaeufig < fetch);
        Assert.Contains("this.vorlaeufig = null", skript);
    }

    [Fact]
    public async Task ServiceWorkerTraegtFassungV18()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var sw = await app.Client.GetStringAsync("/sw.js");
        Assert.Contains("'v28'", sw);
    }

    [Fact]
    public async Task BestehendeAntwortPfadeUndSchluesselBleibenImSkript()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var skript = await app.Client.GetStringAsync("/beitrag.js");
        Assert.Contains("/antworten", skript);
        Assert.Contains("crypto.randomUUID", skript);
    }
}
