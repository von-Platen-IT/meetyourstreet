using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.SignalR;

namespace ItKuemmerer.MeetYourStreet.Web.Realtime;

/// <summary>
/// Echtzeitkanal (M43, M45; README § 3.8; E-MYS-91). Keine vom Browser aufrufbare
/// Schreibmethode; die Anmeldung erfolgt allein ueber die vorhandene Sitzung
/// (Cookie mys_sitzung, wie SitzungFilter). Fehlende oder ungueltige Sitzung wird abgelehnt.
/// </summary>
public sealed class EchtzeitHub : Hub
{
    private readonly SitzungRepository _sitzungen;
    private readonly KontoRepository _konten;
    private readonly EchtzeitVerbindungen _verbindungen;

    public EchtzeitHub(
        SitzungRepository sitzungen,
        KontoRepository konten,
        EchtzeitVerbindungen verbindungen)
    {
        _sitzungen = sitzungen;
        _konten = konten;
        _verbindungen = verbindungen;
    }

    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext();
        string? schluessel = null;
        http?.Request.Cookies.TryGetValue(SitzungCookie.Name, out schluessel);
        if (string.IsNullOrEmpty(schluessel))
        {
            Context.Abort();
            return;
        }

        var sitzung = await _sitzungen.LadenNachSchluesselAsync(schluessel);
        if (sitzung is null
            || !SitzungRegeln.IstGueltig(sitzung.GueltigBis, sitzung.WiderrufenAm, DateTimeOffset.UtcNow))
        {
            Context.Abort();
            return;
        }

        var konto = await _konten.LadenAsync(sitzung.KontoId);
        if (konto is null || !KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            Context.Abort();
            return;
        }

        var context = Context;
        _verbindungen.Anmelden(new EchtzeitVerbindung(
            context.ConnectionId,
            sitzung.KontoId,
            schluessel,
            () =>
            {
                context.Abort();
                return Task.CompletedTask;
            }));
        await Groups.AddToGroupAsync(context.ConnectionId, Gruppe(sitzung.KontoId));
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _verbindungen.Abmelden(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    internal static string Gruppe(Guid kontoId) => $"konto:{kontoId:N}";
}
