using System.Globalization;
using System.Text.Json;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// HTTP-Endpunkte der Konto-Voreinstellungen (docs/01-mys-schnittstelle.md § 11, Stufe 2).
/// Beide Endpunkte nur mit gueltiger Sitzung, ohne Kontoparameter im Pfad.
/// </summary>
public static class VoreinstellungEndpunkte
{
    public const string Basis = "/api/mys/v1/konto/voreinstellungen";

    private static readonly string[] ErlaubteFelder =
    {
        "art", "ortId", "empfaengerkreis", "zeitVon", "zeitBis"
    };

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            })
            .AddEndpointFilter<SitzungFilter>();

        gruppe.MapGet("", LesenAsync);
        gruppe.MapPatch("", AendernAsync);
    }

    private static async Task<IResult> LesenAsync(
        VoreinstellungRepository repository,
        HttpContext http)
    {
        var kontext = (SitzungKontext)http.Items[SitzungFilter.ItemSchluessel]!;
        var stand = await repository.LadenAsync(kontext.Konto.KontoId);
        if (stand is null)
        {
            return ProblemHelfer.Fehler(
                http, 404, "konto_fehlt", "Konto fehlt",
                "Das Konto wurde nicht gefunden.");
        }

        return Results.Json(Antwort(stand));
    }

    private static async Task<IResult> AendernAsync(
        VoreinstellungRepository repository,
        HttpContext http)
    {
        var kontext = (SitzungKontext)http.Items[SitzungFilter.ItemSchluessel]!;
        var kontoId = kontext.Konto.KontoId;

        JsonDocument dokument;
        try
        {
            dokument = await JsonDocument.ParseAsync(http.Request.Body);
        }
        catch (JsonException)
        {
            return ProblemHelfer.Fehler(
                http, 400, "eingabe", "Ungueltige Eingabe",
                "Der Anfragekoerper ist kein gueltiges JSON.");
        }

        using (dokument)
        {
            if (dokument.RootElement.ValueKind != JsonValueKind.Object)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Anfragekoerper muss ein JSON-Objekt sein.");
            }

            foreach (var eigenschaft in dokument.RootElement.EnumerateObject())
            {
                if (!ErlaubteFelder.Contains(eigenschaft.Name, StringComparer.Ordinal))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        $"Unbekanntes Feld: {eigenschaft.Name}.");
                }
            }

            var stand = await repository.LadenAsync(kontoId);
            if (stand is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "konto_fehlt", "Konto fehlt",
                    "Das Konto wurde nicht gefunden.");
            }

            var art = stand.Art;
            var ortId = stand.OrtId;
            var empfaengerkreis = stand.Empfaengerkreis;
            var zeitVon = stand.ZeitVon;
            var zeitBis = stand.ZeitBis;

            if (dokument.RootElement.TryGetProperty("art", out var artElement))
            {
                if (artElement.ValueKind != JsonValueKind.String)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "art muss ein Text sein.");
                }

                var wert = artElement.GetString();
                art = string.IsNullOrWhiteSpace(wert) ? "nicht_bestimmt" : wert!;
            }

            if (dokument.RootElement.TryGetProperty("ortId", out var ortElement))
            {
                if (ortElement.ValueKind == JsonValueKind.Null)
                {
                    ortId = null;
                }
                else if (ortElement.ValueKind == JsonValueKind.String
                         && Guid.TryParse(ortElement.GetString(), out var neueOrtId))
                {
                    ortId = neueOrtId;
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "ortId muss eine Kennung oder null sein.");
                }
            }

            if (dokument.RootElement.TryGetProperty("empfaengerkreis", out var kreisElement))
            {
                if (kreisElement.ValueKind != JsonValueKind.String)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "empfaengerkreis muss ein Text sein.");
                }

                var wert = kreisElement.GetString();
                if (wert != "heimatort" && wert != "nachbarschaft")
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "empfaengerkreis muss heimatort oder nachbarschaft sein.");
                }

                empfaengerkreis = wert!;
            }

            if (dokument.RootElement.TryGetProperty("zeitVon", out var vonElement))
            {
                if (vonElement.ValueKind == JsonValueKind.Null)
                {
                    zeitVon = null;
                }
                else if (vonElement.ValueKind == JsonValueKind.String
                         && TimeOnly.TryParseExact(vonElement.GetString(), "HH:mm",
                             CultureInfo.InvariantCulture, DateTimeStyles.None, out var von))
                {
                    zeitVon = von.ToTimeSpan();
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "zeitVon muss eine Uhrzeit HH:mm oder null sein.");
                }
            }

            if (dokument.RootElement.TryGetProperty("zeitBis", out var bisElement))
            {
                if (bisElement.ValueKind == JsonValueKind.Null)
                {
                    zeitBis = null;
                }
                else if (bisElement.ValueKind == JsonValueKind.String
                         && TimeOnly.TryParseExact(bisElement.GetString(), "HH:mm",
                             CultureInfo.InvariantCulture, DateTimeStyles.None, out var bis))
                {
                    zeitBis = bis.ToTimeSpan();
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "zeitBis muss eine Uhrzeit HH:mm oder null sein.");
                }
            }

            if ((zeitVon is null) != (zeitBis is null))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "zeitVon und zeitBis muessen zusammen gesetzt oder leer sein.");
            }

            if (zeitVon is not null && zeitBis is not null && zeitBis < zeitVon)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "zeitBis darf nicht vor zeitVon liegen.");
            }

            await repository.SpeichernAsync(kontoId, art, ortId, empfaengerkreis, zeitVon, zeitBis);

            var neu = await repository.LadenAsync(kontoId);
            return Results.Json(Antwort(neu!));
        }
    }

    private static object Antwort(VoreinstellungStand stand)
    {
        return new
        {
            art = stand.Art,
            ortId = stand.OrtId,
            ortName = stand.OrtName,
            empfaengerkreis = stand.Empfaengerkreis,
            zeitVon = stand.ZeitVon is null ? null : stand.ZeitVon.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
            zeitBis = stand.ZeitBis is null ? null : stand.ZeitBis.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
            zuletztGeaendertAm = stand.ZuletztGeaendertAm
        };
    }
}
