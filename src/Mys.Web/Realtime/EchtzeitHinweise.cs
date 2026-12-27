using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.SignalR;

namespace ItKuemmerer.MeetYourStreet.Web.Realtime;

/// <summary>
/// Hinweisgeber (M43, M45; E-MYS-91). Sendet <c>Changed</c> mit genau einem Feld
/// <c>bereich</c> an die Verbindungen der betroffenen Konten (Gruppe je konto_id),
/// keine Rundsendung und keine Inhalte. Vor jeder Zustellung wird die Sitzung des
/// Empfaengers erneut geprueft; ist sie ungueltig, wird die Verbindung beendet und
/// nichts gesendet. Ein Zustellfehler speichert nicht erneut (E29).
/// </summary>
public sealed class EchtzeitHinweise
{
    private static readonly string[] Bereiche = ["inbox", "board", "calendar", "poll"];

    private readonly IHubContext<EchtzeitHub> _hub;
    private readonly EchtzeitVerbindungen _verbindungen;
    private readonly SitzungRepository _sitzungen;
    private readonly KontoRepository _konten;

    public EchtzeitHinweise(
        IHubContext<EchtzeitHub> hub,
        EchtzeitVerbindungen verbindungen,
        SitzungRepository sitzungen,
        KontoRepository konten)
    {
        _hub = hub;
        _verbindungen = verbindungen;
        _sitzungen = sitzungen;
        _konten = konten;
    }

    public async Task MeldeAsync(string bereich, IEnumerable<Guid> kontoIds)
    {
        if (!Bereiche.Contains(bereich, StringComparer.Ordinal))
        {
            throw new ArgumentException("Unbekannter Bereich.", nameof(bereich));
        }

        foreach (var kontoId in kontoIds.Distinct())
        {
            var verbindungen = _verbindungen.FuerKonto(kontoId);
            if (verbindungen.Count == 0)
            {
                continue;
            }

            var mindestensEineGueltig = false;
            foreach (var verbindung in verbindungen)
            {
                if (await IstSitzungGueltigAsync(verbindung, kontoId))
                {
                    mindestensEineGueltig = true;
                    continue;
                }

                _verbindungen.Abmelden(verbindung.VerbindungsId);
                try
                {
                    await _hub.Groups.RemoveFromGroupAsync(
                        verbindung.VerbindungsId, EchtzeitHub.Gruppe(kontoId));
                    await verbindung.Beenden();
                }
                catch
                {
                    // Die Verbindung ist bereits beendet; nichts weiter zu tun.
                }
            }

            if (!mindestensEineGueltig)
            {
                continue;
            }

            try
            {
                await _hub.Clients.Group(EchtzeitHub.Gruppe(kontoId))
                    .SendAsync("Changed", new { bereich });
            }
            catch
            {
                // Ein Zustellfehler speichert nicht erneut (E29).
            }
        }
    }

    private async Task<bool> IstSitzungGueltigAsync(EchtzeitVerbindung verbindung, Guid kontoId)
    {
        var sitzung = await _sitzungen.LadenNachSchluesselAsync(verbindung.Sitzungsschluessel);
        if (sitzung is null
            || sitzung.KontoId != kontoId
            || !SitzungRegeln.IstGueltig(sitzung.GueltigBis, sitzung.WiderrufenAm, DateTimeOffset.UtcNow))
        {
            return false;
        }

        var konto = await _konten.LadenAsync(kontoId);
        return konto is not null && KontoRegeln.DarfAnmelden(konto.Zustand);
    }
}
