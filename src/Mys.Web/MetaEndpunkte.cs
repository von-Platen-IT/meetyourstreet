using System.Text.Json.Serialization;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record NachbarschaftAntwort(
    [property: JsonPropertyName("radiusM")] int RadiusM);

public sealed record MetaAntwort(
    [property: JsonPropertyName("mys")] bool Mys,
    [property: JsonPropertyName("rwi")] bool Rwi,
    [property: JsonPropertyName("nachbarschaft")] NachbarschaftAntwort Nachbarschaft);

/// <summary>
/// Oeffentlicher Leseweg fuer den Zustand im Kopf (M01; A2/A3; E-MYS-54;
/// docs/01-mys-schnittstelle.md § 2). Kein Sitzungszwang, kein SignalR, keine Zaehlungen.
/// </summary>
public static class MetaEndpunkte
{
    public const string Basis = "/api/mys/v1";

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                // Antworten duerfen nicht zwischengespeichert werden (README § 3.9).
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });

        gruppe.MapGet("/meta", MetaAsync);
    }

    private static async Task<IResult> MetaAsync(
        HttpContext http,
        MysDb db,
        IRwiErreichbarkeit rwi,
        NachbarschaftsradiusEinstellung nachbarschaft)
    {
        return await FuehreAus(http, async () =>
        {
            try
            {
                await using var connection = db.Oeffne();
                await connection.ExecuteScalarAsync<int>("SELECT 1");
            }
            catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                return ProblemHelfer.Fehler(
                    http, 503, "dienst_nicht_verfuegbar", "Dienst nicht verfuegbar",
                    "Die eigene Datenbank ist nicht erreichbar.");
            }

            var rwiErreichbar = await rwi.IstErreichbarAsync(http.RequestAborted);
            return Results.Json(
                new MetaAntwort(true, rwiErreichbar, new NachbarschaftAntwort(nachbarschaft.RadiusM)),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> FuehreAus(HttpContext http, Func<Task<IResult>> aktion)
    {
        try
        {
            return await aktion();
        }
        catch (ArgumentException ex)
        {
            return ProblemHelfer.Fehler(http, 400, "eingabe", "Ungueltige Eingabe", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return ProblemHelfer.Fehler(http, 400, "vorgang_nicht_moeglich", "Vorgang nicht moeglich", ex.Message);
        }
    }
}
