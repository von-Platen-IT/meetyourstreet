using System.Globalization;
using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record GruppeAnlegenAnfrage(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("sichtbarkeit")] string? Sichtbarkeit,
    [property: JsonPropertyName("ortId")] Guid? OrtId);

public sealed record GruppeAnlegenAntwort(
    [property: JsonPropertyName("gruppeId")] Guid GruppeId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("sichtbarkeit")] string Sichtbarkeit,
    [property: JsonPropertyName("ortId")] Guid OrtId,
    [property: JsonPropertyName("mitgliederzahl")] int Mitgliederzahl,
    [property: JsonPropertyName("mitglied")] bool Mitglied);

public sealed record GruppenAntwort(
    [property: JsonPropertyName("gruppen")] IReadOnlyList<GruppeZeile> Gruppen);

public sealed record GruppeKopfAntwort(
    [property: JsonPropertyName("gruppeId")] Guid GruppeId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("sichtbarkeit")] string Sichtbarkeit,
    [property: JsonPropertyName("ortId")] Guid OrtId,
    [property: JsonPropertyName("mitgliederzahl")] int Mitgliederzahl,
    [property: JsonPropertyName("mitglied")] bool Mitglied);

public sealed record GruppeBeitrittAntwort(
    [property: JsonPropertyName("gruppeId")] Guid GruppeId,
    [property: JsonPropertyName("mitglied")] bool Mitglied);

public sealed record GruppeMitgliederAntwort(
    [property: JsonPropertyName("mitglieder")] IReadOnlyList<GruppeMitgliedZeile> Mitglieder);

public sealed record GruppeMitgliedAnfrage(
    [property: JsonPropertyName("kontoId")] Guid? KontoId);

public sealed record GruppenBeitraegeAntwort(
    [property: JsonPropertyName("beitraege")] IReadOnlyList<PinnwandZeile> Beitraege,
    [property: JsonPropertyName("vor")] PinnwandVor? Vor,
    [property: JsonPropertyName("hatMehr")] bool HatMehr);

/// <summary>
/// HTTP-Endpunkte der Gruppen (MYS-13-06, uistructure.md A16, datastructure.md § 59.4).
/// Basis /api/mys/v1. Rechte prüft der Dienst bei jedem Zugriff (V4); private Gruppen
/// Fremder erscheinen als 404 (kein Verrat der Existenz).
/// </summary>
public static class GruppenEndpunkte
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

        gruppe.MapPost("/gruppen", AnlegenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/gruppen", ListeAsync);
        gruppe.MapGet("/gruppen/{gruppeId:guid}", KopfAsync);
        gruppe.MapGet("/gruppen/{gruppeId:guid}/beitraege", BeitraegeAsync);
        gruppe.MapPost("/gruppen/{gruppeId:guid}/beitritt", BeitretenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/gruppen/{gruppeId:guid}/beitritt", VerlassenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/gruppen/{gruppeId:guid}/mitglieder", MitgliederAsync);
        gruppe.MapPost("/gruppen/{gruppeId:guid}/mitglieder", AufnehmenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/gruppen/{gruppeId:guid}/mitglieder/{kontoId:guid}", EntfernenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnlegenAsync(
        GruppeAnlegenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        GruppeAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Eine Gruppe erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ortId = anfrage?.OrtId ?? kontext.Konto.OrtId;
            if (ortId is null || ortId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Dem Konto ist kein Ort zugeordnet.");
            }

            if (anfrage?.OrtId is Guid gewaehlt && gewaehlt != Guid.Empty)
            {
                var ort = await new OrtRepository(db).LesenAsync(gewaehlt);
                if (ort is null)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Der angegebene Ort ist unbekannt.");
                }
            }

            var ergebnis = await ablaeufe.AnlegenAsync(
                kontext.Konto.KontoId, ortId.Value, anfrage?.Name, anfrage?.Sichtbarkeit, cancellationToken);

            switch (ergebnis.Fehler)
            {
                case GruppeFehler.Eingabe:
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Name (3 bis 80 Zeichen) und Sichtbarkeit sind Pflicht.");
                case GruppeFehler.Konflikt:
                    return ProblemHelfer.Fehler(
                        http, 409, "konflikt", "Name bereits vergeben",
                        "Eine oeffentliche Gruppe mit diesem Namen gibt es schon. Bitte waehle einen anderen Namen.");
            }

            var gruppe = await new GruppeRepository(db).LesenAsync(ergebnis.GruppeId!.Value);
            return Results.Json(
                new GruppeAnlegenAntwort(
                    ergebnis.GruppeId!.Value,
                    gruppe?.Name ?? anfrage?.Name ?? string.Empty,
                    gruppe?.Sichtbarkeit ?? anfrage?.Sichtbarkeit ?? string.Empty,
                    gruppe?.OrtId ?? ortId.Value,
                    1,
                    true),
                statusCode: StatusCodes.Status201Created);
        });
    }

    private static async Task<IResult> ListeAsync(
        HttpContext http,
        MysDb db,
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

            var kontoId = await OptionaleKontoIdAsync(http, db);
            var gruppen = await new GruppeRepository(db).ListeAsync(ortId, kontoId);
            return Results.Json(new GruppenAntwort(gruppen), statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> KopfAsync(
        Guid gruppeId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontoId = await OptionaleKontoIdAsync(http, db);
            var gruppe = await new GruppeRepository(db).LesenAsync(gruppeId);
            if (gruppe is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Die Gruppe ist unbekannt.");
            }

            var mitglied = kontoId is Guid k && await new GruppeRepository(db).IstMitgliedAsync(gruppeId, k);
            if (gruppe.Sichtbarkeit == GruppenRegeln.SichtbarkeitPrivat && !mitglied)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Die Gruppe ist unbekannt.");
            }

            var zahl = await new GruppeRepository(db).MitgliederzahlAsync(gruppeId);
            return Results.Json(
                new GruppeKopfAntwort(gruppe.GruppeId, gruppe.Name, gruppe.Sichtbarkeit, gruppe.OrtId, zahl, mitglied),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> BeitraegeAsync(
        Guid gruppeId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var gruppe = await new GruppeRepository(db).LesenAsync(gruppeId);
            if (gruppe is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Die Gruppe ist unbekannt.");
            }

            var kontoId = await OptionaleKontoIdAsync(http, db);
            if (gruppe.Sichtbarkeit == GruppenRegeln.SichtbarkeitPrivat)
            {
                var mitglied = kontoId is Guid k && await new GruppeRepository(db).IstMitgliedAsync(gruppeId, k);
                if (!mitglied)
                {
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Gruppe ist unbekannt.");
                }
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

            var eintraege = await new BeitragRepository(db).GruppenBeitraegeAsync(
                gruppeId, vorAm, vorId, limit + 1, kontoId);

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
                new GruppenBeitraegeAntwort(zeilen, vor, hatMehr),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> BeitretenAsync(
        Guid gruppeId,
        HttpContext http,
        MysDb db,
        GruppeAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await ablaeufe.BeitretenAsync(gruppeId, kontext.Konto.KontoId, cancellationToken);
            switch (ergebnis.Fehler)
            {
                case GruppeFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Gruppe ist unbekannt.");
                case GruppeFehler.Privat:
                    return ProblemHelfer.Fehler(
                        http, 403, "privat", "Private Gruppe",
                        "Diese Gruppe ist privat. Die Mitglieder werden vom Ersteller aufgenommen.");
            }

            return Results.Json(
                new GruppeBeitrittAntwort(gruppeId, true),
                statusCode: ergebnis.Neu ? StatusCodes.Status201Created : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> VerlassenAsync(
        Guid gruppeId,
        HttpContext http,
        MysDb db,
        GruppeAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var fehler = await ablaeufe.VerlassenAsync(gruppeId, kontext.Konto.KontoId, cancellationToken);
            switch (fehler)
            {
                case GruppeFehler.NichtGefunden:
                case GruppeFehler.NichtMitglied:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Mitgliedschaft besteht nicht.");
                case GruppeFehler.ErstellerKannNichtAustreten:
                    return ProblemHelfer.Fehler(
                        http, 409, "konflikt", "Ersteller kann nicht austreten",
                        "Der Ersteller kann die Gruppe nicht verlassen. Loesche die Gruppe, wenn sie nicht mehr gebraucht wird.");
            }

            return Results.NoContent();
        });
    }

    private static async Task<IResult> MitgliederAsync(
        Guid gruppeId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var gruppe = await new GruppeRepository(db).LesenAsync(gruppeId);
            if (gruppe is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "nicht_gefunden", "Nicht gefunden",
                    "Die Gruppe ist unbekannt.");
            }

            var kontoId = await OptionaleKontoIdAsync(http, db);
            if (gruppe.Sichtbarkeit == GruppenRegeln.SichtbarkeitPrivat)
            {
                var mitglied = kontoId is Guid k && await new GruppeRepository(db).IstMitgliedAsync(gruppeId, k);
                if (!mitglied)
                {
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Gruppe ist unbekannt.");
                }
            }

            var mitglieder = await new GruppeRepository(db).MitgliederAsync(gruppeId);
            return Results.Json(new GruppeMitgliederAntwort(mitglieder), statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> AufnehmenAsync(
        Guid gruppeId,
        GruppeMitgliedAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        GruppeAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (anfrage?.KontoId is not Guid kontoId || kontoId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "kontoId fehlt oder ist ungueltig.");
            }

            var ergebnis = await ablaeufe.AufnehmenAsync(
                gruppeId, kontoId, kontext.Konto.KontoId, cancellationToken);
            switch (ergebnis.Fehler)
            {
                case GruppeFehler.NichtGefunden:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Gruppe ist unbekannt.");
                case GruppeFehler.NichtErlaubt:
                    return ProblemHelfer.Fehler(
                        http, 403, "nicht_erlaubt", "Nicht erlaubt",
                        "Nur der Ersteller oder ein Moderator darf Mitglieder aufnehmen.");
            }

            return Results.Json(
                new GruppeBeitrittAntwort(gruppeId, true),
                statusCode: ergebnis.Neu ? StatusCodes.Status201Created : StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> EntfernenAsync(
        Guid gruppeId,
        Guid kontoId,
        HttpContext http,
        MysDb db,
        GruppeAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var fehler = await ablaeufe.EntfernenAsync(
                gruppeId, kontoId, kontext.Konto.KontoId, cancellationToken);
            switch (fehler)
            {
                case GruppeFehler.NichtGefunden:
                case GruppeFehler.NichtMitglied:
                    return ProblemHelfer.Fehler(
                        http, 404, "nicht_gefunden", "Nicht gefunden",
                        "Die Mitgliedschaft besteht nicht.");
                case GruppeFehler.NichtErlaubt:
                    return ProblemHelfer.Fehler(
                        http, 403, "nicht_erlaubt", "Nicht erlaubt",
                        "Nur der Ersteller oder ein Moderator darf Mitglieder entfernen.");
                case GruppeFehler.ErstellerKannNichtAustreten:
                    return ProblemHelfer.Fehler(
                        http, 409, "konflikt", "Ersteller unentfernbar",
                        "Der Ersteller kann nicht entfernt werden.");
            }

            return Results.NoContent();
        });
    }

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
