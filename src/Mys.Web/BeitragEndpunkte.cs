using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Realtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record BeitragOrtAnfrage(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("lat")] double? Lat,
    [property: JsonPropertyName("lon")] double? Lon);

public sealed record BeitragAnlegenAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("art")] string? Art,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel,
    [property: JsonPropertyName("ort")] BeitragOrtAnfrage? Ort,
    [property: JsonPropertyName("zeitpunktAm")] string? ZeitpunktAm,
    [property: JsonPropertyName("treffpunktart")] string? Treffpunktart,
    [property: JsonPropertyName("gruppeId")] Guid? GruppeId);

public sealed record BeitragAnlegenAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("kreis")] string Kreis,
    [property: JsonPropertyName("treffpunktart")] string Treffpunktart);

public sealed record BeitragAntwortAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record BeitragAntwortAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("elternbeitrag_id")] Guid ElternbeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("kreis")] string Kreis);

public sealed record BeitragBearbeitenAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("art")] JsonElement Art,
    [property: JsonPropertyName("ort")] JsonElement Ort,
    [property: JsonPropertyName("zeitpunktAm")] JsonElement ZeitpunktAm,
    [property: JsonPropertyName("kreis")] JsonElement Kreis);

public sealed record BeitragBearbeitenAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("bearbeitet_am")] DateTimeOffset? BearbeitetAm);

public sealed record PinnwandVor(
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset VeroeffentlichtAm,
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId);

public sealed record PinnwandAntwort(
    [property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege,
    [property: JsonPropertyName("vor")] PinnwandVor? Vor,
    [property: JsonPropertyName("seite")] int Seite,
    [property: JsonPropertyName("hatMehr")] bool HatMehr);

public sealed record SucheAntwort(
    [property: JsonPropertyName("treffer")] IReadOnlyList<PinnwandZeile> Treffer);

public sealed record ThemenAntwort(
    [property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege,
    [property: JsonPropertyName("vor")] PinnwandVor? Vor,
    [property: JsonPropertyName("tag")] string Tag,
    [property: JsonPropertyName("hatMehr")] bool HatMehr);

public sealed record PersonenAntwort(
    [property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege,
    [property: JsonPropertyName("vor")] PinnwandVor? Vor,
    [property: JsonPropertyName("hatMehr")] bool HatMehr);

public sealed record PersonenKopfAntwort(
    [property: JsonPropertyName("konto_id")] Guid KontoId,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("ort_name")] string? OrtName);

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

        // Stichwortsuche in der eigenen Ablage (M18, README § 7.2; E-MYS-90). Oeffentlich
        // lesbar wie die Pinnwand; kein RWI-Aufruf, kein SignalR.
        gruppe.MapGet("/suche", SucheAsync);

        // Thementreffpunkt (MYS-13-03, E-MYS-184, uistructure.md A15). Oeffentlich lesbar wie
        // die Pinnwand; eine vorhandene gueltige Sitzung verstaerkt nur den Sperrfilter.
        // Nur Lesen: kein Schreibweg, kein SignalR, kein RWI-Aufruf.
        gruppe.MapGet("/themen/{tag}", ThemenAsync);

        // Persoenlicher Treffpunkt (MYS-13-04, E-MYS-182/183, uistructure.md A13). Oeffentlich
        // lesbar wie die Pinnwand; eine vorhandene gueltige Sitzung verstaerkt nur den Sperrfilter.
        // Nur Lesen: kein Schreibweg, kein SignalR, kein RWI-Aufruf.
        gruppe.MapGet("/personen/{kontoId:guid}/beitraege", PersonenBeitraegeAsync);
        gruppe.MapGet("/personen/{kontoId:guid}", PersonenKopfAsync);

        // Oeffentlicher Permalink samt Antwortverlauf (M07, M08; E-MYS-55). Kein Sitzungszwang;
        // eine vorhandene gueltige Sitzung verstaerkt nur die Ausblendung.
        gruppe.MapGet("/beitraege/{beitragId:guid}", EinzelbeitragAsync);

        gruppe.MapPost("/beitraege/{beitragId:guid}/antworten", AntwortenAsync)
            .AddEndpointFilter<SitzungFilter>();

        gruppe.MapDelete("/beitraege/{beitragId:guid}", LoeschenAsync)
            .AddEndpointFilter<SitzungFilter>();

        gruppe.MapPatch("/beitraege/{beitragId:guid}", BearbeitenAsync)
            .AddEndpointFilter<SitzungFilter>();

        // Lesung vermerken (E-MYS-180, datastructure.md § 59.3): angemeldete Sitzung Pflicht,
        // eigener Beitrag zaehlt nicht, Wiederholung ohne zweite Zeile. Kein Schreiben in einem GET.
        gruppe.MapPost("/beitraege/{beitragId:guid}/lesung", LesungAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnlegenAsync(
        BeitragAnlegenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe ablaeufe,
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
                    "Ein Beitrag erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (kontext.Konto.OrtId is null || kontext.Konto.OrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Dem Konto ist kein Ort zugeordnet.");
            }

            DateTimeOffset? zeitpunktAm = null;
            if (!string.IsNullOrWhiteSpace(anfrage?.ZeitpunktAm))
            {
                if (!DateTimeOffset.TryParse(
                        anfrage.ZeitpunktAm, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var gelesenZeitpunkt))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "zeitpunktAm ist kein gueltiger Zeitpunkt.");
                }

                zeitpunktAm = gelesenZeitpunkt;
            }

            var ortId = kontext.Konto.OrtId.Value;
            Guid? gruppeId = null;
            if (anfrage?.GruppeId is Guid gewaehlteGruppe && gewaehlteGruppe != Guid.Empty)
            {
                var gruppe = await new GruppeRepository(db).LesenAsync(gewaehlteGruppe);
                if (gruppe is null)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Die angegebene Gruppe ist unbekannt.");
                }

                if (!GruppenRegeln.DarfJederSchreiben(gruppe.Sichtbarkeit))
                {
                    var mitglied = await new GruppeRepository(db).IstMitgliedAsync(
                        gewaehlteGruppe, kontext.Konto.KontoId);
                    if (!mitglied)
                    {
                        return ProblemHelfer.Fehler(
                            http, 403, "nicht_erlaubt", "Nicht erlaubt",
                            "In diese Gruppe duerfen nur Mitglieder schreiben.");
                    }
                }

                ortId = gruppe.OrtId;
                gruppeId = gewaehlteGruppe;
            }

            var ergebnis = await ablaeufe.AnlegenAsync(
                kontext.Konto.KontoId,
                ortId,
                anfrage?.Art,
                anfrage?.Text,
                anfrage?.IdempotenzSchluessel,
                cancellationToken,
                anfrage?.Ort?.Name,
                anfrage?.Ort?.Lat,
                anfrage?.Ort?.Lon,
                zeitpunktAm,
                anfrage?.Treffpunktart,
                gruppeId);

            var gelesen = ergebnis.BeitragId is Guid geleseneId
                ? await new BeitragRepository(db).LesenAsync(geleseneId)
                : null;

            switch (ergebnis.Fehler)
            {
                case BeitragAnlegenFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Text (10 bis 2000 Zeichen) und idempotenz_schluessel sind Pflicht; ort und zeitpunktAm muessen gueltig sein.");
                case BeitragAnlegenFehler.Konflikt:
                    return ProblemHelfer.Fehler(
                        http, 409, "beitrag_konflikt", "Beitrag besteht bereits",
                        "Der idempotenz_schluessel ist mit abweichendem Inhalt belegt.");
                case BeitragAnlegenFehler.Ausfall:
                    return Results.Json(
                        new BeitragAnlegenAntwort(
                            ergebnis.BeitragId!.Value,
                            BeitragRegeln.ZustandUnveroeffentlicht,
                            null,
                            gelesen?.Kreis ?? "nachbarschaft",
                            gelesen?.Treffpunktart ?? BeitragRegeln.TreffpunktartPersoenlichUndOrt),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            // Erst nach erfolgreicher Veroeffentlichung genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Veroeffentlicht && ergebnis.Neu)
            {
                await hinweise.MeldeAnOrtAsync("board", gelesen?.OrtId ?? kontext.Konto.OrtId!.Value);
            }

            return Results.Json(
                new BeitragAnlegenAntwort(
                    ergebnis.BeitragId!.Value,
                    gelesen?.Zustand ?? BeitragRegeln.ZustandVeroeffentlicht,
                    gelesen?.VeroeffentlichtAm,
                    gelesen?.Kreis ?? "nachbarschaft",
                    gelesen?.Treffpunktart ?? BeitragRegeln.TreffpunktartPersoenlichUndOrt),
                statusCode: ergebnis.Neu
                    ? StatusCodes.Status201Created
                    : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> LesungAsync(
        Guid beitragId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var repository = new BeitragRepository(db);
            var beitrag = await repository.LesenAsync(beitragId);
            if (beitrag is null || beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Der Beitrag ist unbekannt oder nicht veroeffentlicht.");
            }

            // E-MYS-180: die eigene Lesung des Verfassers zaehlt nicht.
            if (beitrag.VerfasserKontoId == kontext.Konto.KontoId)
            {
                return Results.NoContent();
            }

            await repository.LesungVermerkenAsync(beitragId, kontext.Konto.KontoId, DateTimeOffset.UtcNow);
            return Results.NoContent();
        });
    }

    private static async Task<IResult> AntwortenAsync(
        Guid beitragId,
        BeitragAntwortAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe ablaeufe,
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
                    "Eine Antwort erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await ablaeufe.AntwortenAsync(
                beitragId,
                kontext.Konto.KontoId,
                anfrage?.Text,
                anfrage?.IdempotenzSchluessel,
                cancellationToken);

            var gelesen = ergebnis.BeitragId is Guid geleseneId
                ? await new BeitragRepository(db).LesenAsync(geleseneId)
                : null;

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
                            null,
                            gelesen?.Kreis ?? "nachbarschaft"),
                        statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            // Erst nach erfolgreicher Veroeffentlichung der Antwort genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Veroeffentlicht && ergebnis.Neu && gelesen is not null)
            {
                await hinweise.MeldeAnOrtAsync("board", gelesen.OrtId);
            }

            return Results.Json(
                new BeitragAntwortAntwort(
                    ergebnis.BeitragId!.Value,
                    gelesen?.ElternbeitragId ?? beitragId,
                    gelesen?.Zustand ?? BeitragRegeln.ZustandVeroeffentlicht,
                    gelesen?.VeroeffentlichtAm,
                    gelesen?.Kreis ?? "nachbarschaft"),
                statusCode: ergebnis.Neu
                    ? StatusCodes.Status201Created
                    : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> LoeschenAsync(
        Guid beitragId,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe ablaeufe,
        EchtzeitHinweise hinweise,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);

            // E-MYS-39: keine Pruefung von KontoRegeln.DarfSchreiben; der Verfasser darf seinen
            // Beitrag entfernen, auch wenn die Ortszugehoerigkeit entzogen wurde.
            var beitrag = await new BeitragRepository(db).LesenAsync(beitragId);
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

            // Erst nach erfolgreichem Loeschen genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Geloescht && beitrag is not null)
            {
                await hinweise.MeldeAnOrtAsync("board", beitrag.OrtId);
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
            // E-MYS-139: art, ort und zeitpunktAm sind optional; Feld fehlt = unveraendert,
            // ausdruecklich null/leer = leeren.
            var artGesetzt = anfrage is not null && anfrage.Art.ValueKind != JsonValueKind.Undefined;
            string? art = null;
            if (artGesetzt)
            {
                var element = anfrage!.Art;
                if (element.ValueKind == JsonValueKind.Null)
                {
                    art = null;
                }
                else if (element.ValueKind == JsonValueKind.String)
                {
                    art = element.GetString();
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "art muss ein Text oder null sein.");
                }
            }

            var ortGesetzt = anfrage is not null && anfrage.Ort.ValueKind != JsonValueKind.Undefined;
            string? ortNennung = null;
            double? geoLat = null;
            double? geoLon = null;
            if (ortGesetzt)
            {
                var element = anfrage!.Ort;
                if (element.ValueKind == JsonValueKind.Null)
                {
                    // Leeren.
                }
                else if (element.ValueKind == JsonValueKind.Object)
                {
                    if (element.TryGetProperty("name", out var nameEl)
                        && nameEl.ValueKind != JsonValueKind.Null)
                    {
                        if (nameEl.ValueKind != JsonValueKind.String)
                        {
                            return ProblemHelfer.Fehler(
                                http, 400, "eingabe", "Ungueltige Eingabe",
                                "ort.name muss ein Text sein.");
                        }

                        ortNennung = nameEl.GetString();
                    }

                    if (element.TryGetProperty("lat", out var latEl)
                        && latEl.ValueKind != JsonValueKind.Null)
                    {
                        if (latEl.ValueKind != JsonValueKind.Number || !latEl.TryGetDouble(out var lat))
                        {
                            return ProblemHelfer.Fehler(
                                http, 400, "eingabe", "Ungueltige Eingabe",
                                "ort.lat muss eine Zahl sein.");
                        }

                        geoLat = lat;
                    }

                    if (element.TryGetProperty("lon", out var lonEl)
                        && lonEl.ValueKind != JsonValueKind.Null)
                    {
                        if (lonEl.ValueKind != JsonValueKind.Number || !lonEl.TryGetDouble(out var lon))
                        {
                            return ProblemHelfer.Fehler(
                                http, 400, "eingabe", "Ungueltige Eingabe",
                                "ort.lon muss eine Zahl sein.");
                        }

                        geoLon = lon;
                    }
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "ort muss ein Objekt oder null sein.");
                }
            }

            var zeitpunktGesetzt = anfrage is not null
                && anfrage.ZeitpunktAm.ValueKind != JsonValueKind.Undefined;
            DateTimeOffset? zeitpunktAm = null;
            if (zeitpunktGesetzt)
            {
                var element = anfrage!.ZeitpunktAm;
                if (element.ValueKind == JsonValueKind.Null)
                {
                    // Leeren.
                }
                else if (element.ValueKind == JsonValueKind.String)
                {
                    if (!DateTimeOffset.TryParse(
                            element.GetString(), CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind, out var gelesenZeitpunkt))
                    {
                        return ProblemHelfer.Fehler(
                            http, 400, "eingabe", "Ungueltige Eingabe",
                            "zeitpunktAm ist kein gueltiger Zeitpunkt.");
                    }

                    zeitpunktAm = gelesenZeitpunkt;
                }
                else
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "zeitpunktAm muss ein Zeitpunkt oder null sein.");
                }
            }

            var kreisGesetzt = anfrage is not null && anfrage.Kreis.ValueKind != JsonValueKind.Undefined;
            string? kreis = null;
            if (kreisGesetzt)
            {
                var element = anfrage!.Kreis;
                if (element.ValueKind != JsonValueKind.String)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "kreis muss heimatort oder nachbarschaft sein.");
                }

                var wert = element.GetString();
                if (wert is not ("heimatort" or "nachbarschaft"))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "kreis muss heimatort oder nachbarschaft sein.");
                }

                kreis = wert;
            }

            var ergebnis = await ablaeufe.BearbeitenAsync(
                beitragId,
                kontext.Konto.KontoId,
                anfrage?.Text,
                cancellationToken,
                artGesetzt,
                art,
                ortGesetzt,
                ortNennung,
                geoLat,
                geoLon,
                zeitpunktGesetzt,
                zeitpunktAm,
                kreis);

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
                case BeitragAnlegenFehler.ReichweiteGeerbt:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Die Reichweite einer Antwort folgt ihrem Beitrag.");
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

            // Ordnung (MYS-13-05, E-MYS-181): "neu" (Vorgabe, Keyset) oder "relevanz" (Seiten).
            var ordnung = http.Request.Query["ordnung"].ToString();
            if (string.IsNullOrWhiteSpace(ordnung))
            {
                ordnung = "neu";
            }

            if (ordnung is not ("neu" or "relevanz"))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ordnung muss neu oder relevanz sein.");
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

            var seiteWert = http.Request.Query["seite"].ToString();
            var hatSeite = !string.IsNullOrWhiteSpace(seiteWert);
            var seite = 0;
            if (hatSeite)
            {
                if (!int.TryParse(seiteWert, NumberStyles.Integer, CultureInfo.InvariantCulture, out seite)
                    || seite < 0 || seite > 200)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "seite muss zwischen 0 und 200 liegen.");
                }
            }

            if (ordnung == "neu" && hatSeite)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "seite ist nur mit ordnung=relevanz gueltig.");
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

            if (ordnung == "relevanz" && (hatVorAm || hatVorId))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "vor_veroeffentlicht_am und vor_beitrag_id sind nur mit ordnung=neu gueltig.");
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

            // Art-Filter (M13, E-MYS-52): Mehrfachauswahl ueber alle art-Werte. Keine feste
            // Artenliste (E11/BEITRAG-03 offen); leerer Wert, mehr als 20 Werte oder ein Wert
            // laenger als 64 Zeichen sind ungueltig.
            var arten = new List<string>();
            foreach (var artWert in http.Request.Query["art"])
            {
                if (string.IsNullOrWhiteSpace(artWert) || artWert.Length > 64)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "art darf nicht leer und hoechstens 64 Zeichen lang sein.");
                }

                arten.Add(artWert);
            }

            if (arten.Count > 20)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Hoechstens 20 art-Werte sind erlaubt.");
            }

            // Zeitraum-Filter (M12, E-MYS-52): von einschliesslich, bis ausschliesslich
            // (halboffen); beide unabhaengig optional.
            DateTimeOffset? von = null;
            DateTimeOffset? bis = null;
            if (http.Request.Query.TryGetValue("von", out var vonWerte))
            {
                if (!DateTimeOffset.TryParse(
                        vonWerte.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var gelesenVon))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "von ist kein gueltiger Zeitpunkt.");
                }

                von = gelesenVon;
            }

            if (http.Request.Query.TryGetValue("bis", out var bisWerte))
            {
                if (!DateTimeOffset.TryParse(
                        bisWerte.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var gelesenBis))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "bis ist kein gueltiger Zeitpunkt.");
                }

                bis = gelesenBis;
            }

            if (von is DateTimeOffset vonOut && bis is DateTimeOffset bisOut && bisOut <= vonOut)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "bis muss nach von liegen.");
            }

            var leserKontoId = await OptionaleKontoIdAsync(http, db);

            if (ordnung == "relevanz")
            {
                var relevanz = await pinnwand.RelevanzLesenAsync(
                    ortId, seite, limit, leserKontoId,
                    arten.Count > 0 ? arten : null, von, bis, cancellationToken);

                return Results.Json(
                    new PinnwandAntwort(relevanz.Beitraege, null, seite, relevanz.HatMehr),
                    statusCode: StatusCodes.Status200OK);
            }

            var ergebnis = await pinnwand.PinnwandLesenAsync(
                ortId, limit, vorAm, vorId, leserKontoId,
                arten.Count > 0 ? arten : null, von, bis, cancellationToken);

            var vor = ergebnis.VorVeroeffentlichtAm is DateTimeOffset vorAmOut
                && ergebnis.VorBeitragId is Guid vorIdOut
                ? new PinnwandVor(vorAmOut, vorIdOut)
                : null;

            return Results.Json(
                new PinnwandAntwort(ergebnis.Beitraege, vor, 0, vor is not null),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> SucheAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var q = http.Request.Query["q"].ToString().Trim();
            if (q.Length < 2 || q.Length > 100)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "q muss nach dem Trimmen 2 bis 100 Zeichen lang sein.");
            }

            var ortWert = http.Request.Query["ort_id"].ToString();
            if (string.IsNullOrWhiteSpace(ortWert)
                || !Guid.TryParse(ortWert, out var ortId)
                || ortId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ort_id fehlt oder ist ungueltig.");
            }

            DateTimeOffset? von = null;
            DateTimeOffset? bis = null;
            if (http.Request.Query.TryGetValue("von", out var vonWerte)
                && !string.IsNullOrWhiteSpace(vonWerte.ToString()))
            {
                if (!DateTimeOffset.TryParse(
                        vonWerte.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var gelesenVon))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "von ist kein gueltiger Zeitpunkt.");
                }

                von = gelesenVon;
            }

            if (http.Request.Query.TryGetValue("bis", out var bisWerte)
                && !string.IsNullOrWhiteSpace(bisWerte.ToString()))
            {
                if (!DateTimeOffset.TryParse(
                        bisWerte.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var gelesenBis))
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "bis ist kein gueltiger Zeitpunkt.");
                }

                bis = gelesenBis;
            }

            if (von is DateTimeOffset vonOut && bis is DateTimeOffset bisOut && bisOut <= vonOut)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "bis muss nach von liegen.");
            }

            var leserKontoId = await OptionaleKontoIdAsync(http, db);
            var eintraege = await new BeitragRepository(db).SucheAsync(
                ortId, q, von, bis, 50, leserKontoId);

            var konten = new KontoRepository(db);
            var zeilen = new List<PinnwandZeile>(eintraege.Count);
            foreach (var eintrag in eintraege)
            {
                string? anzeigename = null;
                if (eintrag.VerfasserKontoId is Guid verfasserId && verfasserId != Guid.Empty)
                {
                    var konto = await konten.LadenAsync(verfasserId);
                    anzeigename = konto?.Anzeigename;
                }

                zeilen.Add(new PinnwandZeile(
                    eintrag.BeitragId,
                    eintrag.Art,
                    eintrag.Text,
                    anzeigename,
                    eintrag.VeroeffentlichtAm,
                    eintrag.ElternbeitragId,
                    eintrag.OrtNennung,
                    eintrag.GeoLat,
                    eintrag.GeoLon,
                    Zeitpunkt.AlsUtcText(eintrag.ZeitpunktAm),
                    eintrag.Kreis,
                    eintrag.Treffpunktart,
                    eintrag.Hashtags,
                    eintrag.Lesungen));
            }

            return Results.Json(
                new SucheAntwort(zeilen),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> ThemenAsync(
        string tag,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var normiert = HashtagRegeln.Normiere(tag);
            if (normiert is null)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "tag fehlt oder ist ungueltig.");
            }

            var ueberallWert = http.Request.Query["ueberall"].ToString();
            var ueberall = string.Equals(ueberallWert, "true", StringComparison.OrdinalIgnoreCase);

            Guid? ortId = null;
            if (!ueberall)
            {
                var ortWert = http.Request.Query["ort_id"].ToString();
                if (string.IsNullOrWhiteSpace(ortWert)
                    || !Guid.TryParse(ortWert, out var gelesenOrt)
                    || gelesenOrt == Guid.Empty)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "ort_id fehlt oder ist ungueltig.");
                }

                ortId = gelesenOrt;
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
            var eintraege = await new BeitragRepository(db).ThemenAsync(
                normiert, ortId, vorAm, vorId, limit + 1, leserKontoId);

            var hatMehr = eintraege.Count > limit;
            var geliefert = hatMehr ? eintraege.Take(limit).ToList() : eintraege.ToList();

            var konten = new KontoRepository(db);
            var zeilen = new List<PinnwandZeile>(geliefert.Count);
            foreach (var eintrag in geliefert)
            {
                string? anzeigename = null;
                if (eintrag.VerfasserKontoId is Guid verfasserId && verfasserId != Guid.Empty)
                {
                    var konto = await konten.LadenAsync(verfasserId);
                    anzeigename = konto?.Anzeigename;
                }

                zeilen.Add(new PinnwandZeile(
                    eintrag.BeitragId,
                    eintrag.Art,
                    eintrag.Text,
                    anzeigename,
                    eintrag.VeroeffentlichtAm,
                    eintrag.ElternbeitragId,
                    eintrag.OrtNennung,
                    eintrag.GeoLat,
                    eintrag.GeoLon,
                    Zeitpunkt.AlsUtcText(eintrag.ZeitpunktAm),
                    eintrag.Kreis,
                    eintrag.Treffpunktart,
                    eintrag.Hashtags,
                    eintrag.Lesungen));
            }

            var letzter = geliefert.Count > 0 ? geliefert[^1] : null;
            var vor = letzter?.VeroeffentlichtAm is DateTimeOffset vorAmOut
                && letzter.BeitragId is Guid vorIdOut
                ? new PinnwandVor(vorAmOut, vorIdOut)
                : null;

            return Results.Json(
                new ThemenAntwort(zeilen, vor, normiert, hatMehr),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> PersonenBeitraegeAsync(
        Guid kontoId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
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
            var eintraege = await new BeitragRepository(db).PersonenBeitraegeAsync(
                kontoId, vorAm, vorId, limit + 1, leserKontoId);

            var hatMehr = eintraege.Count > limit;
            var geliefert = hatMehr ? eintraege.Take(limit).ToList() : eintraege.ToList();

            var konten = new KontoRepository(db);
            var zeilen = new List<PinnwandZeile>(geliefert.Count);
            foreach (var eintrag in geliefert)
            {
                string? anzeigename = null;
                if (eintrag.VerfasserKontoId is Guid verfasserId && verfasserId != Guid.Empty)
                {
                    var konto = await konten.LadenAsync(verfasserId);
                    anzeigename = konto?.Anzeigename;
                }

                zeilen.Add(new PinnwandZeile(
                    eintrag.BeitragId,
                    eintrag.Art,
                    eintrag.Text,
                    anzeigename,
                    eintrag.VeroeffentlichtAm,
                    eintrag.ElternbeitragId,
                    eintrag.OrtNennung,
                    eintrag.GeoLat,
                    eintrag.GeoLon,
                    Zeitpunkt.AlsUtcText(eintrag.ZeitpunktAm),
                    eintrag.Kreis,
                    eintrag.Treffpunktart,
                    eintrag.Hashtags,
                    eintrag.Lesungen));
            }

            var letzter = geliefert.Count > 0 ? geliefert[^1] : null;
            var vor = letzter?.VeroeffentlichtAm is DateTimeOffset vorAmOut
                && letzter.BeitragId is Guid vorIdOut
                ? new PinnwandVor(vorAmOut, vorIdOut)
                : null;

            return Results.Json(
                new PersonenAntwort(zeilen, vor, hatMehr),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> PersonenKopfAsync(
        Guid kontoId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var konto = await new KontoRepository(db).LadenAsync(kontoId);
            if (konto is null || konto.Zustand == KontoRegeln.ZustandGeloescht)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Dieses Konto ist unbekannt.");
            }

            string? ortName = null;
            if (konto.OrtId is Guid ortId && ortId != Guid.Empty)
            {
                var ort = await new OrtRepository(db).LesenAsync(ortId);
                ortName = ort?.Name;
            }

            return Results.Json(
                new PersonenKopfAntwort(konto.KontoId, konto.Anzeigename, ortName),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> EinzelbeitragAsync(
        Guid beitragId,
        HttpContext http,
        MysDb db,
        BeitragVerlaufAblaeufe verlauf,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var leserKontoId = await OptionaleKontoIdAsync(http, db);
            var ergebnis = await verlauf.VerlaufLesenAsync(beitragId, leserKontoId, cancellationToken);
            if (ergebnis is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Der Beitrag ist unbekannt oder nicht veroeffentlicht.");
            }

            return Results.Json(ergebnis, statusCode: StatusCodes.Status200OK);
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
