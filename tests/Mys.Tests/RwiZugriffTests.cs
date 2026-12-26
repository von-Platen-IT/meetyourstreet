using System.Net;
using System.Text;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Web;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using ItKuemmerer.Rwi.Core.Ableitung;
using ItKuemmerer.Rwi.Core.Url;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class RwiZugriffTests
{
    private const string BeispielUrl = "https://example.org/kirmes/";

    private sealed class PruefDoppel : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _antwort;

        public PruefDoppel(Func<HttpRequestMessage, HttpResponseMessage> antwort)
        {
            _antwort = antwort;
        }

        public Uri? LetzteAnfrage { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LetzteAnfrage = request.RequestUri;
            return Task.FromResult(_antwort(request));
        }
    }

    private static HttpRwiZugriff Klient(PruefDoppel doppel)
    {
        var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
        return new HttpRwiZugriff(client);
    }

    private static HttpResponseMessage Antwort(HttpStatusCode status, string? json = null)
    {
        var antwort = new HttpResponseMessage(status);
        if (json is not null)
        {
            antwort.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return antwort;
    }

    [Fact]
    public void Kennungsrechner_liefert_dieselbe_Kennung_wie_das_Rwi_Paket()
    {
        var erwartet = Kennung.Aus(Kanonisierer.Kanonisieren(BeispielUrl));

        var erfolgreich = Kennungsrechner.Versuche(BeispielUrl, out var kennung);

        Assert.True(erfolgreich);
        Assert.Equal(erwartet, kennung);
    }

    [Fact]
    public void Kennungsrechner_weist_unbrauchbare_Url_ab()
    {
        var erfolgreich = Kennungsrechner.Versuche("keine-url", out var kennung);

        Assert.False(erfolgreich);
        Assert.Equal(Guid.Empty, kennung);
    }

    [Fact]
    public async Task ByUrl_200_liefert_Gefunden_mit_der_gelieferten_Kennung()
    {
        Assert.True(Kennungsrechner.Versuche(BeispielUrl, out var erwartet));
        var json = $$"""{"guid":"{{erwartet}}","url":"{{BeispielUrl}}"}""";
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.OK, json));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.Gefunden, ergebnis.Ergebnis);
        Assert.Equal(erwartet, ergebnis.Kennung);
        Assert.Equal("/api/v1/rwi/by-url", doppel.LetzteAnfrage!.AbsolutePath);
        Assert.Contains("url=" + Uri.EscapeDataString(BeispielUrl), doppel.LetzteAnfrage.Query);
    }

    [Fact]
    public async Task ByUrl_404_liefert_NichtGefunden()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.NotFound));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.NichtGefunden, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task ByUrl_400_liefert_UnbrauchbareUrl()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.BadRequest));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.UnbrauchbareUrl, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task ByUrl_500_liefert_Ausfall()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.InternalServerError));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.Ausfall, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task ByUrl_Wurf_im_Handler_liefert_Ausfall()
    {
        var doppel = new PruefDoppel(_ => throw new HttpRequestException("kein Netz"));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.Ausfall, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task ByUrl_unlesbare_Antwort_liefert_Ausfall()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.OK, "kein json"));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.AufloesenAsync(BeispielUrl);

        Assert.Equal(RwiErgebnis.Ausfall, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public void Registrierung_mit_gueltiger_RwiAdresse_verdrahtet_die_Naht()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MeetYourStreet:RwiAdresse"] = "http://rwi.test"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddMysWeb(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<IRwiZugriff>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("keine-adresse")]
    [InlineData("ftp://rwi.test")]
    public void Registrierung_ohne_taugliche_RwiAdresse_bleibt_leer(string? adresse)
    {
        var werte = new Dictionary<string, string?>();
        if (adresse is not null)
        {
            werte["MeetYourStreet:RwiAdresse"] = adresse;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(werte).Build();
        var services = new ServiceCollection();

        services.AddMysWeb(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Null(provider.GetService<IRwiZugriff>());
    }
}
