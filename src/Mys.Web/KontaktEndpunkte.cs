using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Realtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record KontaktanfrageAnfrage(Guid? AnKontoId, Guid? BezugBeitragId, string? Hinweis);

public sealed record KontaktAntwort(
    Guid KontoId,
    string? Anzeigename,
    string? Ort,
    Guid? GespraechId,
    bool Schreibbar,
    bool GesperrtVonGegenueber);

public sealed record KontaktlisteAntwort(
    IReadOnlyList<KontaktAntwort> Kontakte,
    bool HatMehr);

public sealed record KontaktGespraechAntwort(Guid GespraechId);

public sealed record KontaktanfrageAntwort(Guid KontaktanfrageId);

public sealed record KontaktanfrageEintragAntwort(
    Guid KontaktanfrageId,
    Guid VonKontoId,
    Guid AnKontoId,
    Guid? BezugBeitragId,
    string Zustand,
    DateTimeOffset ErstelltAm,
    DateTimeOffset? BeantwortetAm,
    DateTimeOffset? BeendetAm,
    string? Hinweis,
    string? GegenueberAnzeigename);

public sealed record GespraechAntwort(
    Guid GespraechId,
    string Art,
    Guid? KontaktanfrageId,
    DateTimeOffset ErstelltAm,
    int LetzteSequenz,
    string? GegenueberAnzeigename,
    int Ungelesen,
    string? LetzteNachricht,
    DateTimeOffset? LetzteNachrichtAm,
    string? Titel);

public sealed record NachrichtSendenAnfrage(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("idempotenz_schluessel")] string? IdempotenzSchluessel);

public sealed record NachrichtBearbeitenAnfrage(string? Text);

public sealed record NachrichtSendenAntwort(Guid NachrichtId, int Sequenz);

public sealed record NachrichtAntwort(
    Guid NachrichtId,
    Guid GespraechId,
    Guid AbsenderKontoId,
    string? Text,
    DateTimeOffset GesendetAm,
    DateTimeOffset? BearbeitetAm,
    DateTimeOffset? GeloeschtAm,
    string Zustand,
    int Sequenz);

/// <summary>
/// HTTP-Endpunkte des privaten Kontaktwegs (M23, M26, M27; E-MYS-27, E-MYS-28).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf.
/// </summary>
public static class KontaktEndpunkte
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

        gruppe.MapPost("/kontaktanfragen", AnfragenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/kontaktanfragen/{id:guid}/annehmen", AnnehmenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/kontaktanfragen/{id:guid}/ablehnen", AblehnenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/kontaktanfragen/{id:guid}/zurueckziehen", ZurueckziehenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/kontaktanfragen", EigeneAnfragenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/kontakte", KontakteAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/kontakte/{kontoId:guid}/gespraech", KontaktGespraechOeffnenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/gespraeche", EigeneGespraecheAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/gespraeche/{id:guid}/gelesen", GelesenMarkierenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/gespraeche/{id:guid}/nachrichten", NachrichtSendenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPatch("/nachrichten/{id:guid}", NachrichtBearbeitenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/nachrichten/{id:guid}", NachrichtLoeschenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/gespraeche/{id:guid}/nachrichten", NachrichtenLesenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/gespraeche/{id:guid}/beenden", BeendenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnfragenAsync(
        KontaktanfrageAnfrage anfrage,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Kontakt anfragen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            Guid? anKontoId = anfrage.AnKontoId;
            if (anKontoId is null || anKontoId == Guid.Empty)
            {
                if (anfrage.BezugBeitragId is null || anfrage.BezugBeitragId == Guid.Empty)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Das Empfaenger-Konto fehlt.");
                }

                var beitrag = await new BeitragRepository(db).LesenAsync(anfrage.BezugBeitragId.Value);
                if (beitrag?.VerfasserKontoId is null)
                {
                    return ProblemHelfer.Fehler(
                        http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                        "Das Empfaenger-Konto besteht nicht.");
                }

                if (beitrag.VerfasserKontoId.Value == kontext.Konto.KontoId)
                {
                    return ProblemHelfer.Fehler(
                        http, 400, "eingabe", "Ungueltige Eingabe",
                        "Zu einem eigenen Beitrag ist keine Kontaktanfrage noetig.");
                }

                anKontoId = beitrag.VerfasserKontoId.Value;
            }

            var empfaenger = await new KontoRepository(db).LadenAsync(anKontoId.Value);
            if (empfaenger is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                    "Das Empfaenger-Konto besteht nicht.");
            }

            var ablaeufe = KontaktAblaeufeAus(db);
            var ergebnis = await ablaeufe.StellenAsync(
                kontext.Konto.KontoId, anKontoId.Value, anfrage.BezugBeitragId, null);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Json(
                    new KontaktanfrageAntwort(ergebnis.KontaktanfrageId!.Value),
                    statusCode: StatusCodes.Status201Created),
                KontaktAblaufStatus.Blockiert => ProblemHelfer.Fehler(
                    http, 403, "blockiert", "Blockiert",
                    "Zwischen den Konten besteht eine aktive Sperre oder eine erneute Anfrage ist gesperrt."),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                    "Das Empfaenger-Konto besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Kontaktanfrage konnte nicht angelegt werden.")
            };
        });
    }

    private static async Task<IResult> AnnehmenAsync(
        Guid id,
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
                    "Kontakt annehmen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db, verhaeltnisse).AnnehmenAsync(id, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Ok(new
                {
                    kontaktanfrageId = ergebnis.KontaktanfrageId,
                    gespraechId = ergebnis.GespraechId
                }),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "kontaktanfrage_nicht_gefunden", "Kontaktanfrage nicht gefunden",
                    "Die Kontaktanfrage besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur der Empfaenger kann eine offene Kontaktanfrage annehmen.")
            };
        });
    }

    private static async Task<IResult> AblehnenAsync(
        Guid id,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Kontakt ablehnen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db).AblehnenAsync(id, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Ok(new { kontaktanfrageId = ergebnis.KontaktanfrageId }),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "kontaktanfrage_nicht_gefunden", "Kontaktanfrage nicht gefunden",
                    "Die Kontaktanfrage besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur der Empfaenger kann eine offene Kontaktanfrage ablehnen.")
            };
        });
    }

    private static async Task<IResult> ZurueckziehenAsync(
        Guid id,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Kontakt zurueckziehen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db).ZurueckziehenAsync(id, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Ok(new { kontaktanfrageId = ergebnis.KontaktanfrageId }),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "kontaktanfrage_nicht_gefunden", "Kontaktanfrage nicht gefunden",
                    "Die Kontaktanfrage besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur der Absender kann eine offene Kontaktanfrage zurueckziehen.")
            };
        });
    }

    private static async Task<IResult> EigeneAnfragenAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Eigene Kontaktanfragen erfordern eine bestaetigte Ortszugehoerigkeit.");
            }

            var konten = new KontoRepository(db);
            var liste = await new KontaktanfrageRepository(db).EigeneOffeneAsync(kontext.Konto.KontoId);
            var antworten = new List<KontaktanfrageEintragAntwort>();
            foreach (var a in liste)
            {
                var andereId = a.VonKontoId == kontext.Konto.KontoId ? a.AnKontoId : a.VonKontoId;
                var andere = await konten.LadenAsync(andereId);
                antworten.Add(Mappe(a, andere?.Anzeigename));
            }

            return Results.Ok(antworten);
        });
    }

    private static async Task<IResult> KontakteAsync(
        int? limit,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Die Kontaktliste erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db).KontakteAsync(kontext.Konto.KontoId, limit);
            var antworten = ergebnis.Kontakte.Select(k => new KontaktAntwort(
                k.KontoId,
                k.Anzeigename,
                k.OrtName,
                k.GespraechId,
                !k.Gesperrt && !k.GesperrtVonGegenueber,
                k.GesperrtVonGegenueber)).ToList();
            return Results.Ok(new KontaktlisteAntwort(antworten, ergebnis.HatMehr));
        });
    }

    private static async Task<IResult> KontaktGespraechOeffnenAsync(
        Guid kontoId,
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
                    "Schreiben erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db, verhaeltnisse)
                .GespraechOeffnenAsync(kontext.Konto.KontoId, kontoId);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Ok(new KontaktGespraechAntwort(ergebnis.GespraechId!.Value)),
                KontaktAblaufStatus.Blockiert => ProblemHelfer.Fehler(
                    http, 403, "blockiert", "Blockiert",
                    "Zwischen den Konten besteht eine aktive Sperre. Schreiben ist nicht moeglich."),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "kontakt_nicht_gefunden", "Kontakt nicht gefunden",
                    "Zwischen den Konten besteht kein angenommener Kontakt."),
                _ => ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Das Gespraech konnte nicht geoeffnet werden.")
            };
        });
    }

    private static async Task<IResult> EigeneGespraecheAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Eigene Gespraeche erfordern eine bestaetigte Ortszugehoerigkeit.");
            }

            var konten = new KontoRepository(db);
            var anfragen = new KontaktanfrageRepository(db);
            var liste = await new GespraechRepository(db).EigeneAktiveAsync(kontext.Konto.KontoId);
            var antworten = new List<GespraechAntwort>();
            foreach (var g in liste)
            {
                string? gegenueber = null;
                if (g.KontaktanfrageId is not null)
                {
                    var anfrage = await anfragen.LesenAsync(g.KontaktanfrageId.Value);
                    if (anfrage is not null)
                    {
                        var andereId = anfrage.VonKontoId == kontext.Konto.KontoId
                            ? anfrage.AnKontoId
                            : anfrage.VonKontoId;
                        var andere = await konten.LadenAsync(andereId);
                        gegenueber = andere?.Anzeigename;
                    }
                }

                antworten.Add(new GespraechAntwort(
                    g.GespraechId, g.Art, g.KontaktanfrageId, g.ErstelltAm, g.LetzteSequenz, gegenueber,
                    g.Ungelesen, g.LetzteNachricht, g.LetzteNachrichtAm, g.Titel));
            }

            return Results.Ok(antworten);
        });
    }

    private static async Task<IResult> GelesenMarkierenAsync(
        Guid id,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Lesestand setzen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var gesetzt = await new GespraechRepository(db).GelesenMarkierenAsync(
                id, kontext.Konto.KontoId, DateTimeOffset.UtcNow, cancellationToken);
            if (!gesetzt)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht.");
            }

            return Results.NoContent();
        });
    }

    private static async Task<IResult> NachrichtSendenAsync(
        Guid id,
        NachrichtSendenAnfrage anfrage,
        HttpContext http,
        MysDb db,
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
                    "Nachricht senden erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (string.IsNullOrWhiteSpace(anfrage.Text)
                || string.IsNullOrWhiteSpace(anfrage.IdempotenzSchluessel))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Text und Idempotenzschluessel sind noetig.");
            }

            var gespraech = await new GespraechRepository(db).LesenAsync(id);
            if (gespraech is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht.");
            }

            var ergebnis = await NachrichtAblaeufeAus(db).SendenAsync(
                id, kontext.Konto.KontoId, anfrage.Text, anfrage.IdempotenzSchluessel);

            // Erst nach erfolgreicher Speicherung genau einmal hinweisen (E29, E-MYS-91).
            // Bei idempotenter Wiederholung (Neu == false) und bei Fehlschlag kein Hinweis.
            if (ergebnis.Status == NachrichtAblaufStatus.Erfolg && ergebnis.Neu)
            {
                var empfaengerId = await AndererTeilnehmerAsync(db, gespraech, kontext.Konto.KontoId);
                if (empfaengerId is not null)
                {
                    await hinweise.MeldeAsync("inbox", new[] { empfaengerId.Value });
                }
            }

            return ergebnis.Status switch
            {
                NachrichtAblaufStatus.Erfolg => Results.Json(
                    new NachrichtSendenAntwort(ergebnis.NachrichtId!.Value, ergebnis.Sequenz!.Value),
                    statusCode: StatusCodes.Status201Created),
                NachrichtAblaufStatus.Konflikt => ProblemHelfer.Fehler(
                    http, 409, "idempotenz_konflikt", "Idempotenz-Konflikt",
                    "Der Idempotenzschluessel wurde mit abweichendem Inhalt verwendet."),
                NachrichtAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur ein aktiver Teilnehmer kann in diesem Gespraech schreiben.")
            };
        });
    }

    private static async Task<IResult> NachrichtBearbeitenAsync(
        Guid id,
        NachrichtBearbeitenAnfrage anfrage,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Nachricht bearbeiten erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (string.IsNullOrWhiteSpace(anfrage.Text))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Text fehlt.");
            }

            var ergebnis = await NachrichtAblaeufeAus(db).BearbeitenAsync(
                id, kontext.Konto.KontoId, anfrage.Text);
            return ergebnis.Status switch
            {
                NachrichtAblaufStatus.Erfolg => Results.Ok(new { nachrichtId = id }),
                NachrichtAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "nachricht_nicht_gefunden", "Nachricht nicht gefunden",
                    "Die Nachricht besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur der Absender kann eine Nachricht bearbeiten.")
            };
        });
    }

    private static async Task<IResult> NachrichtLoeschenAsync(
        Guid id,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Nachricht loeschen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await NachrichtAblaeufeAus(db).LoeschenAsync(id, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                NachrichtAblaufStatus.Erfolg => Results.NoContent(),
                NachrichtAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "nachricht_nicht_gefunden", "Nachricht nicht gefunden",
                    "Die Nachricht besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur der Absender kann eine Nachricht loeschen.")
            };
        });
    }

    private static async Task<IResult> NachrichtenLesenAsync(
        Guid id,
        int? vorSequenz,
        int? nachSequenz,
        int? limit,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!KontoRegeln.DarfSchreiben(kontext.Konto.Zustand, kontext.Konto.OrtszugehoerigkeitStatus))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "nicht_bestaetigt", "Nicht bestaetigt",
                    "Nachrichten lesen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (await new GespraechRepository(db).LesenAsync(id) is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht.");
            }

            var grenze = Math.Clamp(limit ?? 100, 1, 200);
            var ablaeufe = NachrichtAblaeufeAus(db);
            var ergebnis = nachSequenz is not null
                ? await ablaeufe.NachholenAsync(id, kontext.Konto.KontoId, nachSequenz.Value, grenze)
                : await ablaeufe.VerlaufAsync(id, kontext.Konto.KontoId, vorSequenz, grenze);

            return ergebnis.Status switch
            {
                NachrichtAblaufStatus.Erfolg => Results.Ok(ergebnis.Nachrichten.Select(Mappe).ToList()),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur ein aktiver Teilnehmer kann dieses Gespraech lesen.")
            };
        });
    }

    private static async Task<IResult> BeendenAsync(
        Guid id,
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
                    "Gespraech beenden erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await KontaktAblaeufeAus(db, verhaeltnisse).BeendenAsync(id, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                KontaktAblaufStatus.Erfolg => Results.Ok(new { gespraechId = id }),
                KontaktAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur ein aktiver Teilnehmer kann dieses Gespraech beenden.")
            };
        });
    }

    private static async Task<Guid?> AndererTeilnehmerAsync(
        MysDb db, GespraechEintrag gespraech, Guid absenderKontoId)
    {
        if (gespraech.KontaktanfrageId is null)
        {
            return null;
        }

        var anfrage = await new KontaktanfrageRepository(db).LesenAsync(gespraech.KontaktanfrageId.Value);
        if (anfrage is null)
        {
            return null;
        }

        if (anfrage.VonKontoId == absenderKontoId)
        {
            return anfrage.AnKontoId;
        }

        if (anfrage.AnKontoId == absenderKontoId)
        {
            return anfrage.VonKontoId;
        }

        return null;
    }

    private static KontaktAblaeufe KontaktAblaeufeAus(MysDb db, RwiVerhaeltnisAblaeufe? verhaeltnisse = null) =>
        new(new KontaktanfrageRepository(db), new GespraechRepository(db), new SperreRepository(db),
            verhaeltnisse, new BeitragRepository(db));

    private static NachrichtAblaeufe NachrichtAblaeufeAus(MysDb db) =>
        new(new NachrichtRepository(db), new GespraechRepository(db));

    private static KontaktanfrageEintragAntwort Mappe(KontaktanfrageEintrag a, string? gegenueberAnzeigename) => new(
        a.KontaktanfrageId,
        a.VonKontoId,
        a.AnKontoId,
        a.BezugBeitragId,
        a.Zustand,
        a.ErstelltAm,
        a.BeantwortetAm,
        a.BeendetAm,
        a.Hinweis,
        gegenueberAnzeigename);

    private static NachrichtAntwort Mappe(NachrichtEintrag n) => new(
        n.NachrichtId,
        n.GespraechId,
        n.AbsenderKontoId,
        n.Text,
        n.GesendetAm,
        n.BearbeitetAm,
        n.GeloeschtAm,
        n.Zustand,
        n.Sequenz);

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
