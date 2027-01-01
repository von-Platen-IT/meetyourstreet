using System.Net;
using System.Text;
using System.Text.Json;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Web.Rwi;

/// <summary>
/// HTTP-Umsetzung der Schreibnaht für RWI-Verhältnisse (E-MYS-150). Setzt bei jedem Aufruf die
/// Kopfzeile <c>X-Rwi-Schluessel</c>, wenn ein Dienstschlüssel konfiguriert ist.
/// </summary>
internal sealed class HttpRwiVerhaeltnisse : IRwiVerhaeltnisse
{
    private const string SchluesselKopfzeile = "X-Rwi-Schluessel";

    private readonly HttpClient _client;
    private readonly string? _dienstschluessel;

    public HttpRwiVerhaeltnisse(HttpClient client, string? dienstschluessel)
    {
        _client = client;
        _dienstschluessel = string.IsNullOrWhiteSpace(dienstschluessel) ? null : dienstschluessel;
    }

    public async Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
        RwiKnoten knoten,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rumpf = new
            {
                quelle = knoten.Quelle,
                schluessel = knoten.Schluessel,
                sichtbarkeit = knoten.Sichtbarkeit
            };
            var json = JsonSerializer.Serialize(rumpf);
            using var inhalt = new StringContent(json, Encoding.UTF8, "application/json");
            using var antwort = await SendeAsync(
                HttpMethod.Put,
                "api/v1/rwi",
                inhalt,
                cancellationToken);

            return antwort.StatusCode switch
            {
                HttpStatusCode.Created => RwiVerhaeltnisErgebnis.Neu,
                HttpStatusCode.OK => RwiVerhaeltnisErgebnis.Vorhanden,
                HttpStatusCode.BadRequest => RwiVerhaeltnisErgebnis.Unbrauchbar,
                HttpStatusCode.Unauthorized => RwiVerhaeltnisErgebnis.Unbrauchbar,
                HttpStatusCode.Conflict => RwiVerhaeltnisErgebnis.Unbrauchbar,
                HttpStatusCode.NotFound => RwiVerhaeltnisErgebnis.NichtGefunden,
                _ => RwiVerhaeltnisErgebnis.Ausfall
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitüberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return RwiVerhaeltnisErgebnis.Ausfall;
        }
    }

    public async Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
        RwiVerhaeltnis verhaeltnis,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rumpf = new
            {
                art = verhaeltnis.Art,
                bezug = verhaeltnis.Bezug,
                bezeichnung = verhaeltnis.Bezeichnung,
                rwiGuid = verhaeltnis.TraegerGuid,
                sichtbarkeit = "oeffentlich",
                mitglieder = Array.Empty<object>()
            };
            var json = JsonSerializer.Serialize(rumpf);
            using var inhalt = new StringContent(json, Encoding.UTF8, "application/json");
            using var antwort = await SendeAsync(
                HttpMethod.Put,
                "api/v1/relations/" + verhaeltnis.VerhaeltnisGuid.ToString("D"),
                inhalt,
                cancellationToken);

            return antwort.StatusCode switch
            {
                HttpStatusCode.Created => RwiVerhaeltnisErgebnis.Neu,
                HttpStatusCode.OK => RwiVerhaeltnisErgebnis.Vorhanden,
                HttpStatusCode.BadRequest => RwiVerhaeltnisErgebnis.Unbrauchbar,
                HttpStatusCode.NotFound => RwiVerhaeltnisErgebnis.NichtGefunden,
                _ => RwiVerhaeltnisErgebnis.Ausfall
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Kein Netz, Zeitüberschreitung, unlesbare Antwort: keine internen Angaben weiterreichen.
            return RwiVerhaeltnisErgebnis.Ausfall;
        }
    }

    public async Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
        RwiMitglied mitglied,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rumpf = new
            {
                rwiGuid = mitglied.KnotenGuid,
                elternGuid = mitglied.ElternGuid,
                rolle = mitglied.Rolle
            };
            var json = JsonSerializer.Serialize(rumpf);
            using var inhalt = new StringContent(json, Encoding.UTF8, "application/json");
            using var antwort = await SendeAsync(
                HttpMethod.Post,
                "api/v1/relations/" + mitglied.VerhaeltnisGuid.ToString("D") + "/mitglieder",
                inhalt,
                cancellationToken);

            return antwort.StatusCode switch
            {
                HttpStatusCode.Created => RwiVerhaeltnisErgebnis.Neu,
                HttpStatusCode.OK => RwiVerhaeltnisErgebnis.Vorhanden,
                HttpStatusCode.BadRequest => RwiVerhaeltnisErgebnis.Unbrauchbar,
                HttpStatusCode.NotFound => RwiVerhaeltnisErgebnis.NichtGefunden,
                _ => RwiVerhaeltnisErgebnis.Ausfall
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return RwiVerhaeltnisErgebnis.Ausfall;
        }
    }

    public async Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
        RwiMitglied mitglied,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var antwort = await SendeAsync(
                HttpMethod.Delete,
                "api/v1/relations/" + mitglied.VerhaeltnisGuid.ToString("D")
                    + "/mitglieder/" + mitglied.KnotenGuid.ToString("D"),
                null,
                cancellationToken);

            return antwort.StatusCode switch
            {
                HttpStatusCode.NoContent => RwiVerhaeltnisErgebnis.Vorhanden,
                HttpStatusCode.NotFound => RwiVerhaeltnisErgebnis.Vorhanden,
                HttpStatusCode.BadRequest => RwiVerhaeltnisErgebnis.Unbrauchbar,
                _ => RwiVerhaeltnisErgebnis.Ausfall
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return RwiVerhaeltnisErgebnis.Ausfall;
        }
    }

    public async Task<RwiKnotenStand> KnotenLesenAsync(
        Guid kennung,
        CancellationToken cancellationToken = default)
    {
        // MYS-13-05: 1 s Zeitgrenze je Abruf, keine Wiederholungsschleife, rein lesend.
        using var frist = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        frist.CancelAfter(TimeSpan.FromSeconds(1));
        try
        {
            using var antwort = await SendeAsync(
                HttpMethod.Get,
                "api/v1/rwi/" + kennung.ToString("D"),
                null,
                frist.Token);

            if (antwort.StatusCode == HttpStatusCode.NotFound)
            {
                return new RwiKnotenStand(RwiKnotenStandArt.NichtGefunden, 0);
            }

            if (antwort.StatusCode != HttpStatusCode.OK)
            {
                return new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);
            }

            var json = await antwort.Content.ReadAsStringAsync(frist.Token);
            using var dokument = JsonDocument.Parse(json);
            if (dokument.RootElement.ValueKind != JsonValueKind.Object
                || !dokument.RootElement.TryGetProperty("verbindungen", out var zahl)
                || zahl.ValueKind != JsonValueKind.Number
                || !zahl.TryGetInt32(out var verbindungen)
                || verbindungen < 0)
            {
                return new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);
            }

            return new RwiKnotenStand(RwiKnotenStandArt.Gefunden, verbindungen);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Zeitgrenze, kein Netz, unlesbare Antwort: der gespeicherte Wert bleibt.
            return new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);
        }
    }

    private async Task<HttpResponseMessage> SendeAsync(
        HttpMethod methode,
        string pfad,
        HttpContent? inhalt,
        CancellationToken cancellationToken)
    {
        using var anfrage = new HttpRequestMessage(methode, pfad) { Content = inhalt };
        if (_dienstschluessel is not null)
        {
            anfrage.Headers.Add(SchluesselKopfzeile, _dienstschluessel);
        }

        return await _client.SendAsync(anfrage, cancellationToken);
    }
}
