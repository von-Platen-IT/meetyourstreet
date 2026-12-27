using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Data.Umzug;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Liefert die Weiterleitungstabelle aus (README § 5.6, E-MYS-115): trifft eine Anfrage mit
/// ihrer vollstaendigen Adresse (Schema + Host + Pfadbasis + Pfad) eine Zeile in
/// <c>weiterleitung.alte_adresse</c>, antwortet mys mit 301 und <c>Location: neue_adresse</c>.
/// Oeffentlich, ohne Sitzungszwang, nur GET und HEAD; eine Abfrage wird nicht uebernommen.
/// </summary>
public static class WeiterleitungAuslieferung
{
    public static void Einhaengen(WebApplication app, string? pfadbasis = null)
    {
        app.Use(async (context, next) =>
        {
            if (!HttpMethods.IsGet(context.Request.Method)
                && !HttpMethods.IsHead(context.Request.Method))
            {
                await next();
                return;
            }

            // Mit Pfadbasis wirkt die Umleitung nur innerhalb der mys-Pfadbasis;
            // fremde Wirtspfade bleiben unberuehrt (README § 3.9).
            if (!string.IsNullOrWhiteSpace(pfadbasis)
                && !string.Equals(context.Request.PathBase.Value, pfadbasis, StringComparison.OrdinalIgnoreCase))
            {
                await next();
                return;
            }

            var adresse = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}{context.Request.Path}";
            WeiterleitungEintrag? eintrag;
            try
            {
                var repository = new WeiterleitungRepository(
                    context.RequestServices.GetRequiredService<MysDb>());
                eintrag = await repository.FindeNachAlterAdresseAsync(adresse);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // Die Weiterleitung ist eine Zusatzfunktion: fehlt die Tabelle oder ist die
                // eigene Ablage nicht erreichbar, bleibt die normale Auslieferung unberuehrt.
                await next();
                return;
            }

            if (eintrag is null)
            {
                await next();
                return;
            }

            context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
            context.Response.Headers.Location = eintrag.NeueAdresse;
        });
    }
}
