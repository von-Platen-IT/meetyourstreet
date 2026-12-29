using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Web;

public sealed record RegistrierungAnfrage(string? Email, string? Passwort, string? Anzeigename, Guid? OrtId);

public sealed record BestaetigungAnfrage(string? Token);

public sealed record AnmeldungAnfrage(string? Email, string? Passwort, string? GeraeteKennung);

public sealed record PasswortResetAnfrage(string? Email);

public sealed record PasswortResetBestaetigenAnfrage(string? Token, string? NeuesPasswort);

public sealed record WohnortAnfrage(Guid NeueOrtId, string? Weg);

public sealed record AnzeigenameAnfrage(string? Anzeigename);

public sealed record OrtsbestaetigungAnfrage(Guid BestaetigungId, Guid OrtId);

public sealed record RegistrierungAntwort(Guid KontoId, Guid BestaetigungId);

public sealed record RegistrierungAntwortMitLink(Guid KontoId, Guid BestaetigungId, string BestaetigungsLink);

public sealed record PasswortResetAntwort(string ResetLink);

/// <summary>
/// Versandnaht nur fuer den Testbetrieb: merkt sich den zuletzt erzeugten Klartext-Token
/// je Zweck, damit der Endpunkt den Testlink bilden kann. In Produktion nicht registriert.
/// </summary>
public sealed class TestbetriebVersandNaht : IVersandNaht
{
    private readonly ConcurrentDictionary<string, string> _letzteToken = new();

    public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
    {
        _letzteToken[auftrag.Zweck] = auftrag.Token;
        return Task.CompletedTask;
    }

    public void Leeren(string zweck)
    {
        _letzteToken.TryRemove(zweck, out _);
    }

    public string? LetzterToken(string zweck)
    {
        return _letzteToken.TryGetValue(zweck, out var token) ? token : null;
    }
}

public sealed record AnmeldungAntwort(Guid KontoId, Guid SitzungId, DateTimeOffset GueltigBis);

public sealed record SitzungAntwort(
    Guid SitzungId,
    string? GeraetKennung,
    DateTimeOffset ErstelltAm,
    DateTimeOffset ZuletztGesehenAm,
    DateTimeOffset GueltigBis,
    DateTimeOffset? WiderrufenAm,
    string? WiderrufenGrund);

public sealed record WohnortAntwort(Guid KontoId, Guid BestaetigungId);

public sealed record EigenesKontoAntwort(
    [property: JsonPropertyName("konto_id")] Guid KontoId,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("ort_id")] Guid? OrtId,
    [property: JsonPropertyName("ort")] string? Ort,
    [property: JsonPropertyName("ortszugehoerigkeit_status")] string? OrtszugehoerigkeitStatus,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("ortsbestaetigungId")] Guid? OrtsbestaetigungId);

/// <summary>
/// HTTP-Endpunkte der Konto-Ablaeufe aus Teil 2 (Basis /api/mys/v1/konto).
/// Die Kernregeln werden ueber IKontoAblaeufe aufgerufen, nicht im Web nachgebaut (V2).
/// </summary>
public static class KontoEndpunkte
{
    public const string Basis = "/api/mys/v1/konto";

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var gruppe = endpoints.MapGroup(Basis)
            .AddEndpointFilter(async (context, next) =>
            {
                // Private Antworten duerfen nicht zwischengespeichert werden (README § 3.9).
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(context);
            });

        gruppe.MapPost("/registrierung", RegistrierungAsync)
            .RequireRateLimiting(Drosselung.Registrierung);
        gruppe.MapPost("/bestaetigung", BestaetigungAsync);
        gruppe.MapPost("/anmeldung", AnmeldungAsync)
            .RequireRateLimiting(Drosselung.Anmeldung);
        gruppe.MapPost("/abmeldung", AbmeldungAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/abmeldung/alle", AlleAbmeldungAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("", EigenesKontoAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapGet("/sitzungen", SitzungenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/sitzungen/{sitzungId:guid}", SitzungAbmeldenAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/passwort-reset", PasswortResetAnfordernAsync)
            .RequireRateLimiting(Drosselung.PasswortReset);
        gruppe.MapPost("/passwort-reset/bestaetigen", PasswortResetBestaetigenAsync);
        gruppe.MapPost("/wohnort", WohnortAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/anzeigename", AnzeigenameAendernAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapPost("/ortsbestaetigung", OrtsbestaetigungAsync)
            .AddEndpointFilter<SitzungFilter>();
        gruppe.MapDelete("/konto", KontoLoeschenAsync)
            .AddEndpointFilter<SitzungFilter>();
    }

    private static async Task<IResult> RegistrierungAsync(
        RegistrierungAnfrage anfrage,
        IKontoAblaeufe ablaeufe,
        KontoRepository konten,
        IConfiguration configuration,
        IVersandNaht versand,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrWhiteSpace(anfrage.Email)
                || string.IsNullOrEmpty(anfrage.Passwort)
                || string.IsNullOrWhiteSpace(anfrage.Anzeigename))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "E-Mail, Passwort und Anzeigename sind noetig.");
            }

            if (anfrage.OrtId is null || anfrage.OrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "ort_fehlt", "Ort fehlt",
                    "Ohne Ortswahl ist keine Registrierung moeglich.");
            }

            var normalisiert = EmailNormalisierer.Normalisiere(anfrage.Email);
            if (normalisiert.Length == 0)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die E-Mail-Adresse ist ungueltig.");
            }

            if (await konten.LadenNachEmailNormalisiertAsync(normalisiert) is not null)
            {
                return ProblemHelfer.Fehler(
                    http, 409, "email_doppelt", "E-Mail bereits vergeben",
                    "Fuer diese E-Mail besteht bereits ein Konto.");
            }

            var testbetrieb = configuration.GetValue<bool>("MeetYourStreet:Testbetrieb");
            var testNaht = testbetrieb ? versand as TestbetriebVersandNaht : null;
            testNaht?.Leeren(KontoRegeln.ZweckEmailBestaetigung);

            var ergebnis = await ablaeufe.RegistrierungAbschliessenAsync(
                new RegistrierungAuftrag(anfrage.Email, anfrage.Passwort, anfrage.Anzeigename, anfrage.OrtId),
                cancellationToken);

            if (testNaht is not null
                && testNaht.LetzterToken(KontoRegeln.ZweckEmailBestaetigung) is string token
                && !string.IsNullOrEmpty(token))
            {
                var link = BaueTestLink(configuration, "bestaetigen", token);
                if (link is not null)
                {
                    return Results.Json(
                        new RegistrierungAntwortMitLink(ergebnis.KontoId, ergebnis.BestaetigungId, link),
                        statusCode: StatusCodes.Status201Created);
                }
            }

            return Results.Json(
                new RegistrierungAntwort(ergebnis.KontoId, ergebnis.BestaetigungId),
                statusCode: StatusCodes.Status201Created);
        });
    }

    private static async Task<IResult> BestaetigungAsync(
        BestaetigungAnfrage anfrage,
        IKontoAblaeufe ablaeufe,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrWhiteSpace(anfrage.Token))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Bestaetigungs-Token fehlt.");
            }

            var ok = await ablaeufe.EmailBestaetigenAsync(anfrage.Token, cancellationToken);
            return ok
                ? Results.NoContent()
                : ProblemHelfer.Fehler(
                    http, 400, "token_ungueltig", "Token ungueltig",
                    "Der Token ist abgelaufen, verbraucht oder unbekannt.");
        });
    }

    private static async Task<IResult> AnmeldungAsync(
        AnmeldungAnfrage anfrage,
        IKontoAblaeufe ablaeufe,
        IHostEnvironment environment,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrWhiteSpace(anfrage.Email) || string.IsNullOrEmpty(anfrage.Passwort))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "E-Mail und Passwort sind noetig.");
            }

            var ergebnis = await ablaeufe.AnmeldenAsync(
                new AnmeldungAuftrag(anfrage.Email, anfrage.Passwort, anfrage.GeraeteKennung),
                cancellationToken);

            if (ergebnis is null)
            {
                return ProblemHelfer.Fehler(
                    http, 401, "anmeldung_fehlgeschlagen", "Anmeldung fehlgeschlagen",
                    "E-Mail oder Passwort ist falsch, oder das Konto ist gesperrt.");
            }

            SitzungCookie.Setze(http, ergebnis.Sitzungsschluessel, ergebnis.GueltigBis, environment.IsProduction());
            return Results.Ok(new AnmeldungAntwort(ergebnis.KontoId, ergebnis.SitzungId, ergebnis.GueltigBis));
        });
    }

    private static async Task<IResult> AbmeldungAsync(
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            await ablaeufe.AbmeldenAsync(kontext.Sitzung.SitzungId, cancellationToken);
            SitzungCookie.Loesche(http, environment.IsProduction());
            return Results.NoContent();
        });
    }

    private static async Task<IResult> AlleAbmeldungAsync(
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            await ablaeufe.AlleAbmeldenAsync(kontext.Konto.KontoId, cancellationToken);
            SitzungCookie.Loesche(http, environment.IsProduction());
            return Results.NoContent();
        });
    }

    private static async Task<IResult> EigenesKontoAsync(
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var ergebnis = await ablaeufe.KontoLesenAsync(kontext.Konto.KontoId, cancellationToken);
            if (ergebnis is null)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                    "Das Konto besteht nicht mehr.");
            }

            return Results.Ok(new EigenesKontoAntwort(
                ergebnis.KontoId,
                ergebnis.Anzeigename,
                ergebnis.OrtId,
                ergebnis.Ort,
                ergebnis.OrtszugehoerigkeitStatus,
                ergebnis.Zustand,
                ergebnis.OrtsbestaetigungId));
        });
    }

    private static async Task<IResult> SitzungenAsync(
        HttpContext http,
        SitzungRepository sitzungen,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var liste = await sitzungen.ListeJeKontoAsync(kontext.Konto.KontoId);
            var antwort = liste
                .Select(s => new SitzungAntwort(
                    s.SitzungId,
                    s.GeraetKennung,
                    s.ErstelltAm,
                    s.ZuletztGesehenAm,
                    s.GueltigBis,
                    s.WiderrufenAm,
                    s.WiderrufenGrund))
                .ToList();
            return Results.Ok(antwort);
        });
    }

    private static async Task<IResult> SitzungAbmeldenAsync(
        Guid sitzungId,
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        SitzungRepository sitzungen,
        IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var liste = await sitzungen.ListeJeKontoAsync(kontext.Konto.KontoId);
            if (!liste.Any(s => s.SitzungId == sitzungId))
            {
                return ProblemHelfer.Fehler(
                    http, 404, "sitzung_nicht_gefunden", "Sitzung nicht gefunden",
                    "Die Sitzung besteht nicht oder gehoert nicht zu diesem Konto.");
            }

            var widerrufen = await ablaeufe.AbmeldenAsync(sitzungId, cancellationToken);
            if (!widerrufen)
            {
                return ProblemHelfer.Fehler(
                    http, 404, "sitzung_nicht_gefunden", "Sitzung nicht gefunden",
                    "Die Sitzung ist bereits beendet oder besteht nicht mehr.");
            }

            if (sitzungId == kontext.Sitzung.SitzungId)
            {
                SitzungCookie.Loesche(http, environment.IsProduction());
            }

            return Results.NoContent();
        });
    }

    private static async Task<IResult> PasswortResetAnfordernAsync(
        PasswortResetAnfrage anfrage,
        IKontoAblaeufe ablaeufe,
        KontoRepository konten,
        IConfiguration configuration,
        IVersandNaht versand,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrWhiteSpace(anfrage.Email))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die E-Mail-Adresse fehlt.");
            }

            var normalisiert = EmailNormalisierer.Normalisiere(anfrage.Email);
            if (normalisiert.Length == 0)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die E-Mail-Adresse ist ungueltig.");
            }

            var testbetrieb = configuration.GetValue<bool>("MeetYourStreet:Testbetrieb");
            var testNaht = testbetrieb ? versand as TestbetriebVersandNaht : null;
            testNaht?.Leeren(KontoRegeln.ZweckPasswortReset);

            var konto = await konten.LadenNachEmailNormalisiertAsync(normalisiert);
            if (konto is not null && KontoRegeln.DarfAnmelden(konto.Zustand))
            {
                await ablaeufe.PasswortResetAnfordernAsync(konto.KontoId, cancellationToken);
            }

            if (testNaht is not null
                && testNaht.LetzterToken(KontoRegeln.ZweckPasswortReset) is string token
                && !string.IsNullOrEmpty(token))
            {
                var link = BaueTestLink(configuration, "neu", token);
                if (link is not null)
                {
                    return Results.Json(
                        new PasswortResetAntwort(link),
                        statusCode: StatusCodes.Status202Accepted);
                }
            }

            // Keine Auskunft, ob die E-Mail zu einem Konto gehoert; kein Token in der Antwort.
            return Results.Accepted();
        });
    }

    private static async Task<IResult> PasswortResetBestaetigenAsync(
        PasswortResetBestaetigenAnfrage anfrage,
        IKontoAblaeufe ablaeufe,
        IHostEnvironment environment,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (string.IsNullOrWhiteSpace(anfrage.Token) || string.IsNullOrEmpty(anfrage.NeuesPasswort))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Token und neues Passwort sind noetig.");
            }

            var ok = await ablaeufe.PasswortResetAbschliessenAsync(
                anfrage.Token, anfrage.NeuesPasswort, cancellationToken);
            SitzungCookie.Loesche(http, environment.IsProduction());
            return ok
                ? Results.NoContent()
                : ProblemHelfer.Fehler(
                    http, 400, "token_ungueltig", "Token ungueltig",
                    "Der Token ist abgelaufen, verbraucht oder unbekannt.");
        });
    }

    private static async Task<IResult> AnzeigenameAendernAsync(
        AnzeigenameAnfrage anfrage,
        HttpContext http,
        KontoRepository konten,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var name = anfrage.Anzeigename?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Der Anzeigename darf nicht leer sein.");
            }

            var kontext = SitzungKontextAus(http);
            await konten.AktualisiereAnzeigenameAsync(kontext.Konto.KontoId, name, cancellationToken);
            return Results.NoContent();
        });
    }

    private static async Task<IResult> WohnortAsync(
        WohnortAnfrage anfrage,
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (anfrage.NeueOrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Die neue ort_id fehlt.");
            }

            if (!KontoRegeln.IstWeg(anfrage.Weg))
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Unbekannter Bestaetigungsweg.");
            }

            var kontext = SitzungKontextAus(http);
            var ergebnis = await ablaeufe.WohnortWechselnAsync(
                new WohnortwechselAuftrag(kontext.Konto.KontoId, anfrage.NeueOrtId, anfrage.Weg),
                cancellationToken);
            return Results.Ok(new WohnortAntwort(ergebnis.KontoId, ergebnis.BestaetigungId));
        });
    }

    private static async Task<IResult> OrtsbestaetigungAsync(
        OrtsbestaetigungAnfrage anfrage,
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        BestaetigungRepository bestaetigungen,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            if (anfrage.BestaetigungId == Guid.Empty || anfrage.OrtId == Guid.Empty)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "eingabe", "Ungueltige Eingabe",
                    "Bestaetigung und Ort sind noetig.");
            }

            var kontext = SitzungKontextAus(http);
            var bestaetigung = await bestaetigungen.LadenAsync(anfrage.BestaetigungId);
            if (bestaetigung is null || bestaetigung.KontoId != kontext.Konto.KontoId)
            {
                return ProblemHelfer.Fehler(
                    http, 400, "ortsbestaetigung_ungueltig", "Ortsbestaetigung ungueltig",
                    "Die Bestaetigung passt nicht zu diesem Konto.");
            }

            var ok = await ablaeufe.OrtszugehoerigkeitBestaetigenAsync(
                anfrage.BestaetigungId, anfrage.OrtId, cancellationToken);
            return ok
                ? Results.NoContent()
                : ProblemHelfer.Fehler(
                    http, 400, "ortsbestaetigung_ungueltig", "Ortsbestaetigung ungueltig",
                    "Die Bestaetigung passt nicht zum Ort oder ist abgelaufen.");
        });
    }

    private static async Task<IResult> KontoLoeschenAsync(
        HttpContext http,
        IKontoAblaeufe ablaeufe,
        IHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        return await FuehreAus(http, async () =>
        {
            var kontext = SitzungKontextAus(http);
            var geloescht = await ablaeufe.LoeschenAsync(kontext.Konto.KontoId, cancellationToken);
            SitzungCookie.Loesche(http, environment.IsProduction());
            return geloescht
                ? Results.NoContent()
                : ProblemHelfer.Fehler(
                    http, 404, "konto_nicht_gefunden", "Konto nicht gefunden",
                    "Das Konto besteht nicht mehr.");
        });
    }

    private static SitzungKontext SitzungKontextAus(HttpContext http) =>
        (SitzungKontext)http.Items[SitzungFilter.ItemSchluessel]!;

    private static string? BaueTestLink(IConfiguration configuration, string schritt, string token)
    {
        var heimat = configuration["MeetYourStreet:Heimatadresse"];
        if (string.IsNullOrWhiteSpace(heimat))
        {
            return null;
        }

        Uri uri;
        try
        {
            uri = Heimatadresse.Pruefe(heimat);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var basis = uri.ToString().TrimEnd('/');
        return $"{basis}/anmelden.html?schritt={schritt}&token={Uri.EscapeDataString(token)}";
    }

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
        catch (InvalidOperationException ex) when (ex.Message.Contains("Doppelte E-Mail", StringComparison.Ordinal))
        {
            return ProblemHelfer.Fehler(
                http, 409, "email_doppelt", "E-Mail bereits vergeben",
                "Fuer diese E-Mail besteht bereits ein Konto.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Ohne Ortswahl", StringComparison.Ordinal))
        {
            return ProblemHelfer.Fehler(
                http, 400, "ort_fehlt", "Ort fehlt",
                "Ohne Ortswahl ist keine Registrierung moeglich.");
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            return ProblemHelfer.Fehler(
                http, 409, "konflikt", "Konflikt",
                "Der Eintrag besteht bereits.");
        }
        catch (InvalidOperationException ex)
        {
            return ProblemHelfer.Fehler(http, 400, "vorgang_nicht_moeglich", "Vorgang nicht moeglich", ex.Message);
        }
    }
}
