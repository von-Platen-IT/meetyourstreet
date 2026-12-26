using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record KontaktanfrageAnfrage(Guid? AnKontoId, Guid? BezugBeitragId, string? Hinweis);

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
    string? Hinweis);

public sealed record GespraechAntwort(
    Guid GespraechId,
    string Art,
    Guid? KontaktanfrageId,
    DateTimeOffset ErstelltAm,
    int LetzteSequenz);

public sealed record NachrichtSendenAnfrage(string? Text, string? IdempotenzSchluessel);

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
        gruppe.MapGet("/gespraeche", EigeneGespraecheAsync)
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

            if (anfrage.AnKontoId is null || anfrage.AnKontoId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Das Empfaenger-Konto fehlt.");
            }

            var empfaenger = await new KontoRepository(db).LadenAsync(anfrage.AnKontoId.Value);
            if (empfaenger is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                    "Das Empfaenger-Konto besteht nicht.");
            }

            var ablaeufe = KontaktAblaeufeAus(db);
            var ergebnis = await ablaeufe.StellenAsync(
                kontext.Konto.KontoId, anfrage.AnKontoId.Value, anfrage.BezugBeitragId, anfrage.Hinweis);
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

            var ergebnis = await KontaktAblaeufeAus(db).AnnehmenAsync(id, kontext.Konto.KontoId);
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

            var liste = await new KontaktanfrageRepository(db).EigeneOffeneAsync(kontext.Konto.KontoId);
            return Results.Ok(liste.Select(Mappe).ToList());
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

            var liste = await new GespraechRepository(db).EigeneAktiveAsync(kontext.Konto.KontoId);
            return Results.Ok(liste.Select(g => new GespraechAntwort(
                g.GespraechId, g.Art, g.KontaktanfrageId, g.ErstelltAm, g.LetzteSequenz)).ToList());
        });
    }

    private static async Task<IResult> NachrichtSendenAsync(
        Guid id,
        NachrichtSendenAnfrage anfrage,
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
                    "Nachricht senden erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (string.IsNullOrWhiteSpace(anfrage.Text)
                || string.IsNullOrWhiteSpace(anfrage.IdempotenzSchluessel))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Text und Idempotenzschluessel sind noetig.");
            }

            if (await new GespraechRepository(db).LesenAsync(id) is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "gespraech_nicht_gefunden", "Gespraech nicht gefunden",
                    "Das Gespraech besteht nicht.");
            }

            var ergebnis = await NachrichtAblaeufeAus(db).SendenAsync(
                id, kontext.Konto.KontoId, anfrage.Text, anfrage.IdempotenzSchluessel);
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

            var ergebnis = await KontaktAblaeufeAus(db).BeendenAsync(id, kontext.Konto.KontoId);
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

    private static KontaktAblaeufe KontaktAblaeufeAus(MysDb db) =>
        new(new KontaktanfrageRepository(db), new GespraechRepository(db), new SperreRepository(db));

    private static NachrichtAblaeufe NachrichtAblaeufeAus(MysDb db) =>
        new(new NachrichtRepository(db), new GespraechRepository(db));

    private static KontaktanfrageEintragAntwort Mappe(KontaktanfrageEintrag a) => new(
        a.KontaktanfrageId,
        a.VonKontoId,
        a.AnKontoId,
        a.BezugBeitragId,
        a.Zustand,
        a.ErstelltAm,
        a.BeantwortetAm,
        a.BeendetAm,
        a.Hinweis);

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
