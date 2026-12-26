using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Web;

public static class DependencyInjection
{
    public static IServiceCollection AddMysWeb(this IServiceCollection services, IConfiguration configuration)
    {
        return services;
    }

    public static IEndpointRouteBuilder MapMysApi(this IEndpointRouteBuilder endpoints)
    {
        return endpoints;
    }
}
