using System.Net;

namespace ItKuemmerer.MeetYourStreet.Web.Rwi;

/// <summary>
/// HTTP-Umsetzung der RWI-Erreichbarkeit: ruft <c>GET health</c> auf. Nur <c>200</c> gilt als
/// erreichbar; jede andere Antwort oder Ausnahme/Zeitueberschreitung liefert <c>false</c>.
/// Keine internen Angaben weiterreichen.
/// </summary>
internal sealed class HttpRwiErreichbarkeit : IRwiErreichbarkeit
{
    private readonly HttpClient _client;

    public HttpRwiErreichbarkeit(HttpClient client)
    {
        _client = client;
    }

    public async Task<bool> IstErreichbarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var antwort = await _client.GetAsync("health", cancellationToken);
            return antwort.StatusCode == HttpStatusCode.OK;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitueberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return false;
        }
    }
}

/// <summary>
/// Umsetzung ohne taugliche RWI-Adresse (E-MYS-09): mys startet trotzdem, meldet RWI als nicht
/// erreichbar.
/// </summary>
internal sealed class NichtErreichbareRwiErreichbarkeit : IRwiErreichbarkeit
{
    public Task<bool> IstErreichbarAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}
