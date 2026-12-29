using Microsoft.AspNetCore.Http;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Einheitliche Fehlerantworten als Problem Details (docs/01-mys-schnittstelle.md § 1).
/// Die type-Kennung ist domainunabhaengig (urn), keine feste Betreiber-Domain.
/// </summary>
internal static class ProblemHelfer
{
    public static IResult Fehler(HttpContext http, int status, string code, string titel, string detail)
    {
        http.Items["mys.fehler_code"] = code;
        return Results.Problem(
            statusCode: status,
            title: titel,
            detail: detail,
            type: $"urn:mys:problem:{code}",
            instance: http.Request.Path);
    }
}
