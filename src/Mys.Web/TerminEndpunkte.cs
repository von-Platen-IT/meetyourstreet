using System.Globalization;
using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Realtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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

public sealed record TerminListeAntwort(
    [property: JsonPropertyName("termine")] IReadOnlyList<TerminAntwort> Termine);

/// <summary>
/// HTTP-Endpunkte fuer den oeffentlichen Ortskalender (M35; E-MYS-42 bis E-MYS-45).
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

        gruppe.MapGet("/termine", ListeAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/termine", AnlegenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPatch("/termine/{terminId:guid}", BearbeitenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/termine/{terminId:guid}/absagen", AbsagenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> ListeAsync(
        [FromQuery(Name = "ort_id")] Guid? ortId,
        [FromQuery(Name = "von")] string? von,
        [FromQuery(Name = "bis")] string? bis,
        [FromQuery(Name = "zeitzone")] string? zeitzone,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (ortId is null || ortId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ort_id ist Pflicht und muss eine gueltige Kennung sein.");
            }

            var zone = string.IsNullOrWhiteSpace(zeitzone) ? "Europe/Berlin" : zeitzone;
            if (!TerminRegeln.IstZeitzoneGueltig(zone))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Zeitzone ist unbekannt.");
            }

            var hatVon = !string.IsNullOrWhiteSpace(von);
            var hatBis = !string.IsNullOrWhiteSpace(bis);
            if (hatVon != hatBis)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "von und bis sind gemeinsam oder gar nicht anzugeben.");
            }

            var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
            DateOnly vonDatum;
            DateOnly bisDatum;
            if (!hatVon)
            {
                vonDatum = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz).DateTime);
                bisDatum = vonDatum;
            }
            else
            {
                if (!DateOnly.TryParseExact(von, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out vonDatum)
                    || !DateOnly.TryParseExact(bis, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out bisDatum))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "von und bis muessen im Format JJJJ-MM-TT angegeben werden.");
                }

                if (bisDatum < vonDatum)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "bis darf nicht vor von liegen.");
                }
            }

            var vonLokal = vonDatum.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            var bisLokal = bisDatum.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            var vonUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(vonLokal, tz), TimeSpan.Zero);
            var bisUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(bisLokal, tz), TimeSpan.Zero);

            var kontext = SitzungKontextAus(http);
            var liste = await new TerminRepository(db).ListeOeffentlicherAsync(
                ortId.Value, vonUtc, bisUtc, kontext.Konto.KontoId);
            return Results.Ok(new TerminListeAntwort(liste.Select(Mappe).ToList()));
        });
    }

    private static async Task<IResult> AnlegenAsync(
        TerminAnlegenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        EchtzeitHinweise hinweise,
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

            if ((anfrage?.Ganztaegig ?? false)
                && anfrage?.BeginnAm is not null
                && anfrage?.EndeAm is not null
                && TerminRegeln.IstZeitzoneGueltig(anfrage.Zeitzone)
                && !TerminRegeln.IstGanztagsZeitraumGueltig(
                    anfrage.BeginnAm.Value, anfrage.EndeAm.Value, anfrage.Zeitzone))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Bei einem ganztägigen Termin müssen Beginn und Ende auf Mitternacht in der Zeitzone des Termins liegen.");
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

            // Erst nach erfolgreichem Anlegen genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Neu)
            {
                var termin = await new TerminRepository(db).LesenAsync(ergebnis.TerminId!.Value);
                if (termin is not null)
                {
                    await hinweise.MeldeAnOrtAsync("calendar", termin.OrtId);
                }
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
        EchtzeitHinweise hinweise,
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

            // Erst nach erfolgreicher Absage genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Geaendert && gelesen is not null)
            {
                await hinweise.MeldeAnOrtAsync("calendar", gelesen.OrtId);
            }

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
