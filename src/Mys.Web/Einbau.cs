using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Fassade fuer den Einbau in einen fremden Wirt (M21, M28, M48, V2).
/// Der Wirt ruft <see cref="AddMeetYourStreet"/> bei den Diensten,
/// <see cref="UseMeetYourStreet"/> frueh in der Pipeline und
/// <see cref="MapMeetYourStreet"/> bei den Endpunkten auf.
/// </summary>
public static class Einbau
{
    /// <summary>
    /// Prueft die Heimatadresse (A5) und verdrahtet Datenhaltung und Web-Bausteine.
    /// </summary>
    public static IServiceCollection AddMeetYourStreet(this IServiceCollection services, IConfiguration configuration)
    {
        Heimatadresse.Pruefe(configuration["MeetYourStreet:Heimatadresse"]);
        var radiusM = Nachbarschaftsradius.Pruefe(configuration["MeetYourStreet:Nachbarschaft:RadiusM"]);
        services.AddSingleton(new NachbarschaftsradiusEinstellung(radiusM));
        services.AddMysData(configuration);
        if (configuration.GetValue<bool>("MeetYourStreet:Testbetrieb"))
        {
            services.RemoveAll<IVersandNaht>();
            services.AddSingleton<IVersandNaht, TestbetriebVersandNaht>();
        }
        services.AddMysWeb(configuration);
        return services;
    }

    /// <summary>
    /// Haengt Pfadbasis und statische Oberflaeche ein. Muss vor dem Routing und vor
    /// den statischen Inhalten des Wirts aufgerufen werden. Ohne gueltige Pfadbasis
    /// bleibt mys an der Wurzel (eigenstaendiger Betrieb).
    /// </summary>
    public static WebApplication UseMeetYourStreet(this WebApplication app)
    {
        var pfadbasis = app.Configuration["MeetYourStreet:Pfadbasis"];
        if (IstGueltigePfadbasis(pfadbasis))
        {
            app.UsePathBase(pfadbasis);

            // mys belegt nur den freigegebenen Unterpfad, nie die Wurzel (README § 3.9).
            // Ohne Pfadbasis im Aufruf bleibt die mys-API unerreichbar.
            app.Use(async (context, next) =>
            {
                if (!context.Request.PathBase.HasValue
                    && context.Request.Path.StartsWithSegments("/api/mys"))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                await next();
            });
        }

        if (app.Configuration.GetValue<bool>("MeetYourStreet:Testprotokoll"))
        {
            app.UseMysTestprotokoll(app.Configuration);
        }

        WeiterleitungAuslieferung.Einhaengen(app, pfadbasis);
        MysOberflaeche.Verdrahte(app, pfadbasis);
        return app;
    }

    /// <summary>
    /// Meldet die mys-Endpunkte und den Echtzeit-Hub an.
    /// </summary>
    public static WebApplication MapMeetYourStreet(this WebApplication app)
    {
        app.MapMysApi();
        return app;
    }

    private static bool IstGueltigePfadbasis(string? pfad)
    {
        if (string.IsNullOrWhiteSpace(pfad))
        {
            return false;
        }
        if (!pfad.StartsWith('/'))
        {
            return false;
        }
        if (pfad == "/")
        {
            return false;
        }
        if (pfad.Contains("//"))
        {
            return false;
        }
        if (pfad.Contains("://"))
        {
            return false;
        }
        return true;
    }
}
