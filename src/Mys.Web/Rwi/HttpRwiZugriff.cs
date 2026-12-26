using System.Text.Json;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Web.Rwi;

/// <summary>
/// HTTP-Umsetzung der Zugriffsnaht: löst eine Adresse über
/// <c>GET /api/v1/rwi/by-url?url=…</c> auf und wertet die Fehlerantworten aus.
/// </summary>
internal sealed class HttpRwiZugriff : IRwiZugriff
{
    private static readonly JsonSerializerOptions JsonOptionen = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;

    public HttpRwiZugriff(HttpClient client)
    {
        _client = client;
    }

    public async Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            var pfad = "api/v1/rwi/by-url?url=" + Uri.EscapeDataString(url ?? string.Empty);
            using var antwort = await _client.GetAsync(pfad, cancellationToken);

            if (antwort.StatusCode == System.Net.HttpStatusCode.OK)
            {
                var json = await antwort.Content.ReadAsStringAsync(cancellationToken);
                var dto = JsonSerializer.Deserialize<RwiAntwort>(json, JsonOptionen);
                if (dto is null || dto.Guid == Guid.Empty)
                {
                    return new RwiAufloesung(RwiErgebnis.Ausfall, null);
                }

                return new RwiAufloesung(RwiErgebnis.Gefunden, dto.Guid);
            }

            return antwort.StatusCode switch
            {
                System.Net.HttpStatusCode.NotFound => new RwiAufloesung(RwiErgebnis.NichtGefunden, null),
                System.Net.HttpStatusCode.BadRequest => new RwiAufloesung(RwiErgebnis.UnbrauchbareUrl, null),
                _ => new RwiAufloesung(RwiErgebnis.Ausfall, null)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitüberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return new RwiAufloesung(RwiErgebnis.Ausfall, null);
        }
    }

    private sealed record RwiAntwort(Guid Guid);
}
