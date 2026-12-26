using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record TerminAnlegenAnfrage(
    [property: JsonPropertyName("titel")] string? Titel,
    [property: JsonPropertyName("beschreibung")] string? Beschreibung,
    [property: JsonPropertyName("beginn_am")] DateTimeOffset? BeginnAm,
    [property: JsonPropertyName("ende_am")] DateTimeOffset? EndeAm,
    [property: JsonPropertyName("zeitzone")] string? Zeitzone,
    [property: JsonPropertyName("ganztaegig")] bool? Ganztaegig,
    [property: JsonPropertyName("kostenlos")] bool? Kostenlos,
    [property: JsonPropertyName("veranstalter")] string? Veranstalter,
    [property: JsonPropertyName("sichtbarkeit")] string? Sichtbarkeit,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record TerminBearbeitenAnfrage(
    [property: JsonPropertyName("titel")] string? Titel,
    [property: JsonPropertyName("beschreibung")] string? Beschreibung,
    [property: JsonPropertyName("beginn_am")] DateTimeOffset? BeginnAm,
    [property: JsonPropertyName("ende_am")] DateTimeOffset? EndeAm,
    [property: JsonPropertyName("zeitzone")] string? Zeitzone,
    [property: JsonPropertyName("ganztaegig")] bool? Ganztaegig,
    [property: JsonPropertyName("kostenlos")] bool? Kostenlos,
    [property: JsonPropertyName("veranstalter")] string? Veranstalter,
    [property: JsonPropertyName("sichtbarkeit")] string? Sichtbarkeit);

public sealed record TerminAbsagenAnfrage(
    [property: JsonPropertyName("absage_grund")] string? AbsageGrund);

public sealed record TerminAnlegenAntwort(
    [property: JsonPropertyName("termin_id")] Guid TerminId,
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId);

public sealed record TerminAntwort(
    [property: JsonPropertyName("termin_id")] Guid TerminId,
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("ort_id")] Guid OrtId,
    [property: JsonPropertyName("titel")] string Titel,
    [property: JsonPropertyName("beschreibung")] string? Beschreibung,
    [property: JsonPropertyName("beginn_am")] DateTimeOffset BeginnAm,
    [property: JsonPropertyName("ende_am")] DateTimeOffset EndeAm,
    [property: JsonPropertyName("zeitzone")] string Zeitzone,
    [property: JsonPropertyName("ganztaegig")] bool Ganztaegig,
    [property: JsonPropertyName("kostenlos")] bool? Kostenlos,
    [property: JsonPropertyName("veranstalter")] string? Veranstalter,
    [property: JsonPropertyName("sichtbarkeit")] string Sichtbarkeit,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("abgesagt_am")] DateTimeOffset? AbgesagtAm,
    [property: JsonPropertyName("absage_grund")] string? AbsageGrund,
    [property: JsonPropertyName("erstellt_am")] DateTimeOffset ErstelltAm,
    [property: JsonPropertyName("zuletzt_geaendert_am")] DateTimeOffset ZuletztGeaendertAm);

/// <summary>
/// HTTP-Endpunkte fuer den oeffentlichen Ortskalender (M35; E-MYS-42 bis E-MYS-44).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf im Web.
/// </summary>
public static class TerminEndpunkte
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

        gruppe.MapPost("/termine", AnlegenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPatch("/termine/{terminId:guid}", BearbeitenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/termine/{terminId:guid}/absagen", AbsagenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnlegenAsync(
        TerminAnlegenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Ein Termin erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (kontext.Konto.OrtId is null || kontext.Konto.OrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Dem Konto ist kein Ort zugeordnet.");
            }

            var ergebnis = await TerminAblaeufeAus(db, beitragAblaeufe).AnlegenAsync(
                kontext.Konto.KontoId,
                kontext.Konto.OrtId.Value,
                anfrage?.Sichtbarkeit,
                anfrage?.Titel,
                anfrage?.Beschreibung,
                anfrage?.BeginnAm,
                anfrage?.EndeAm,
                anfrage?.Zeitzone,
                anfrage?.Ganztaegig ?? false,
                anfrage?.Kostenlos,
                anfrage?.Veranstalter,
                anfrage?.IdempotenzSchluessel);

            switch (ergebnis.Fehler)
            {
                case TerminAblaufFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Titel, Zeitraum, Zeitzone, Sichtbarkeit und idempotenz_schluessel sind Pflicht.");
                case TerminAblaufFehler.Konflikt:
                    return ProblemHelfer.Fehler(
                        http, 409, "termin_konflikt", "Termin besteht bereits",
                        "Der idempotenz_schluessel ist mit abweichendem Inhalt belegt.");
                case TerminAblaufFehler.Verboten:
                    return ProblemHelfer.Fehler(
                        http, 403, "kein_recht", "Kein Recht",
                        "Der Termin darf nicht angelegt werden.");
                case TerminAblaufFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Der Termin wurde nicht gefunden.");
                case TerminAblaufFehler.Ausfall:
                    return Results.Json(
                        new TerminAnlegenAntwort(ergebnis.TerminId!.Value, ergebnis.BeitragId!.Value),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Json(
                new TerminAnlegenAntwort(ergebnis.TerminId!.Value, ergebnis.BeitragId!.Value),
                statusCode: ergebnis.Neu
                    ? StatusCodes.Status201Created
                    : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> BearbeitenAsync(
        Guid terminId,
        TerminBearbeitenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminAblaeufeAus(db, beitragAblaeufe).BearbeitenAsync(
                terminId,
                kontext.Konto.KontoId,
                anfrage?.Titel,
                anfrage?.Beschreibung,
                anfrage?.BeginnAm,
                anfrage?.EndeAm,
                anfrage?.Zeitzone,
                anfrage?.Ganztaegig ?? false,
                anfrage?.Kostenlos,
                anfrage?.Veranstalter,
                anfrage?.Sichtbarkeit);

            switch (ergebnis.Fehler)
            {
                case TerminAblaufFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Titel, Zeitraum, Zeitzone und Sichtbarkeit sind Pflicht.");
                case TerminAblaufFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "termin_nicht_gefunden", "Termin nicht gefunden",
                        "Der Termin besteht nicht.");
                case TerminAblaufFehler.Verboten:
                    return ProblemHelfer.Fehler(
                        http, 403, "kein_recht", "Kein Recht",
                        "Nur der Verfasser darf den Termin bearbeiten.");
            }

            var gelesen = await new TerminRepository(db).LesenAsync(terminId);
            return Results.Ok(Mappe(gelesen!));
        });
    }

    private static async Task<IResult> AbsagenAsync(
        Guid terminId,
        TerminAbsagenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminAblaeufeAus(db, beitragAblaeufe).AbsagenAsync(
                terminId, kontext.Konto.KontoId, anfrage?.AbsageGrund);

            switch (ergebnis.Fehler)
            {
                case TerminAblaufFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Die Terminkennung ist ungueltig.");
                case TerminAblaufFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "termin_nicht_gefunden", "Termin nicht gefunden",
                        "Der Termin besteht nicht.");
                case TerminAblaufFehler.Verboten:
                    return ProblemHelfer.Fehler(
                        http, 403, "kein_recht", "Kein Recht",
                        "Nur der Verfasser darf den Termin absagen.");
            }

            var gelesen = await new TerminRepository(db).LesenAsync(terminId);
            return Results.Ok(Mappe(gelesen!));
        });
    }

    private static TerminAblaeufe TerminAblaeufeAus(MysDb db, BeitragAblaeufe beitragAblaeufe) =>
        new(db, beitragAblaeufe, new TerminRepository(db));

    private static TerminAntwort Mappe(TerminEintrag t) => new(
        t.TerminId,
        t.BeitragId,
        t.OrtId,
        t.Titel,
        t.Beschreibung,
        t.BeginnAm,
        t.EndeAm,
        t.Zeitzone,
        t.Ganztaegig,
        t.Kostenlos,
        t.Veranstalter,
        t.Sichtbarkeit,
        t.Zustand,
        t.AbgesagtAm,
        t.AbsageGrund,
        t.ErstelltAm,
        t.ZuletztGeaendertAm);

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
