using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Ausschaltbares Anfrageprotokoll (MeetYourStreet:Testprotokoll, Standard aus).
/// Eine JSON-Zeile je Anfrage; keine Kopfzeilen, keine Inhalte, keine Token.
/// Schreibfehler duerfen die Anwendung nie stoeren.
/// </summary>
public static class Testprotokoll
{
    private static readonly object SchreibSperre = new();
    private static readonly UTF8Encoding OhneBom = new(false);

    public static WebApplication UseMysTestprotokoll(this WebApplication app, IConfiguration configuration)
    {
        var pfad = configuration["MeetYourStreet:TestprotokollPfad"];
        if (string.IsNullOrWhiteSpace(pfad))
        {
            pfad = Path.Combine(AppContext.BaseDirectory, "mys-testprotokoll.jsonl");
        }
        else if (!Path.IsPathRooted(pfad))
        {
            pfad = Path.Combine(AppContext.BaseDirectory, pfad);
        }

        app.Use(async (context, next) =>
        {
            var uhr = Stopwatch.StartNew();
            try
            {
                await next();
            }
            finally
            {
                uhr.Stop();
                try
                {
                    var konto = string.Empty;
                    if (context.Items.TryGetValue(SitzungFilter.ItemSchluessel, out var wert)
                        && wert is SitzungKontext kontext)
                    {
                        var kontoId = kontext.Konto.KontoId.ToString("D");
                        konto = kontoId.Length >= 8 ? kontoId[..8] : kontoId;
                    }

                    var zeile = new Dictionary<string, object?>
                    {
                        ["zeit"] = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
                        ["art"] = "anfrage",
                        ["methode"] = context.Request.Method,
                        ["pfad"] = context.Request.PathBase.Add(context.Request.Path).Value ?? string.Empty,
                        ["abfrage"] = context.Request.QueryString.Value ?? string.Empty,
                        ["status"] = context.Response.StatusCode,
                        ["dauer_ms"] = uhr.ElapsedMilliseconds,
                        ["antwort_bytes"] = context.Response.ContentLength ?? 0,
                        ["konto"] = konto,
                        ["vorgang"] = VorgangName(context)
                    };

                    if (context.Items.TryGetValue("mys.fehler_code", out var fehlerWert)
                        && fehlerWert is string fehler
                        && !string.IsNullOrEmpty(fehler))
                    {
                        zeile["fehler"] = fehler;
                    }

                    var json = JsonSerializer.Serialize(zeile);
                    lock (SchreibSperre)
                    {
                        File.AppendAllText(pfad, json + "\n", OhneBom);
                    }
                }
                catch
                {
                    // Schreibfehler duerfen die Anwendung nie stoeren.
                }
            }
        });

        return app;
    }

    private static string VorgangName(HttpContext context)
    {
        var anzeige = context.GetEndpoint()?.DisplayName;
        if (string.IsNullOrEmpty(anzeige))
        {
            return string.Empty;
        }

        var index = anzeige.LastIndexOf("=> ", StringComparison.Ordinal);
        return index >= 0 ? anzeige[(index + 3)..].Trim() : anzeige;
    }
}
