using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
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
        return services;
    }

    public static IEndpointRouteBuilder MapMysApi(this IEndpointRouteBuilder endpoints)
    {
        KontoEndpunkte.Map(endpoints);
        return endpoints;
    }
}
