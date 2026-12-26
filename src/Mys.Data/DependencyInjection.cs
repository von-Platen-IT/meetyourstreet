using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddMysData(this IServiceCollection services, IConfiguration configuration)
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        var connectionString = configuration.GetConnectionString("Mys")
            ?? throw new InvalidOperationException("ConnectionStrings:Mys fehlt.");
        services.AddSingleton(new MysDb(connectionString));
        services.AddSingleton<OrtRepository>();
        services.AddSingleton<KontoRepository>();
        services.AddSingleton<SitzungRepository>();
        services.AddSingleton<BestaetigungRepository>();
        services.AddSingleton<RolleRepository>();
        services.AddSingleton<KontoExternRepository>();
        return services;
    }
}
