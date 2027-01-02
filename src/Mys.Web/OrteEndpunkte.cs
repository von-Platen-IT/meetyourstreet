using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record OrtZeile(
    [property: JsonPropertyName("ort_id")] Guid OrtId,
    [property: JsonPropertyName("land")] string Land,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("plz")] IReadOnlyList<string> Plz,
    [property: JsonPropertyName("landkreis")] string? Landkreis,
    [property: JsonPropertyName("region")] string? Region);

public sealed record OrteAntwort(
    [property: JsonPropertyName("orte")] IReadOnlyList<OrtZeile> Orte);

public sealed record NachbarZeile(
    [property: JsonPropertyName("ort_id")] Guid OrtId,
    [property: JsonPropertyName("land")] string Land,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("entfernung_m")] int EntfernungM,
    [property: JsonPropertyName("rang")] int Rang,
    [property: JsonPropertyName("plz")] IReadOnlyList<string> Plz,
    [property: JsonPropertyName("landkreis")] string? Landkreis,
    [property: JsonPropertyName("region")] string? Region);

public sealed record NachbarnAntwort(
    [property: JsonPropertyName("nachbarn")] IReadOnlyList<NachbarZeile> Nachbarn);

public sealed record UngelesenAntwort(
    [property: JsonPropertyName("anzahl")] int Anzahl,
    [property: JsonPropertyName("seit")] DateTimeOffset? Seit);

/// <summary>
/// Oeffentliche Leseendpunkte des Ortskatalogs (M10, M11; A2/A5; E-MYS-53;
/// docs/01-mys-schnittstelle.md § 2). Gelesen wird nur der eigene Ortskatalog; keine
/// Umkreissuche zur Laufzeit, kein RWI-Aufruf, kein SignalR, keine Sitzungspflicht.
/// </summary>
public static class OrteEndpunkte
{
    public const string Basis = "/api/mys/v1";
    private const int MaxTreffer = 20;
    private const int MaxNachbarn = 20;

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                // Antworten duerfen nicht zwischengespeichert werden (README § 3.9).
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });

        gruppe.MapGet("/orte", SuchenAsync);
        gruppe.MapGet("/orte/{ortId}/nachbarn", NachbarnAsync);
        gruppe.MapGet("/orte/{ortId:guid}/ungelesen", UngelesenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/orte/{ortId:guid}/gelesen", GelesenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> SuchenAsync(
        string? land,
        string? plz,
        string? name,
        HttpContext http,
        MysDb db)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrEmpty(land))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "land ist Pflicht und muss aus genau zwei Buchstaben A-Z bestehen.");
            }

            var landNorm = land.ToUpperInvariant();
            if (landNorm.Length != 2 || !landNorm.All(c => c >= 'A' && c <= 'Z'))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "land muss aus genau zwei Buchstaben A-Z bestehen.");
            }

            var plzAngegeben = !string.IsNullOrWhiteSpace(plz);
            if (plzAngegeben && plz!.Length > 16)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "plz darf hoechstens 16 Zeichen lang sein.");
            }

            var nameAngegeben = !string.IsNullOrWhiteSpace(name);
            string? nameNormalisiert = null;
            if (nameAngegeben)
            {
                if (name!.Length > 100)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "name darf hoechstens 100 Zeichen lang sein.");
                }

                nameNormalisiert = OrtsnameNormalisierer.Normalisiere(name);
                if (nameNormalisiert.Length == 0)
                {
                    nameAngegeben = false;
                }
            }

            if (plzAngegeben == nameAngegeben)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Genau einer der Parameter plz oder name ist anzugeben.");
            }

            var repository = new OrtRepository(db);
            IReadOnlyList<OrtSuchEintrag> treffer = plzAngegeben
                ? await repository.SucheNachLandUndPlzAsync(landNorm, plz!)
                : await repository.SucheNachLandUndNameAsync(landNorm, nameNormalisiert!);

            var orte = treffer
                .Take(MaxTreffer)
                .Select(o => new OrtZeile(o.OrtId, o.Land, o.Name, o.Plz, o.Landkreis, o.Region))
                .ToList();

            return Results.Json(new OrteAntwort(orte), statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> NachbarnAsync(
        string ortId,
        HttpContext http,
        MysDb db,
        NachbarschaftsradiusEinstellung nachbarschaft)
    {
        return await FuehreAus(http, async () =>
        {
            if (!Guid.TryParse(ortId, out var id) || id == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ort_id muss eine gueltige UUID sein.");
            }

            var repository = new OrtRepository(db);
            var ort = await repository.LesenAsync(id);
            if (ort is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Der Ort ist unbekannt.");
            }

            var nachbarn = await repository.NachbarnAsync(id, MaxNachbarn, nachbarschaft.RadiusM);
            var zeilen = nachbarn
                .Select(n => new NachbarZeile(n.OrtId, n.Land, n.Name, n.EntfernungM, n.Rang, n.Plz, n.Landkreis, n.Region))
                .ToList();

            return Results.Json(new NachbarnAntwort(zeilen), statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> UngelesenAsync(
        Guid ortId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ort = await new OrtRepository(db).LesenAsync(ortId);
            if (ort is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Der Ort ist unbekannt.");
            }

            var (anzahl, seit) = await new OrtLesestandRepository(db)
                .UngelesenAsync(kontext.Konto.KontoId, ortId, cancellationToken);
            return Results.Json(new UngelesenAntwort(anzahl, seit), statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> GelesenAsync(
        Guid ortId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var gesetzt = await new OrtLesestandRepository(db)
                .AlsGelesenAsync(kontext.Konto.KontoId, ortId, DateTimeOffset.UtcNow, cancellationToken);
            if (!gesetzt)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Der Ort ist unbekannt.");
            }

            return Results.NoContent();
        });
    }

    private static SitzungKontext SitzungKontextAus(HttpContext http) =>
        (SitzungKontext)http.Items[SitzungFilter.ItemSchluessel]!;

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
