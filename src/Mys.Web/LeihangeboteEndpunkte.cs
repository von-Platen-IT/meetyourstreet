using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record LeihangebotAnfrage(string? Art, string? Gegenstand);

public sealed record LeihangebotAntwort(
    Guid LeihangebotId,
    Guid BeitragId,
    string Art,
    string Gegenstand,
    DateTimeOffset AngebotenAm,
    string Anzeigename);

/// <summary>
/// HTTP-Endpunkte fuer Faehigkeiten und Leihangebote (M40; E-MYS-175).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// Kein SignalR, kein RWI-Aufruf.
/// </summary>
public static class LeihangeboteEndpunkte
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

        gruppe.MapPost("/beitraege/{beitragId:guid}/leihangebot", AnlegenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/leihangebote/{leihangebotId:guid}", ZurueckziehenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/leihangebote", OffeneListeAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> AnlegenAsync(
        Guid beitragId,
        LeihangebotAnfrage? anfrage,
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
                    "Ein Leihangebot erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (!LeihangebotAblaeufe.IstArt(anfrage?.Art))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Art ist unbekannt.");
            }

            if (!LeihangebotAblaeufe.IstGegenstandGueltig(anfrage?.Gegenstand))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Gegenstand muss 3 bis 80 Zeichen haben.");
            }

            var ergebnis = await LeihangebotAblaeufeAus(db).AnlegenAsync(
                beitragId, kontext.Konto.KontoId, anfrage!.Art, anfrage.Gegenstand);
            return ergebnis.Status switch
            {
                LeihangebotAblaufStatus.Erfolg => Results.Json(
                    await MappeAsync(db, (await new LeihangebotRepository(db).LesenAsync(
                        ergebnis.LeihangebotId!.Value))!),
                    statusCode: ergebnis.Neu
                        ? StatusCodes.Status201Created
                        : StatusCodes.Status200OK),
                LeihangebotAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Der Beitrag besteht nicht."),
                LeihangebotAblaufStatus.Ungueltig => ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Art ist unbekannt oder der Gegenstand hat nicht 3 bis 80 Zeichen."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Ein Leihangebot ist nur aus einem eigenen, veroeffentlichten Beitrag moeglich.")
            };
        });
    }

    private static async Task<IResult> ZurueckziehenAsync(
        Guid leihangebotId,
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
                    "Das Zurueckziehen erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var ergebnis = await LeihangebotAblaeufeAus(db).ZurueckziehenAsync(
                leihangebotId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                LeihangebotAblaufStatus.Erfolg => Results.NoContent(),
                LeihangebotAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "leihangebot_nicht_gefunden", "Leihangebot nicht gefunden",
                    "Das Leihangebot besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur die anbietende Person kann das Angebot zurueckziehen.")
            };
        });
    }

    private static async Task<IResult> OffeneListeAsync(
        string? art,
        Guid? ort,
        string? suche,
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);

            string? artFilter = string.IsNullOrEmpty(art) ? null : art;
            if (artFilter is not null && !LeihangebotAblaeufe.IstArt(artFilter))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Art ist unbekannt.");
            }

            string? sucheFilter = string.IsNullOrWhiteSpace(suche) ? null : suche.Trim();
            if (sucheFilter is not null && sucheFilter.Length > 80)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Suche darf hoechstens 80 Zeichen haben.");
            }

            var liste = await new LeihangebotRepository(db).OffeneListeAsync(
                artFilter, ort, sucheFilter, kontext.Konto.KontoId);
            return Results.Ok(liste.Select(Mappe).ToList());
        });
    }

    private static LeihangebotAblaeufe LeihangebotAblaeufeAus(MysDb db) =>
        new(new LeihangebotRepository(db), new BeitragRepository(db));

    private static async Task<LeihangebotAntwort> MappeAsync(MysDb db, LeihangebotEintrag e)
    {
        var konto = await new KontoRepository(db).LadenAsync(e.AnbietendeKontoId);
        return new LeihangebotAntwort(
            e.LeihangebotId,
            e.BeitragId,
            e.Art,
            e.Gegenstand,
            e.AngebotenAm,
            konto?.Anzeigename ?? "Unbekannt");
    }

    private static LeihangebotAntwort Mappe(LeihangebotListenEintrag e) => new(
        e.LeihangebotId,
        e.BeitragId,
        e.Art,
        e.Gegenstand,
        e.AngebotenAm,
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
