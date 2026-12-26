using System.Globalization;
using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record BeitragAnlegenAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("art")] string? Art,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record BeitragAnlegenAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm);

public sealed record BeitragAntwortAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record BeitragAntwortAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("elternbeitrag_id")] Guid ElternbeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm);

public sealed record BeitragBearbeitenAnfrage(
    [property: JsonPropertyName("text")] string? Text);

public sealed record BeitragBearbeitenAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("bearbeitet_am")] DateTimeOffset? BearbeitetAm);

public sealed record PinnwandVor(
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset VeroeffentlichtAm,
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId);

public sealed record PinnwandAntwort(
    [property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege,
    [property: JsonPropertyName("vor")] PinnwandVor? Vor);

/// <summary>
/// HTTP-Endpunkt fuer das Anlegen eines Aushangs (M06, E29; docs/01-mys-schnittstelle.md § 2).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln werden ueber
/// den Ablauf aufgerufen, nicht im Web nachgebaut (V2). Der Ort ist die bestaetigte
/// Ortszugehoerigkeit des Kontos, kein freies Ortsfeld. Kein SignalR, kein RWI-Aufruf im Web.
/// </summary>
public static class BeitragEndpunkte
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

        gruppe.MapPost("/beitraege", AnlegenAsync)
            .AddEndpointFilter<SitzungFilter>();

        // Oeffentlich lesbar (README § 3 "Lesen ohne Konto"); eine vorhandene gueltige Sitzung
        // verstaerkt die Ausblendung (Sperrfilter), ist aber nicht Pflicht (E-MYS-51).
        gruppe.MapGet("/beitraege", PinnwandAsync);

        gruppe.MapPost("/beitraege/{beitragId:guid}/antworten", AntwortenAsync)
            .AddEndpointFilter<SitzungFilter>();

        gruppe.MapDelete("/beitraege/{beitragId:guid}", LoeschenAsync)
            .AddEndpointFilter<SitzungFilter>();

        gruppe.MapPatch("/beitraege/{beitragId:guid}", BearbeitenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnlegenAsync(
        BeitragAnlegenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Ein Aushang erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (kontext.Konto.OrtId is null || kontext.Konto.OrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Dem Konto ist kein Ort zugeordnet.");
            }

            var ergebnis = await ablaeufe.AnlegenAsync(
                kontext.Konto.KontoId,
                kontext.Konto.OrtId.Value,
                anfrage?.Art,
                anfrage?.Text,
                anfrage?.IdempotenzSchluessel,
                cancellationToken);

            switch (ergebnis.Fehler)
            {
                case BeitragAnlegenFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Text (10 bis 2000 Zeichen), Art und idempotenz_schluessel sind Pflicht.");
                case BeitragAnlegenFehler.Konflikt:
                    return ProblemHelfer.Fehler(
                        http, 409, "beitrag_konflikt", "Beitrag besteht bereits",
                        "Der idempotenz_schluessel ist mit abweichendem Inhalt belegt.");
                case BeitragAnlegenFehler.Ausfall:
                    return Results.Json(
                        new BeitragAnlegenAntwort(
                            ergebnis.BeitragId!.Value,
                            BeitragRegeln.ZustandUnveroeffentlicht,
                            null),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var gelesen = await new BeitragRepository(db).LesenAsync(ergebnis.BeitragId!.Value);
            return Results.Json(
                new BeitragAnlegenAntwort(
                    ergebnis.BeitragId.Value,
                    gelesen?.Zustand ?? BeitragRegeln.ZustandVeroeffentlicht,
                    gelesen?.VeroeffentlichtAm),
                statusCode: ergebnis.Neu
                    ? StatusCodes.Status201Created
                    : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> AntwortenAsync(
        Guid beitragId,
        BeitragAntwortAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Eine Antwort erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await ablaeufe.AntwortenAsync(
                beitragId,
                kontext.Konto.KontoId,
                anfrage?.Text,
                anfrage?.IdempotenzSchluessel,
                cancellationToken);

            switch (ergebnis.Fehler)
            {
                case BeitragAnlegenFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Text (10 bis 2000 Zeichen) und idempotenz_schluessel sind Pflicht.");
                case BeitragAnlegenFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Der Elternbeitrag ist unbekannt oder nicht veroeffentlicht.");
                case BeitragAnlegenFehler.Konflikt:
                    return ProblemHelfer.Fehler(
                        http, 409, "beitrag_konflikt", "Beitrag besteht bereits",
                        "Der idempotenz_schluessel ist mit abweichendem Inhalt belegt.");
                case BeitragAnlegenFehler.Ausfall:
                    return Results.Json(
                        new BeitragAntwortAntwort(
                            ergebnis.BeitragId!.Value,
                            beitragId,
                            BeitragRegeln.ZustandUnveroeffentlicht,
                            null),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var gelesen = await new BeitragRepository(db).LesenAsync(ergebnis.BeitragId!.Value);
            return Results.Json(
                new BeitragAntwortAntwort(
                    ergebnis.BeitragId.Value,
                    gelesen?.ElternbeitragId ?? beitragId,
                    gelesen?.Zustand ?? BeitragRegeln.ZustandVeroeffentlicht,
                    gelesen?.VeroeffentlichtAm),
                statusCode: ergebnis.Neu
                    ? StatusCodes.Status201Created
                    : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> LoeschenAsync(
        Guid beitragId,
        HttpContext http,
        BeitragAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);

            // E-MYS-39: keine Pruefung von KontoRegeln.DarfSchreiben; der Verfasser darf seinen
            // Beitrag entfernen, auch wenn die Ortszugehoerigkeit entzogen wurde.
            var ergebnis = await ablaeufe.LoeschenAsync(
                beitragId,
                kontext.Konto.KontoId,
                cancellationToken);

            switch (ergebnis.Fehler)
            {
                case BeitragAnlegenFehler.NichtErlaubt:
                    return ProblemHelfer.Fehler(
                        http, 403, "nicht_erlaubt", "Nicht erlaubt",
                        "Nur der Verfasser darf seinen Beitrag loeschen.");
                case BeitragAnlegenFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Der Beitrag ist unbekannt.");
                case BeitragAnlegenFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Die Beitragskennung ist ungueltig.");
            }

            // E-MYS-38/E-MYS-39: auch bei RWI-Ausfall 204; der Widerruf bleibt ausstehend
            // und wird vom Abgleichlauf nachgeholt.
            return Results.NoContent();
        });
    }

    private static async Task<IResult> BearbeitenAsync(
        Guid beitragId,
        BeitragBearbeitenAnfrage? anfrage,
        HttpContext http,
        BeitragAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);

            // E-MYS-40: keine Pruefung von KontoRegeln.DarfSchreiben; der Verfasser darf seinen
            // Text berichtigen, auch wenn die Ortszugehoerigkeit entzogen wurde.
            var ergebnis = await ablaeufe.BearbeitenAsync(
                beitragId,
                kontext.Konto.KontoId,
                anfrage?.Text,
                cancellationToken);

            switch (ergebnis.Fehler)
            {
                case BeitragAnlegenFehler.NichtErlaubt:
                    return ProblemHelfer.Fehler(
                        http, 403, "nicht_erlaubt", "Nicht erlaubt",
                        "Nur der Verfasser darf seinen Beitrag bearbeiten.");
                case BeitragAnlegenFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Der Beitrag ist unbekannt.");
                case BeitragAnlegenFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Text (10 bis 2000 Zeichen) ist Pflicht.");
            }

            // Kein RWI-Aufruf: die Indexkarte traegt keinen Text.
            return Results.Ok(new BeitragBearbeitenAntwort(
                beitragId,
                ergebnis.Zustand ?? BeitragRegeln.ZustandVeroeffentlicht,
                ergebnis.BearbeitetAm));
        });
    }

    private static async Task<IResult> PinnwandAsync(
        HttpContext http,
        MysDb db,
        PinnwandAblaeufe pinnwand,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var ortWert = http.Request.Query["ort_id"].ToString();
            if (string.IsNullOrWhiteSpace(ortWert)
                || !Guid.TryParse(ortWert, out var ortId)
                || ortId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ort_id fehlt oder ist ungueltig.");
            }

            var limit = 20;
            var limitWert = http.Request.Query["limit"].ToString();
            if (!string.IsNullOrWhiteSpace(limitWert))
            {
                if (!int.TryParse(limitWert, NumberStyles.Integer, CultureInfo.InvariantCulture, out limit)
                    || limit < 1 || limit > 50)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "limit muss zwischen 1 und 50 liegen.");
                }
            }

            var vorAmWert = http.Request.Query["vor_veroeffentlicht_am"].ToString();
            var vorIdWert = http.Request.Query["vor_beitrag_id"].ToString();
            var hatVorAm = !string.IsNullOrWhiteSpace(vorAmWert);
            var hatVorId = !string.IsNullOrWhiteSpace(vorIdWert);
            if (hatVorAm != hatVorId)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "vor_veroeffentlicht_am und vor_beitrag_id sind nur gemeinsam gueltig.");
            }

            DateTimeOffset? vorAm = null;
            Guid? vorId = null;
            if (hatVorAm)
            {
                if (!DateTimeOffset.TryParse(
                        vorAmWert, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var gelesenAm)
                    || !Guid.TryParse(vorIdWert, out var gelesenId))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Das Keyset ist ungueltig.");
                }

                vorAm = gelesenAm;
                vorId = gelesenId;
            }

            var leserKontoId = await OptionaleKontoIdAsync(http, db);
            var ergebnis = await pinnwand.PinnwandLesenAsync(
                ortId, limit, vorAm, vorId, leserKontoId, cancellationToken);

            var vor = ergebnis.VorVeroeffentlichtAm is DateTimeOffset vorAmOut
                && ergebnis.VorBeitragId is Guid vorIdOut
                ? new PinnwandVor(vorAmOut, vorIdOut)
                : null;

            return Results.Json(
                new PinnwandAntwort(ergebnis.Beitraege, vor),
                statusCode: StatusCodes.Status200OK);
        });
    }

    /// <summary>
    /// Liest die optionale Sitzung fuer den offenen Pinnwand-Endpunkt (E-MYS-51). Eine fehlende
    /// oder ungueltige Sitzung gilt als Gast (<c>null</c>); die vorhandenen schreibenden Handler
    /// bleiben unberuehrt.
    /// </summary>
    private static async Task<Guid?> OptionaleKontoIdAsync(HttpContext http, MysDb db)
    {
        if (!http.Request.Cookies.TryGetValue(SitzungCookie.Name, out var schluessel)
            || string.IsNullOrEmpty(schluessel))
        {
            return null;
        }

        var sitzung = await new SitzungRepository(db).LadenNachSchluesselAsync(schluessel);
        if (sitzung is null
            || !SitzungRegeln.IstGueltig(sitzung.GueltigBis, sitzung.WiderrufenAm, DateTimeOffset.UtcNow))
        {
            return null;
        }

        var konto = await new KontoRepository(db).LadenAsync(sitzung.KontoId);
        if (konto is null || !KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            return null;
        }

        return konto.KontoId;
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
