using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record MeldenAnfrage(string? ZielArt, Guid? ZielId, string? Grund);

public sealed record SperrenAnfrage(Guid? BlockiertesKontoId, Guid? BezugBeitragId = null);

public sealed record EntscheidungAnfrage(string? Entscheidung, string? Begruendung);

public sealed record MeldungAntwort(Guid MeldungId);

public sealed record SperreAntwort(Guid SperreId);

public sealed record SperreListenAntwort(Guid SperreId, string? Anzeigename, DateTimeOffset ErstelltAm);

public sealed record MeldungEintragAntwort(
    Guid MeldungId,
    Guid MelderKontoId,
    string ZielArt,
    Guid ZielId,
    string Grund,
    string Zustand,
    DateTimeOffset ErstelltAm,
    DateTimeOffset? BearbeitetAm,
    string? Entscheidung,
    Guid? EntschiedenVonKontoId,
    DateTimeOffset? EntschiedenAm);

/// <summary>
/// HTTP-Endpunkte fuer Melden, Blockieren und Moderation (M25, M26; E-MYS-26).
/// Basis /api/mys/v1. Die Rechtepruefung sitzt im Dienst (V4); die Kernregeln
/// werden ueber die Ablaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// </summary>
public static class MeldeEndpunkte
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

        gruppe.MapPost("/meldungen", MeldenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/sperren", SperrenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/sperren", EigeneSperrenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/sperren/{sperreId:guid}", AufhebenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/meldungen", MeldeeingangAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/meldungen/{meldungId:guid}", MeldungAnsehenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/meldungen/{meldungId:guid}/entscheidung", EntscheidenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> MeldenAsync(
        MeldenAnfrage anfrage,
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
                    "Melden erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            if (string.IsNullOrWhiteSpace(anfrage.ZielArt)
                || anfrage.ZielId is null
                || anfrage.ZielId == Guid.Empty
                || string.IsNullOrWhiteSpace(anfrage.Grund))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Ziel-Art, Ziel-ID und Grund sind noetig.");
            }

            var ablaeufe = new MeldungAblaeufe(new MeldungRepository(db));
            var ergebnis = await ablaeufe.MeldenAsync(
                kontext.Konto.KontoId, anfrage.ZielArt, anfrage.ZielId.Value, anfrage.Grund);
            if (ergebnis.Status != MeldungAblaufStatus.Erfolg)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Meldung konnte nicht angelegt werden.");
            }

            return Results.Json(
                new MeldungAntwort(ergebnis.MeldungId!.Value),
                statusCode: StatusCodes.Status201Created);
        });
    }

    private static async Task<IResult> SperrenAsync(
        SperrenAnfrage anfrage,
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
                    "Blockieren erfordert eine bestaetigte Ortszugehoerigkeit.");
            }

            var hatKonto = anfrage.BlockiertesKontoId is not null && anfrage.BlockiertesKontoId != Guid.Empty;
            var hatBeitrag = anfrage.BezugBeitragId is not null && anfrage.BezugBeitragId != Guid.Empty;
            if (!hatKonto && !hatBeitrag)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Das zu blockierende Konto oder der Beitrag fehlt.");
            }

            var ablaeufe = new SperreAblaeufe(
                new SperreRepository(db), new BeitragRepository(db), null, verhaeltnisse);
            SperreAblaufErgebnis ergebnis;
            if (hatKonto)
            {
                ergebnis = await ablaeufe.SperrenAsync(
                    kontext.Konto.KontoId, anfrage.BlockiertesKontoId!.Value);
            }
            else
            {
                ergebnis = await ablaeufe.SperrenUeberBeitragAsync(
                    kontext.Konto.KontoId, anfrage.BezugBeitragId!.Value);
            }

            if (ergebnis.Status == SperreAblaufStatus.Konflikt)
            {
                return ProblemHelfer.Fehler(
                    http, 409, "sperre_besteht", "Sperre besteht bereits",
                    "Zwischen diesen Konten besteht bereits eine aktive Sperre.");
            }

            if (ergebnis.Status == SperreAblaufStatus.NichtGefunden)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "beitrag_nicht_gefunden", "Beitrag nicht gefunden",
                    "Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.");
            }

            if (ergebnis.Status != SperreAblaufStatus.Erfolg)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die Sperre konnte nicht angelegt werden.");
            }

            return Results.Json(
                new SperreAntwort(ergebnis.SperreId!.Value),
                statusCode: StatusCodes.Status201Created);
        });
    }

    private static async Task<IResult> EigeneSperrenAsync(
        HttpContext http,
        MysDb db,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ablaeufe = new SperreAblaeufe(
                new SperreRepository(db), null, new KontoRepository(db));
            var liste = await ablaeufe.EigeneAsync(kontext.Konto.KontoId);
            return Results.Ok(liste.Select(e => new SperreListenAntwort(
                e.Sperre.SperreId,
                e.Anzeigename,
                e.Sperre.ErstelltAm)).ToList());
        });
    }

    private static async Task<IResult> AufhebenAsync(
        Guid sperreId,
        HttpContext http,
        MysDb db,
        RwiVerhaeltnisAblaeufe verhaeltnisse,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ablaeufe = new SperreAblaeufe(new SperreRepository(db), null, null, verhaeltnisse);
            var ergebnis = await ablaeufe.AufhebenAsync(sperreId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                SperreAblaufStatus.Erfolg => Results.NoContent(),
                SperreAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "sperre_nicht_gefunden", "Sperre nicht gefunden",
                    "Die Sperre besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Nur die sperrende Person kann die Sperre aufheben.")
            };
        });
    }

    private static async Task<IResult> MeldeeingangAsync(
        HttpContext http,
        MysDb db,
        RolleRepository rollen,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!await IstModeratorAsync(kontext.Konto.KontoId, rollen))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Der Meldeeingang ist nur fuer die Moderation sichtbar.");
            }

            using var connection = db.Oeffne();
            var meldungen = await connection.QueryAsync<MeldungEintrag>(
                """
                SELECT * FROM meldung
                WHERE zustand = 'offen'
                ORDER BY erstellt_am DESC, meldung_id DESC;
                """);
            return Results.Ok(meldungen.Select(Mappe).ToList());
        });
    }

    private static async Task<IResult> MeldungAnsehenAsync(
        Guid meldungId,
        HttpContext http,
        MysDb db,
        RolleRepository rollen,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!await IstModeratorAsync(kontext.Konto.KontoId, rollen))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Meldungen sind nur fuer die Moderation sichtbar.");
            }

            var ablaeufe = ModerationsAblaeufeAus(db, rollen);
            var ergebnis = await ablaeufe.SeenAsync(meldungId, kontext.Konto.KontoId);
            return ergebnis.Status switch
            {
                ModerationsAblaufStatus.Erfolg => Results.Ok(new MeldungEintragAntwort(
                    ergebnis.Meldung!.MeldungId,
                    ergebnis.Meldung.MelderKontoId,
                    ergebnis.Meldung.ZielArt,
                    ergebnis.Meldung.ZielId,
                    ergebnis.Meldung.Grund,
                    ergebnis.Meldung.Zustand,
                    ergebnis.Meldung.ErstelltAm,
                    ergebnis.Meldung.BearbeitetAm,
                    ergebnis.Meldung.Entscheidung,
                    ergebnis.Meldung.EntschiedenVonKontoId,
                    ergebnis.Meldung.EntschiedenAm)),
                ModerationsAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "meldung_nicht_gefunden", "Meldung nicht gefunden",
                    "Die Meldung besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Meldungen sind nur fuer die Moderation sichtbar.")
            };
        });
    }

    private static async Task<IResult> EntscheidenAsync(
        Guid meldungId,
        EntscheidungAnfrage anfrage,
        HttpContext http,
        MysDb db,
        RolleRepository rollen,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            if (!await IstModeratorAsync(kontext.Konto.KontoId, rollen))
            {
                return ProblemHelfer.Fehler(
                    http, 403, "kein_recht", "Kein Recht",
                    "Entscheidungen sind nur fuer die Moderation moeglich.");
            }

            if (!ModerationsRegeln.IstEntscheidung(anfrage.Entscheidung)
                || string.IsNullOrWhiteSpace(anfrage.Begruendung))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Entscheidung und Begruendung sind noetig.");
            }

            var ablaeufe = ModerationsAblaeufeAus(db, rollen);
            var ergebnis = await ablaeufe.EntscheidenAsync(
                meldungId, kontext.Konto.KontoId, anfrage.Entscheidung!, anfrage.Begruendung!);
            return ergebnis.Status switch
            {
                ModerationsAblaufStatus.Erfolg => Results.Ok(new
                {
                    entscheidungId = ergebnis.EntscheidungId,
                    meldungId = ergebnis.MeldungId
                }),
                ModerationsAblaufStatus.NichtGefunden => ProblemHelfer.Fehler(
                    http, 404, "meldung_nicht_gefunden", "Meldung nicht gefunden",
                    "Die Meldung besteht nicht."),
                _ => ProblemHelfer.Fehler(
                    http, 409, "entscheidung_nicht_moeglich", "Entscheidung nicht moeglich",
                    "Die Meldung ist bereits entschieden oder die Entscheidung ist nicht zulaessig.")
            };
        });
    }

    private static async Task<bool> IstModeratorAsync(Guid kontoId, RolleRepository rollen)
    {
        var liste = await rollen.RollenJeKontoAsync(kontoId);
        return liste.Any(r => ModerationsRegeln.IstModeratorRolle(r.Name));
    }

    private static ModerationsAblaeufe ModerationsAblaeufeAus(MysDb db, RolleRepository rollen)
    {
        var konten = new KontoAblaeufe(
            new KontoRepository(db),
            new SitzungRepository(db),
            new BestaetigungRepository(db),
            new KeinVersandNaht());
        return new ModerationsAblaeufe(
            new MeldungRepository(db),
            new ModerationsRepository(db),
            rollen,
            konten);
    }

    private static MeldungEintragAntwort Mappe(MeldungEintrag m) => new(
        m.MeldungId,
        m.MelderKontoId,
        m.ZielArt,
        m.ZielId,
        m.Grund,
        m.Zustand,
        m.ErstelltAm,
        m.BearbeitetAm,
        m.Entscheidung,
        m.EntschiedenVonKontoId,
        m.EntschiedenAm);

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
