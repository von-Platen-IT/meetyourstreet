using System.Text.Json;
using System.Threading.RateLimiting;
using ItKuemmerer.MeetYourStreet.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Netzseitige Drosselung ueber das ASP.NET-Core-Rate-Limiting (E-MYS-07, KONTO-03).
/// Fenster je normalisierter E-Mail und je Absender; Vorgabewerte aus der Konfiguration.
/// Kein Sperrzaehler und keine neue Tabelle im Kern (V1).
/// </summary>
internal static class Drosselung
{
    public const string Anmeldung = "anmeldung";
    public const string Registrierung = "registrierung";
    public const string PasswortReset = "passwort-reset";

    public static void Konfiguriere(RateLimiterOptions options, IConfiguration configuration)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    ((int)retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            await ProblemHelfer.Fehler(
                context.HttpContext, 429, "gedrosselt", "Zu viele Versuche",
                "Bitte warte einen Moment und versuche es dann erneut.").ExecuteAsync(context.HttpContext);
        };

        var anmeldung = LeseWerte(configuration, "Anmeldung", 10, 300);
        var registrierung = LeseWerte(configuration, "Registrierung", 5, 3600);
        var passwortReset = LeseWerte(configuration, "PasswortReset", 5, 3600);

        options.AddPolicy(Anmeldung, http => Partition(http, Anmeldung, anmeldung.Anzahl, anmeldung.Fenster));
        options.AddPolicy(Registrierung, http => Partition(http, Registrierung, registrierung.Anzahl, registrierung.Fenster));
        options.AddPolicy(PasswortReset, http => Partition(http, PasswortReset, passwortReset.Anzahl, passwortReset.Fenster));
    }

    private static (int Anzahl, TimeSpan Fenster) LeseWerte(
        IConfiguration configuration,
        string name,
        int standardAnzahl,
        int standardFensterSekunden)
    {
        var anzahl = configuration.GetValue<int?>($"MeetYourStreet:Drosselung:{name}:Anzahl") ?? standardAnzahl;
        var fenster = configuration.GetValue<int?>($"MeetYourStreet:Drosselung:{name}:FensterSekunden") ?? standardFensterSekunden;
        return (anzahl, TimeSpan.FromSeconds(fenster));
    }

    private static RateLimitPartition<string> Partition(HttpContext http, string policy, int anzahl, TimeSpan fenster)
    {
        var email = LeseEmail(http);
        var absender = http.Connection.RemoteIpAddress?.ToString() ?? "unbekannt";
        var schluessel = $"{policy}|{email}|{absender}";
        return RateLimitPartition.GetFixedWindowLimiter(schluessel, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = anzahl,
            Window = fenster,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    }

    /// <summary>
    /// Liest die E-Mail aus dem JSON-Body, ohne ihn zu verbrauchen. Der Body wird gepuffert
    /// und die Position zurueckgesetzt, damit das Model Binding ihn danach lesen kann.
    /// </summary>
    private static string LeseEmail(HttpContext http)
    {
        try
        {
            if (!http.Request.Body.CanSeek)
            {
                http.Request.EnableBuffering();
            }

            http.Request.Body.Position = 0;
            using var reader = new StreamReader(http.Request.Body, leaveOpen: true);
            var body = reader.ReadToEnd();
            http.Request.Body.Position = 0;

            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            using var dokument = JsonDocument.Parse(body);
            if (dokument.RootElement.ValueKind != JsonValueKind.Object)
            {
                return string.Empty;
            }

            foreach (var eigenschaft in dokument.RootElement.EnumerateObject())
            {
                if (string.Equals(eigenschaft.Name, "email", StringComparison.OrdinalIgnoreCase)
                    && eigenschaft.Value.ValueKind == JsonValueKind.String)
                {
                    return EmailNormalisierer.Normalisiere(eigenschaft.Value.GetString());
                }
            }

            return string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
}
