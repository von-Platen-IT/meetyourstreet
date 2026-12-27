using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Realtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record TerminwahlVorschlaegeAnfrage(
    [property: JsonPropertyName("vorschlaege")] IReadOnlyList<TerminwahlVorschlagAnfrage>? Vorschlaege);

public sealed record TerminwahlVorschlagAnfrage(
    [property: JsonPropertyName("beginn_am")] DateTimeOffset? BeginnAm,
    [property: JsonPropertyName("ende_am")] DateTimeOffset? EndeAm,
    [property: JsonPropertyName("zeitzone")] string? Zeitzone);

public sealed record TerminwahlStimmeAnfrage(
    [property: JsonPropertyName("stimme")] string? Stimme);

public sealed record TerminwahlBestaetigenAnfrage(
    [property: JsonPropertyName("gewaehlter_vorschlag_id")] Guid? GewaehlterVorschlagId);

public sealed record TerminwahlAntwort(
    [property: JsonPropertyName("terminwahl_id")] Guid TerminwahlId);

public sealed record TerminwahlZustandAntwort(
    [property: JsonPropertyName("terminwahl_id")] Guid TerminwahlId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("bestaetigt_am")] DateTimeOffset? BestaetigtAm,
    [property: JsonPropertyName("gewaehlter_vorschlag_id")] Guid? GewaehlterVorschlagId);

public sealed record TerminwahlLesenAntwort(
    [property: JsonPropertyName("terminwahl_id")] Guid TerminwahlId,
    [property: JsonPropertyName("initiative_id")] Guid InitiativeId,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("erstellt_am")] DateTimeOffset ErstelltAm,
    [property: JsonPropertyName("bestaetigt_am")] DateTimeOffset? BestaetigtAm,
    [property: JsonPropertyName("gewaehlter_vorschlag_id")] Guid? GewaehlterVorschlagId,
    [property: JsonPropertyName("vorschlaege")] IReadOnlyList<TerminwahlVorschlagAntwort> Vorschlaege,
    [property: JsonPropertyName("summen")] IReadOnlyList<TerminwahlSummeAntwort> Summen);

public sealed record TerminwahlVorschlagAntwort(
    [property: JsonPropertyName("vorschlag_id")] Guid VorschlagId,
    [property: JsonPropertyName("beginn_am")] DateTimeOffset BeginnAm,
    [property: JsonPropertyName("ende_am")] DateTimeOffset EndeAm,
    [property: JsonPropertyName("zeitzone")] string Zeitzone);

public sealed record TerminwahlSummeAntwort(
    [property: JsonPropertyName("vorschlag_id")] Guid VorschlagId,
    [property: JsonPropertyName("ja")] int Ja,
    [property: JsonPropertyName("nein")] int Nein);

public sealed record TerminwahlFreigebenAnfrage(
    [property: JsonPropertyName("vorschau_bestaetigt_am")] DateTimeOffset? VorschauBestaetigtAm,
    [property: JsonPropertyName("titel")] string? Titel,
    [property: JsonPropertyName("beschreibung")] string? Beschreibung);

public sealed record TerminwahlFreigabeAntwort(
    [property: JsonPropertyName("terminwahl_id")] Guid TerminwahlId,
    [property: JsonPropertyName("termin_id")] Guid TerminId,
    [property: JsonPropertyName("neu")] bool Neu);

/// <summary>
/// HTTP-Endpunkte fuer die interne Terminwahl (M36; A10; E-MYS-46, E-MYS-47).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf, keine Veroeffentlichung.
/// </summary>
public static class TerminwahlEndpunkte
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

        gruppe.MapPost("/initiativen/{initiativeId:guid}/terminwahl/vorschlaege", VorschlaegeAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPut("/terminwahl/{terminwahlId:guid}/stimmen/{vorschlagId:guid}", StimmeAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/terminwahl/{terminwahlId:guid}/bestaetigen", BestaetigenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/terminwahl/{terminwahlId:guid}/verwerfen", VerwerfenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/terminwahl/{terminwahlId:guid}/freigeben", FreigebenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/terminwahl/{terminwahlId:guid}", LesenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> VorschlaegeAsync(
        Guid initiativeId,
        TerminwahlVorschlaegeAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var vorschlaege = (anfrage?.Vorschlaege ?? Array.Empty<TerminwahlVorschlagAnfrage>())
                .Select(v => v is null
                    ? (default(DateTimeOffset), default(DateTimeOffset), string.Empty)
                    : (v.BeginnAm ?? default, v.EndeAm ?? default, v.Zeitzone ?? string.Empty))
                .ToList();

            var ergebnis = await TerminwahlAblaeufeAus(db).VorschlaegeAnlegenAsync(
                initiativeId, kontext.Konto.KontoId, vorschlaege);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            return Results.Ok(new TerminwahlAntwort(ergebnis.TerminwahlId!.Value));
        });
    }

    private static async Task<IResult> StimmeAsync(
        Guid terminwahlId,
        Guid vorschlagId,
        TerminwahlStimmeAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        EchtzeitHinweise hinweise,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminwahlAblaeufeAus(db).StimmeSetzenAsync(
                terminwahlId, kontext.Konto.KontoId, vorschlagId, anfrage?.Stimme);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            // Erst nach erfolgreicher Stimmabgabe die aktiven Mitglieder der Initiative
            // hinweisen (E-MYS-93, Bereich poll ist gruppenintern).
            var wahl = await new TerminwahlRepository(db).WahlLesenAsync(terminwahlId);
            if (wahl is not null)
            {
                var mitglieder = await new InitiativeRepository(db, new GespraechRepository(db))
                    .MitgliederAsync(wahl.InitiativeId);
                await hinweise.MeldeAsync("poll", mitglieder.Select(m => m.KontoId));
            }

            return Results.Ok(new TerminwahlAntwort(ergebnis.TerminwahlId!.Value));
        });
    }

    private static async Task<IResult> BestaetigenAsync(
        Guid terminwahlId,
        TerminwahlBestaetigenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminwahlAblaeufeAus(db).BestaetigenAsync(
                terminwahlId, kontext.Konto.KontoId, anfrage?.GewaehlterVorschlagId ?? Guid.Empty);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            var wahl = await new TerminwahlRepository(db).WahlLesenAsync(terminwahlId);
            return Results.Ok(new TerminwahlZustandAntwort(
                terminwahlId,
                wahl?.Zustand ?? TerminwahlRegeln.ZustandBestaetigt,
                wahl?.BestaetigtAm,
                wahl?.GewaehlterVorschlagId ?? ergebnis.VorschlagId));
        });
    }

    private static async Task<IResult> VerwerfenAsync(
        Guid terminwahlId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminwahlAblaeufeAus(db).VerwerfenAsync(
                terminwahlId, kontext.Konto.KontoId);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            var wahl = await new TerminwahlRepository(db).WahlLesenAsync(terminwahlId);
            return Results.Ok(new TerminwahlZustandAntwort(
                terminwahlId,
                wahl?.Zustand ?? TerminwahlRegeln.ZustandVerworfen,
                wahl?.BestaetigtAm,
                wahl?.GewaehlterVorschlagId));
        });
    }

    private static async Task<IResult> FreigebenAsync(
        Guid terminwahlId,
        TerminwahlFreigebenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        EchtzeitHinweise hinweise,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await FreigabeAblaeufeAus(db, beitragAblaeufe).FreigebenAsync(
                terminwahlId,
                kontext.Konto.KontoId,
                kontext.Konto.OrtId ?? Guid.Empty,
                anfrage?.Titel,
                anfrage?.Beschreibung,
                anfrage?.VorschauBestaetigtAm);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            var terminId = ergebnis.TerminId!.Value;

            // Erst nach erfolgreicher Freigabe genau einmal hinweisen (E-MYS-93).
            if (ergebnis.Neu)
            {
                await hinweise.MeldeAnOrtAsync("calendar", kontext.Konto.OrtId ?? Guid.Empty);
            }

            var antwort = new TerminwahlFreigabeAntwort(terminwahlId, terminId, ergebnis.Neu);
            return ergebnis.Neu
                ? Results.Created($"{Basis}/termine/{terminId}", antwort)
                : Results.Ok(antwort);
        });
    }

    private static async Task<IResult> LesenAsync(
        Guid terminwahlId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await TerminwahlAblaeufeAus(db).LesenAsync(
                terminwahlId, kontext.Konto.KontoId);
            if (ergebnis.Fehler is not null)
            {
                return FehlerAus(http, ergebnis.Fehler);
            }

            var wahl = ergebnis.Wahl!;
            return Results.Ok(new TerminwahlLesenAntwort(
                wahl.TerminwahlId,
                wahl.InitiativeId,
                wahl.Zustand,
                wahl.ErstelltAm,
                wahl.BestaetigtAm,
                wahl.GewaehlterVorschlagId,
                ergebnis.Vorschlaege.Select(v => new TerminwahlVorschlagAntwort(
                    v.VorschlagId, v.BeginnAm, v.EndeAm, v.Zeitzone)).ToList(),
                ergebnis.Summen.Select(s => new TerminwahlSummeAntwort(
                    s.VorschlagId, s.Ja, s.Nein)).ToList()));
        });
    }

    private static IResult FehlerAus(HttpContext http, TerminwahlAblaufFehler? fehler) => fehler switch
    {
        TerminwahlAblaufFehler.Eingabe => ProblemHelfer.Fehler(
            http, 400, "eingabe", "Ungueltige Eingabe",
            "Die Eingabe ist ungueltig."),
        TerminwahlAblaufFehler.NichtGefunden => ProblemHelfer.Fehler(
            http, 404, "terminwahl_nicht_gefunden", "Terminwahl nicht gefunden",
            "Die Terminwahl besteht nicht."),
        TerminwahlAblaufFehler.Verboten => ProblemHelfer.Fehler(
            http, 403, "kein_recht", "Kein Recht",
            "Fuer diesen Vorgang fehlt das Recht."),
        TerminwahlAblaufFehler.Konflikt => ProblemHelfer.Fehler(
            http, 409, "terminwahl_konflikt", "Terminwahl Konflikt",
            "Der Vorgang ist im aktuellen Zustand nicht moeglich."),
        TerminwahlAblaufFehler.Ausfall => ProblemHelfer.Fehler(
            http, 503, "dienst_nicht_verfuegbar", "Dienst nicht verfuegbar",
            "Der oeffentliche Termin konnte nicht angelegt werden."),
        _ => ProblemHelfer.Fehler(
            http, 400, "eingabe", "Ungueltige Eingabe",
            "Die Eingabe ist ungueltig.")
    };

    private static TerminwahlAblaeufe TerminwahlAblaeufeAus(MysDb db) =>
        new(new TerminwahlRepository(db), new InitiativeRepository(db, new GespraechRepository(db)));

    private static TerminwahlFreigabeAblaeufe FreigabeAblaeufeAus(MysDb db, BeitragAblaeufe beitragAblaeufe) =>
        new(new TerminwahlRepository(db), new InitiativeRepository(db, new GespraechRepository(db)),
            new TerminAblaeufe(db, beitragAblaeufe, new TerminRepository(db)));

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
