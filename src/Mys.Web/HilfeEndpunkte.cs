using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record HilfegesuchAnfrage(string? Hinweis);

public sealed record StandAnfrage(string? Stand);

public sealed record HilfegesuchAntwort(
    Guid HilfegesuchId,
    Guid BeitragId,
    Guid SuchendeKontoId,
    string Stand,
    DateTimeOffset EroeffnetAm,
    DateTimeOffset StandGeaendertAm,
    DateTimeOffset? GeschlossenAm,
    DateTimeOffset? WiedereroeffnetAm,
    string? Hinweis);

public sealed record ZusageAntwort(Guid ZusageId);

public sealed record ZusageEintragAntwort(
    Guid ZusageId,
    Guid BeitragId,
    Guid KontoId,
    string Zustand,
    DateTimeOffset ZugesagtAm,
    DateTimeOffset? ZurueckgezogenAm,
    string? Anzeigename);

/// <summary>
/// HTTP-Endpunkte fuer Nachbarschaftshilfe (M34) und Zusagen (M32; E-MYS-31, E-MYS-32).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf.
/// </summary>
public static class HilfeEndpunkte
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

        gruppe.MapPost("/beitraege/{beitragId:guid}/hilfegesuch", EroeffnenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/hilfegesuche", OffeneListeAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPatch("/hilfegesuche/{hilfegesuchId:guid}", StandSetzenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/beitraege/{beitragId:guid}/zusagen", ZusagenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/beitraege/{beitragId:guid}/zusagen", ZusageZuruecknehmenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/beitraege/{beitragId:guid}/zusagen", ZusagelisteAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> EroeffnenAsync(
        Guid beitragId,
        HilfegesuchAnfrage? anfrage,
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
                    "Ein Hilfegesuch erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await HilfeAblaeufeAus(db).EroeffnenAsync(
                beitragId, kontext.Konto.KontoId, anfrage?.Hinweis);
            return ergebnis.Status switch
            {
                HilfeAblaufStatus.Erfolg => Results.Json(
                    new HilfegesuchAntwort(
                        ergebnis.HilfegesuchId!.Value,
                        beitragId,
                        kontext.Konto.KontoId,
                        HilfeRegeln.StandGesucht,
                        default,
                        default,
                        null,
                        null,
                        anfrage?.Hinweis),
                    statusCode: ergebnis.Neu
                        ? StatusCodes.Status201Created
                        : StatusCodes.Status200OK),
                HilfeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Der Beitrag besteht nicht."),
                HilfeAblaufStatus.Konflikt => ProblemHelfer.Fehler(
                    http, 409, "hilfegesuch_konflikt", "Hilfegesuch besteht bereits",
                    "Das Hilfegesuch konnte nicht eindeutig angelegt werden."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Ein Hilfegesuch ist nur aus einem eigenen, veroeffentlichten Beitrag moeglich.")
            };
        });
    }

    private static async Task<IResult> OffeneListeAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var liste = await new HilfegesuchRepository(db).OffeneListeAsync();
            return Results.Ok(liste.Select(Mappe).ToList());
        });
    }

    private static async Task<IResult> StandSetzenAsync(
        Guid hilfegesuchId,
        StandAnfrage anfrage,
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
                    "Den Stand zu setzen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (!HilfeRegeln.IstStand(anfrage.Stand))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Stand ist unbekannt.");
            }

            var repository = new HilfegesuchRepository(db);
            var vorhanden = await repository.LesenAsync(hilfegesuchId);
            if (vorhanden is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "hilfegesuch_nicht_gefunden", "Hilfegesuch nicht gefunden",
                    "Das Hilfegesuch besteht nicht.");
            }

            if (vorhanden.SuchendeKontoId != kontext.Konto.KontoId)
            {
                return ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur die suchende Person kann den Stand setzen.");
            }

            var ablaeufe = HilfeAblaeufeAus(db);
            var ziel = anfrage.Stand!;
            HilfeAblaufErgebnis ergebnis;
            if (ziel == HilfeRegeln.StandHilfeGefunden)
            {
                ergebnis = await ablaeufe.HilfeGefundenAsync(hilfegesuchId, kontext.Konto.KontoId);
            }
            else if (ziel == HilfeRegeln.StandErledigt)
            {
                ergebnis = await ablaeufe.ErledigenAsync(hilfegesuchId, kontext.Konto.KontoId);
            }
            else if (vorhanden.Stand == HilfeRegeln.StandErledigt)
            {
                ergebnis = await ablaeufe.WiedereroeffnenAsync(hilfegesuchId, kontext.Konto.KontoId);
            }
            else if (vorhanden.Stand == HilfeRegeln.StandHilfeGefunden)
            {
                ergebnis = await ablaeufe.RuecknahmeAsync(hilfegesuchId, kontext.Konto.KontoId);
            }
            else
            {
                // Bereits gesucht: idempotent, keine Aenderung.
                ergebnis = new HilfeAblaufErgebnis(HilfeAblaufStatus.Erfolg, hilfegesuchId);
            }

            return ergebnis.Status switch
            {
                HilfeAblaufStatus.Erfolg => Results.Ok(Mappe((await repository.LesenAsync(hilfegesuchId))!)),
                HilfeAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "hilfegesuch_nicht_gefunden", "Hilfegesuch nicht gefunden",
                    "Das Hilfegesuch besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 409, "stand_nicht_moeglich", "Stand nicht moeglich",
                    "Dieser Standsuebergang ist nicht zulaessig.")
            };
        });
    }

    private static async Task<IResult> ZusagenAsync(
        Guid beitragId,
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
                    "Zusagen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await ZusageAblaeufeAus(db).ZusagenAsync(
                beitragId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                ZusageAblaufStatus.Erfolg => Results.Json(
                    new ZusageAntwort(ergebnis.ZusageId!.Value),
                    statusCode: ergebnis.Neu
                        ? StatusCodes.Status201Created
                        : StatusCodes.Status200OK),
                _ => ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Der Beitrag besteht nicht.")
            };
        });
    }

    private static async Task<IResult> ZusageZuruecknehmenAsync(
        Guid beitragId,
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
                    "Die Ruecknahme erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await ZusageAblaeufeAus(db).ZuruecknehmenAsync(
                beitragId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                ZusageAblaufStatus.Erfolg => Results.NoContent(),
                _ => ProblemHelfer.Fehler(
                    http, 404, "zusage_nicht_gefunden", "Zusage nicht gefunden",
                    "Es besteht keine Zusage zu diesem Beitrag.")
            };
        });
    }

    private static async Task<IResult> ZusagelisteAsync(
        Guid beitragId,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await ZusageAblaeufeAus(db).ZusagelisteAsync(
                beitragId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                ZusageAblaufStatus.Erfolg => Results.Ok(
                    ergebnis.Zusagen.Select(Mappe).ToList()),
                ZusageAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Der Beitrag besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Die Zusageliste ist nur fuer die Organisation sichtbar.")
            };
        });
    }

    private static HilfeAblaeufe HilfeAblaeufeAus(MysDb db) =>
        new(new HilfegesuchRepository(db), new BeitragRepository(db));

    private static ZusageAblaeufe ZusageAblaeufeAus(MysDb db) =>
        new(new ZusageRepository(db), new BeitragRepository(db), new KontoRepository(db));

    private static HilfegesuchAntwort Mappe(HilfegesuchEintrag h) => new(
        h.HilfegesuchId,
        h.BeitragId,
        h.SuchendeKontoId,
        h.Stand,
        h.EroeffnetAm,
        h.StandGeaendertAm,
        h.GeschlossenAm,
        h.WiedereroeffnetAm,
        h.Hinweis);

    private static ZusageEintragAntwort Mappe(ZusageListenEintrag e) => new(
        e.Zusage.ZusageId,
        e.Zusage.BeitragId,
        e.Zusage.KontoId,
        e.Zusage.Zustand,
        e.Zusage.ZugesagtAm,
        e.Zusage.ZurueckgezogenAm,
        e.Anzeigename);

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
