using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// HTTP-Endpunkte der Hinweiszeile „Neu seit deinem letzten Besuch" (E-MYS-160, WP-12-16).
/// Basis /api/mys/v1. Sitzung ist Pflicht (V4); der Ort kommt aus dem Konto, kein Parameter.
/// Keine Gastvariante, kein SignalR, kein RWI-Aufruf.
/// </summary>
public static class BenachrichtigungEndpunkte
{
    public const string Basis = "/api/mys/v1";

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                // Private Antworten duerfen nicht zwischengespeichert werden (README § 3.9).
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });

        gruppe.MapGet("/benachrichtigungen", LesenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/benachrichtigungen/gesehen", GesehenMarkierenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static SitzungKontext KontextAus(HttpContext http)
    {
        return (SitzungKontext)http.Items[SitzungFilter.ItemSchluessel]!;
    }

    private static async Task<IResult> LesenAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        var kontext = KontextAus(http);
        var ablauf = new BenachrichtigungAblaeufe(
            db,
            new GespraechRepository(db),
            new PinnwandAblaeufe(new BeitragRepository(db), new KontoRepository(db)));
        var liste = await ablauf.BenachrichtigungenLesenAsync(
            kontext.Konto.KontoId, DateTimeOffset.UtcNow, cancellationToken);
        return Results.Ok(liste);
    }

    private static async Task<IResult> GesehenMarkierenAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        var kontext = KontextAus(http);
        var ablauf = new BenachrichtigungAblaeufe(
            db,
            new GespraechRepository(db),
            new PinnwandAblaeufe(new BeitragRepository(db), new KontoRepository(db)));
        await ablauf.GesehenMarkierenAsync(
            kontext.Konto.KontoId, DateTimeOffset.UtcNow, cancellationToken);
        return Results.NoContent();
    }
}
