using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Http;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Sitzung als httpOnly-Cookie (E-MYS-06). Der Klartext-Schluessel steht nur im Cookie;
/// serverseitig wird gegen sitzung.schluessel_hash geprueft.
/// </summary>
internal static class SitzungCookie
{
    public const string Name = "mys_sitzung";

    public static void Setze(HttpContext http, string schluessel, DateTimeOffset gueltigBis, bool secure)
    {
        http.Response.Cookies.Append(Name, schluessel, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = secure,
            Expires = gueltigBis,
            Path = "/",
            IsEssential = true
        });
    }

    public static void Loesche(HttpContext http, bool secure)
    {
        http.Response.Cookies.Delete(Name, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = secure,
            Path = "/"
        });
    }
}

internal sealed record SitzungKontext(SitzungEintrag Sitzung, KontoEintrag Konto);

/// <summary>
/// Zugriffspruefung (V4): Jeder geschuetzte Endpunkt prueft die Sitzung selbst.
/// Ein vorhandenes Cookie allein ist kein Recht; gesperrte oder geloeschte Konten werden abgewiesen.
/// </summary>
internal sealed class SitzungFilter : IEndpointFilter
{
    public const string ItemSchluessel = "mys.sitzung";

    private readonly SitzungRepository _sitzungen;
    private readonly KontoRepository _konten;

    public SitzungFilter(SitzungRepository sitzungen, KontoRepository konten)
    {
        _sitzungen = sitzungen;
        _konten = konten;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!http.Request.Cookies.TryGetValue(SitzungCookie.Name, out var schluessel)
            || string.IsNullOrEmpty(schluessel))
        {
            return ProblemHelfer.Fehler(
                http, 401, "nicht_angemeldet", "Nicht angemeldet",
                "Fuer diesen Zugriff ist eine gueltige Sitzung noetig.");
        }

        var sitzung = await _sitzungen.LadenNachSchluesselAsync(schluessel);
        if (sitzung is null
            || !SitzungRegeln.IstGueltig(sitzung.GueltigBis, sitzung.WiderrufenAm, DateTimeOffset.UtcNow))
        {
            return ProblemHelfer.Fehler(
                http, 401, "sitzung_ungueltig", "Sitzung ungueltig",
                "Die Sitzung ist abgelaufen oder wurde beendet.");
        }

        var konto = await _konten.LadenAsync(sitzung.KontoId);
        if (konto is null || !KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            return ProblemHelfer.Fehler(
                http, 401, "konto_nicht_aktiv", "Konto nicht aktiv",
                "Das Konto ist gesperrt oder geloescht.");
        }

        http.Items[ItemSchluessel] = new SitzungKontext(sitzung, konto);
        return await next(context);
    }
}
