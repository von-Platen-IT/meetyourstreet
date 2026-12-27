using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Reiner Leseweg der Themenseite A7 (M14; E-MYS-74): GET /api/mys/v1/themen/{thema_id}
/// liefert { thema_id, name, anzahl, beitraege }. Nur veroeffentlichte Beitraege, ueber alle
/// Orte, neueste zuerst, keine Konto-Kennung, kein Sitzungsfilter (auch ein Gast liest).
/// Kein Schreibweg, kein RWI-Aufruf, kein SignalR.
/// </summary>
public static class ThemaEndpunkte
{
    public const string Basis = "/api/mys/v1";

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });

        gruppe.MapGet("/themen/{themaId:guid}", ThemenseiteAsync);
    }

    private static async Task<IResult> ThemenseiteAsync(
        Guid themaId,
        HttpContext http,
        ThemaAblaeufe themen,
        CancellationToken cancellationToken)
    {
        try
        {
            var seite = await themen.ThemenseiteAsync(themaId);
            if (seite is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Dieses Thema gibt es nicht oder es hat keine Beitraege mehr.");
            }

            return Results.Json(seite, statusCode: StatusCodes.Status200OK);
        }
        catch (ArgumentException ex)
        {
            return ProblemHelfer.Fehler(http, 400, "eingabe", "Ungueltige Eingabe", ex.Message);
        }
    }
}
