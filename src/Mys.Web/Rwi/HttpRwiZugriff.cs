using System.Net;
using System.Text;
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

    public HttpRwiZugriff(HttpClient client, string? dienstschluessel = null)
    {
        _client = client;
        if (!string.IsNullOrWhiteSpace(dienstschluessel))
        {
            _client.DefaultRequestHeaders.Add("X-Rwi-Schluessel", dienstschluessel);
        }
    }

    public async Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
    {
        try
        {
            var von = karte.VeroeffentlichtAm.ToUnixTimeSeconds();
            var rumpf = new
            {
                url = karte.Url,
                time = new { von, bis = von },
                location = new { lat = karte.Lat, lon = karte.Lon }
            };
            var json = JsonSerializer.Serialize(rumpf);
            using var inhalt = new StringContent(json, Encoding.UTF8, "application/json");
            using var antwort = await _client.PutAsync("api/v1/rwi", inhalt, cancellationToken);

            if (antwort.StatusCode == HttpStatusCode.Created || antwort.StatusCode == HttpStatusCode.OK)
            {
                var kennung = KennungAusLocation(antwort) ?? KennungAusUrl(karte.Url);
                if (kennung is null)
                {
                    return new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null);
                }

                var ergebnis = antwort.StatusCode == HttpStatusCode.Created
                    ? RwiKartenErgebnis.Neu
                    : RwiKartenErgebnis.Ergaenzt;
                return new RwiKartenAnlage(ergebnis, kennung);
            }

            return antwort.StatusCode switch
            {
                HttpStatusCode.Conflict => new RwiKartenAnlage(RwiKartenErgebnis.Kollision, null),
                HttpStatusCode.BadRequest => new RwiKartenAnlage(RwiKartenErgebnis.Unbrauchbar, null),
                _ => new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitüberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null);
        }
    }

    public async Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
    {
        try
        {
            var pfad = "api/v1/rwi/" + Uri.EscapeDataString(kennung ?? string.Empty);
            using var antwort = await _client.DeleteAsync(pfad, cancellationToken);

            return antwort.StatusCode switch
            {
                HttpStatusCode.NoContent => RwiWiderrufErgebnis.Bestaetigt,
                HttpStatusCode.NotFound => RwiWiderrufErgebnis.Bestaetigt,
                HttpStatusCode.BadRequest => RwiWiderrufErgebnis.Unbrauchbar,
                _ => RwiWiderrufErgebnis.Ausfall
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitüberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return RwiWiderrufErgebnis.Ausfall;
        }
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

    private static Guid? KennungAusLocation(HttpResponseMessage antwort)
    {
        if (!antwort.Headers.TryGetValues("Location", out var werte))
        {
            return null;
        }

        var location = werte.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(location))
        {
            return null;
        }

        var ohneSchraegstrich = location.TrimEnd('/');
        var letzter = ohneSchraegstrich[(ohneSchraegstrich.LastIndexOf('/') + 1)..];
        return Guid.TryParse(letzter, out var kennung) && kennung != Guid.Empty ? kennung : null;
    }

    private static Guid? KennungAusUrl(string url)
    {
        return Kennungsrechner.Versuche(url, out var kennung) && kennung != Guid.Empty ? kennung : null;
    }

    private sealed record RwiAntwort(Guid Guid);
}
