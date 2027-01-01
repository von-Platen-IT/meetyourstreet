using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record InitiativeGruendenAnfrage(
    [property: JsonPropertyName("ursprung_beitrag_id")] Guid? UrsprungBeitragId,
    [property: JsonPropertyName("titel")] string? Titel,
    [property: JsonPropertyName("ziel")] string? Ziel);

public sealed record InitiativeAbschliessenAnfrage(
    [property: JsonPropertyName("ergebnis_beitrag_id")] Guid? ErgebnisBeitragId);

public sealed record InitiativeAntwort(Guid InitiativeId);

public sealed record InitiativeErgebnisAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("vorschau_bestaetigt_am")] DateTimeOffset? VorschauBestaetigtAm,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record InitiativeErgebnisAntwort(
    [property: JsonPropertyName("initiative_id")] Guid InitiativeId,
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("neu")] bool Neu);

public sealed record InitiativeZustandAntwort(
    Guid InitiativeId,
    string Zustand,
    DateTimeOffset? AbgeschlossenAm);

public sealed record InitiativeLesenAntwort(
    [property: JsonPropertyName("initiative_id")] Guid InitiativeId,
    [property: JsonPropertyName("titel")] string Titel,
    [property: JsonPropertyName("ziel")] string Ziel,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("ursprung_beitrag_id")] Guid UrsprungBeitragId,
    [property: JsonPropertyName("ergebnis_beitrag_id")] Guid? ErgebnisBeitragId,
    [property: JsonPropertyName("erstellt_am")] DateTimeOffset ErstelltAm,
    [property: JsonPropertyName("abgeschlossen_am")] DateTimeOffset? AbgeschlossenAm,
    [property: JsonPropertyName("geschlossen_am")] DateTimeOffset? GeschlossenAm,
    [property: JsonPropertyName("mitglied")] bool Mitglied,
    [property: JsonPropertyName("leitung")] bool Leitung,
    [property: JsonPropertyName("terminwahl_id")] Guid? TerminwahlId);

/// <summary>
/// HTTP-Endpunkte fuer Initiative und Mitgliedschaft (M33, M37; E-MYS-35).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf, keine Mitgliederliste nach aussen.
/// </summary>
public static class InitiativeEndpunkte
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

        gruppe.MapGet("/initiativen/{initiativeId:guid}", LesenAsync);
        gruppe.MapPost("/initiativen", GruendenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/initiativen/{initiativeId:guid}/mitglieder", BeitretenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/initiativen/{initiativeId:guid}/mitglieder/{kontoId:guid}", AustretenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/initiativen/{initiativeId:guid}/abschliessen", AbschliessenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/initiativen/{initiativeId:guid}/weiterfuehren", WeiterfuehrenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/initiativen/{initiativeId:guid}/ergebnis", ErgebnisAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> LesenAsync(
        Guid initiativeId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var repository = new InitiativeRepository(db, new GespraechRepository(db));
            var initiative = await repository.LesenAsync(initiativeId);
            if (initiative is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
                    "Die Initiative besteht nicht.");
            }

            var mitglied = false;
            var leitung = false;
            var kontoId = await OptionaleKontoIdAsync(http, db);
            if (kontoId is Guid id)
            {
                var eintrag = await repository.AktivesMitgliedAsync(initiativeId, id);
                if (eintrag is not null)
                {
                    mitglied = true;
                    leitung = InitiativeRegeln.LeitungGueltig(eintrag.Rolle, eintrag.GueltigBis);
                }
            }

            Guid? terminwahlId = null;
            if (mitglied || leitung)
            {
                var wahl = await new TerminwahlRepository(db).WahlZurInitiativeAsync(initiativeId);
                if (wahl is not null && wahl.Zustand != TerminwahlRegeln.ZustandVerworfen)
                {
                    terminwahlId = wahl.TerminwahlId;
                }
            }

            return Results.Json(
                new InitiativeLesenAntwort(
                    initiative.InitiativeId,
                    initiative.Titel,
                    initiative.Ziel,
                    initiative.Zustand,
                    initiative.UrsprungBeitragId,
                    initiative.ErgebnisBeitragId,
                    initiative.ErstelltAm,
                    initiative.AbgeschlossenAm,
                    initiative.GeschlossenAm,
                    mitglied,
                    leitung,
                    terminwahlId),
                statusCode: StatusCodes.Status200OK);
        });
    }

    private static async Task<IResult> GruendenAsync(
        InitiativeGruendenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        RwiVerhaeltnisAblaeufe verhaeltnisse,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (anfrage?.UrsprungBeitragId is null || anfrage.UrsprungBeitragId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "ursprung_beitrag_id ist Pflicht.");
            }

            var ergebnis = await InitiativeAblaeufeAus(db, verhaeltnisse).GruendenAsync(
                anfrage.UrsprungBeitragId.Value,
                kontext.Konto.KontoId,
                anfrage.Titel,
                anfrage.Ziel);
            return ergebnis.Status switch
            {
                InitiativeAblaufStatus.Erfolg => Results.Json(
                    new InitiativeAntwort(ergebnis.InitiativeId!.Value),
                    statusCode: ergebnis.Neu
                        ? StatusCodes.Status201Created
                        : StatusCodes.Status200OK),
                InitiativeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Der Beitrag besteht nicht."),
                InitiativeAblaufStatus.Konflikt => ProblemHelfer.Fehler(
                    http, 409, "initiative_konflikt", "Initiative besteht bereits",
                    "Die Initiative konnte nicht eindeutig angelegt werden."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Eine Initiative ist nur aus einem eigenen, veroeffentlichten Beitrag moeglich.")
            };
        });
    }

    private static async Task<IResult> BeitretenAsync(
        Guid initiativeId,
        HttpContext http,
        MysDb db,
        RwiVerhaeltnisAblaeufe verhaeltnisse,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Beitreten erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await InitiativeAblaeufeAus(db, verhaeltnisse).BeitretenAsync(
                initiativeId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                InitiativeAblaufStatus.Erfolg => Results.Json(
                    new InitiativeAntwort(initiativeId),
                    statusCode: ergebnis.Neu
                        ? StatusCodes.Status201Created
                        : StatusCodes.Status200OK),
                InitiativeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
                    "Die Initiative besteht nicht."),
                InitiativeAblaufStatus.Konflikt => ProblemHelfer.Fehler(
                    http, 409, "beitritt_konflikt", "Beitritt nicht moeglich",
                    "Der Beitritt konnte nicht eindeutig gespeichert werden."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "beitritt_nicht_moeglich", "Beitritt nicht moeglich",
                    "Die Initiative nimmt keine neuen Mitglieder an.")
            };
        });
    }

    private static async Task<IResult> AustretenAsync(
        Guid initiativeId,
        Guid kontoId,
        HttpContext http,
        MysDb db,
        RwiVerhaeltnisAblaeufe verhaeltnisse,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (kontoId != kontext.Konto.KontoId)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur die eigene Mitgliedschaft kann beendet werden.");
            }

            var ergebnis = await InitiativeAblaeufeAus(db, verhaeltnisse).AustretenAsync(
                initiativeId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                InitiativeAblaufStatus.Erfolg => Results.NoContent(),
                InitiativeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
                    "Die Initiative besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Der Austritt ist nicht moeglich.")
            };
        });
    }

    private static async Task<IResult> AbschliessenAsync(
        Guid initiativeId,
        InitiativeAbschliessenAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await InitiativeAblaeufeAus(db).AbschliessenAsync(
                initiativeId, kontext.Konto.KontoId, anfrage?.ErgebnisBeitragId);
            return ergebnis.Status switch
            {
                InitiativeAblaufStatus.Erfolg => Results.Ok(
                    await ZustandAntwortAsync(db, initiativeId)),
                InitiativeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
                    "Die Initiative besteht nicht."),
                InitiativeAblaufStatus.Konflikt => ProblemHelfer.Fehler(
                    http, 409, "abschluss_konflikt", "Abschluss nicht moeglich",
                    "Der Abschluss konnte nicht eindeutig gespeichert werden."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur die Leitung kann abschliessen; ein Ergebnisbeitrag muss ein eigener, veroeffentlichter Beitrag sein.")
            };
        });
    }

    private static async Task<IResult> WeiterfuehrenAsync(
        Guid initiativeId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await InitiativeAblaeufeAus(db).WeiterfuehrenAsync(
                initiativeId, kontext.Konto.KontoId);
            if (ergebnis.Status == InitiativeAblaufStatus.Erfolg)
            {
                return Results.Ok(await ZustandAntwortAsync(db, initiativeId));
            }

            if (ergebnis.Status == InitiativeAblaufStatus.NichtGefunden)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
                    "Die Initiative besteht nicht.");
            }

            if (ergebnis.Status == InitiativeAblaufStatus.Konflikt)
            {
                return ProblemHelfer.Fehler(
                    http, 409, "weiterfuehren_konflikt", "Weiterfuehren nicht moeglich",
                    "Das Weiterfuehren konnte nicht eindeutig gespeichert werden.");
            }

            // Abgewiesen: falscher Zustand -> 409, sonst fehlende Leitung -> 403.
            var initiative = await new InitiativeRepository(db, new GespraechRepository(db))
                .LesenAsync(initiativeId);
            if (initiative is not null && initiative.Zustand != InitiativeRegeln.ZustandAbgeschlossen)
            {
                return ProblemHelfer.Fehler(
                    http, 409, "zustand_nicht_moeglich", "Zustand nicht moeglich",
                    "Weiterfuehren ist nur aus dem Zustand abgeschlossen moeglich.");
            }

            return ProblemHelfer.Fehler(
                http, 403, "kein_recht", "Kein Recht",
                "Nur die Leitung kann die Initiative weiterfuehren.");
        });
    }

    private static async Task<IResult> ErgebnisAsync(
        Guid initiativeId,
        InitiativeErgebnisAnfrage? anfrage,
        HttpContext http,
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await ErgebnisAblaeufeAus(db, beitragAblaeufe).ErgebnisVeroeffentlichenAsync(
                initiativeId,
                kontext.Konto.KontoId,
                anfrage?.Text,
                anfrage?.VorschauBestaetigtAm,
                anfrage?.IdempotenzSchluessel,
                cancellationToken);
            if (ergebnis.Fehler is not null)
            {
                return ErgebnisFehlerAus(http, ergebnis.Fehler);
            }

            var beitragId = ergebnis.BeitragId!.Value;
            var antwort = new InitiativeErgebnisAntwort(initiativeId, beitragId, ergebnis.Neu);
            return ergebnis.Neu
                ? Results.Created($"{Basis}/beitraege/{beitragId}", antwort)
                : Results.Ok(antwort);
        });
    }

    private static IResult ErgebnisFehlerAus(HttpContext http, InitiativeErgebnisFehler? fehler) => fehler switch
    {
        InitiativeErgebnisFehler.Eingabe => ProblemHelfer.Fehler(
            http, 400, "eingabe", "Ungueltige Eingabe",
            "Die Eingabe ist ungueltig."),
        InitiativeErgebnisFehler.NichtGefunden => ProblemHelfer.Fehler(
            http, 404, "initiative_nicht_gefunden", "Initiative nicht gefunden",
            "Die Initiative besteht nicht."),
        InitiativeErgebnisFehler.Verboten => ProblemHelfer.Fehler(
            http, 403, "kein_recht", "Kein Recht",
            "Nur die Leitung kann das Ergebnis veroeffentlichen."),
        InitiativeErgebnisFehler.Konflikt => ProblemHelfer.Fehler(
            http, 409, "ergebnis_konflikt", "Ergebnis Konflikt",
            "Der Vorgang ist im aktuellen Zustand nicht moeglich."),
        InitiativeErgebnisFehler.Ausfall => ProblemHelfer.Fehler(
            http, 503, "dienst_nicht_verfuegbar", "Dienst nicht verfuegbar",
            "Der oeffentliche Ergebnisbeitrag konnte nicht angelegt werden."),
        _ => ProblemHelfer.Fehler(
            http, 400, "eingabe", "Ungueltige Eingabe",
            "Die Eingabe ist ungueltig.")
    };

    private static InitiativeErgebnisAblaeufe ErgebnisAblaeufeAus(
        MysDb db, BeitragAblaeufe beitragAblaeufe) =>
        new(new InitiativeRepository(db, new GespraechRepository(db)),
            new BeitragRepository(db), beitragAblaeufe);

    private static async Task<InitiativeZustandAntwort> ZustandAntwortAsync(MysDb db, Guid initiativeId)
    {
        var initiative = await new InitiativeRepository(db, new GespraechRepository(db))
            .LesenAsync(initiativeId);
        return new InitiativeZustandAntwort(
            initiativeId,
            initiative?.Zustand ?? InitiativeRegeln.ZustandAktiv,
            initiative?.AbgeschlossenAm);
    }

    private static InitiativeAblaeufe InitiativeAblaeufeAus(
        MysDb db, RwiVerhaeltnisAblaeufe? verhaeltnisse = null)
    {
        var gespraeche = new GespraechRepository(db);
        return new InitiativeAblaeufe(
            new InitiativeRepository(db, gespraeche),
            new BeitragRepository(db),
            gespraeche,
            verhaeltnisse);
    }

    /// <summary>
    /// Liest die optionale Sitzung fuer den oeffentlichen Lese-Endpunkt (E-MYS-81). Eine fehlende
    /// oder ungueltige Sitzung gilt als Gast (<c>null</c>).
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
