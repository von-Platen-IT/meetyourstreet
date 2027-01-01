using System.IO.Compression;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Web.Realtime;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddMysWeb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<SitzungFilter>();
        services.AddRateLimiter(options => Drosselung.Konfiguriere(options, configuration));
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
            {
                "application/manifest+json",
                "image/svg+xml"
            });
        });
        services.AddSignalR();
        services.AddSingleton<EchtzeitVerbindungen>();
        services.AddSingleton<EchtzeitHinweise>();

        // Die Naht wird nur verdrahtet, wenn eine taugliche RWI-Adresse gesetzt ist (E-MYS-09).
        // Fehlt sie, startet mys trotzdem; erst WP-05 braucht die Naht.
        var rwiAdresse = configuration["MeetYourStreet:RwiAdresse"];
        var rwiDienstschluessel = configuration["MeetYourStreet:RwiDienstschluessel"];
        if (Uri.TryCreate(rwiAdresse, UriKind.Absolute, out var basis)
            && (basis.Scheme == Uri.UriSchemeHttp || basis.Scheme == Uri.UriSchemeHttps))
        {
            services.AddSingleton<IRwiZugriff>(_ => new HttpRwiZugriff(
                new HttpClient { BaseAddress = basis }, rwiDienstschluessel));
            services.AddSingleton<IRwiVerhaeltnisse>(_ => new HttpRwiVerhaeltnisse(
                new HttpClient { BaseAddress = basis }, rwiDienstschluessel));
            services.AddSingleton<IRwiErreichbarkeit>(_ => new HttpRwiErreichbarkeit(
                new HttpClient { BaseAddress = basis, Timeout = TimeSpan.FromSeconds(2) }));
        }
        else
        {
            services.AddSingleton<IRwiErreichbarkeit, NichtErreichbareRwiErreichbarkeit>();
        }

        return services;
    }

    public static IEndpointRouteBuilder MapMysApi(this IEndpointRouteBuilder endpoints)
    {
        KontoEndpunkte.Map(endpoints);
        VoreinstellungEndpunkte.Map(endpoints);
        BenachrichtigungEndpunkte.Map(endpoints);
        MeldeEndpunkte.Map(endpoints);
        KontaktEndpunkte.Map(endpoints);
        HilfeEndpunkte.Map(endpoints);
        LeihangeboteEndpunkte.Map(endpoints);
        InitiativeEndpunkte.Map(endpoints);
        GruppenEndpunkte.Map(endpoints);
        BeitragEndpunkte.Map(endpoints);
        TerminEndpunkte.Map(endpoints);
        TerminwahlEndpunkte.Map(endpoints);
        OrteEndpunkte.Map(endpoints);
        MetaEndpunkte.Map(endpoints);
        endpoints.MapHub<EchtzeitHub>("/api/mys/v1/realtime");
        return endpoints;
    }
}
