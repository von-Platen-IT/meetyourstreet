using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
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
        services.AddSingleton<VoreinstellungRepository>();
        services.AddSingleton<SitzungRepository>();
        services.AddSingleton<BestaetigungRepository>();
        services.AddSingleton<RolleRepository>();
        services.AddSingleton<KontoExternRepository>();
        services.AddSingleton<BeitragRepository>();
        services.AddSingleton<GruppeRepository>();
        services.AddSingleton(sp => new GruppeAblaeufe(
            sp.GetRequiredService<GruppeRepository>(),
            sp.GetService<RwiVerhaeltnisAblaeufe>()));
        services.AddSingleton<GespraechRepository>();
        services.AddSingleton<InitiativeRepository>();
        services.AddSingleton<TerminRepository>();
        services.AddSingleton<LeihangebotRepository>();
        services.AddSingleton<KontoVerbundenheitRepository>();
        services.AddSingleton<PinnwandAblaeufe>();
        services.AddSingleton<BeitragVerlaufAblaeufe>();
        services.AddSingleton<IVersandNaht, KeinVersandNaht>();
        services.AddSingleton<IKontoAblaeufe, KontoAblaeufe>();
        services.AddSingleton<RwiNachholRepository>();
        services.AddSingleton<RwiKnotenNachholRepository>();
        services.AddSingleton(sp => new RwiVerhaeltnisAblaeufe(
            sp.GetRequiredService<RwiNachholRepository>(),
            sp.GetService<IRwiVerhaeltnisse>(),
            sp.GetRequiredService<RwiKnotenNachholRepository>()));
        services.AddSingleton(sp => new BeitragAblaeufe(
            sp.GetRequiredService<BeitragRepository>(),
            sp.GetRequiredService<OrtRepository>(),
            sp.GetService<IRwiZugriff>(),
            configuration["MeetYourStreet:Heimatadresse"],
            sp.GetService<RwiVerhaeltnisAblaeufe>()));
        return services;
    }
}
