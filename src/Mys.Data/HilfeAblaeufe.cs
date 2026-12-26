using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum HilfeAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

public sealed record HilfeAblaufErgebnis(
    HilfeAblaufStatus Status,
    Guid? HilfegesuchId = null,
    bool Neu = false);

/// <summary>
/// Nachbarschaftshilfe nach M34 (datastructure.md Teil 3 § 28, § 30).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf.
/// </summary>
public sealed class HilfeAblaeufe
{
    private readonly HilfegesuchRepository _hilfegesuche;
    private readonly BeitragRepository _beitraege;

    public HilfeAblaeufe(HilfegesuchRepository hilfegesuche, BeitragRepository beitraege)
    {
        _hilfegesuche = hilfegesuche;
        _beitraege = beitraege;
    }

    /// <summary>
    /// Eroeffnet ein Hilfegesuch nur aus einem eigenen, veroeffentlichten Beitrag.
    /// Ein zweiter Eroeffnungsversuch zum selben Beitrag liefert dasselbe Hilfegesuch.
    /// </summary>
    public async Task<HilfeAblaufErgebnis> EroeffnenAsync(
        Guid beitragId,
        Guid suchendeKontoId,
        string? hinweis = null,
        DateTimeOffset? jetzt = null)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != suchendeKontoId)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen);
        }

        if (beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen);
        }

        var vorhanden = await _hilfegesuche.LesenJeBeitragAsync(beitragId);
        if (vorhanden is not null)
        {
            return new HilfeAblaufErgebnis(
                HilfeAblaufStatus.Erfolg, vorhanden.HilfegesuchId, Neu: false);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        try
        {
            var id = await _hilfegesuche.AnlegenAsync(new HilfegesuchEintrag
            {
                BeitragId = beitragId,
                SuchendeKontoId = suchendeKontoId,
                Stand = HilfeRegeln.StandGesucht,
                EroeffnetAm = zeitpunkt,
                StandGeaendertAm = zeitpunkt,
                Hinweis = hinweis
            });
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Erfolg, id, Neu: true);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Gleichzeitiger zweiter Eroeffnungsversuch: dasselbe Hilfegesuch liefern.
            var nachgeholt = await _hilfegesuche.LesenJeBeitragAsync(beitragId);
            return nachgeholt is null
                ? new HilfeAblaufErgebnis(HilfeAblaufStatus.Konflikt)
                : new HilfeAblaufErgebnis(HilfeAblaufStatus.Erfolg, nachgeholt.HilfegesuchId, Neu: false);
        }
    }

    /// <summary>Setzt den Stand auf `hilfe_gefunden` (nur die suchende Person).</summary>
    public Task<HilfeAblaufErgebnis> HilfeGefundenAsync(
        Guid hilfegesuchId,
        Guid kontoId,
        DateTimeOffset? jetzt = null) =>
        StandSetzenAsync(hilfegesuchId, kontoId, HilfeRegeln.StandHilfeGefunden, jetzt);

    /// <summary>Setzt den Stand auf `erledigt` (nur die suchende Person); `geschlossen_am` wird gesetzt.</summary>
    public Task<HilfeAblaufErgebnis> ErledigenAsync(
        Guid hilfegesuchId,
        Guid kontoId,
        DateTimeOffset? jetzt = null) =>
        StandSetzenAsync(hilfegesuchId, kontoId, HilfeRegeln.StandErledigt, jetzt);

    /// <summary>Oeffnet ein erledigtes Hilfegesuch wieder (nur die suchende Person).</summary>
    public async Task<HilfeAblaufErgebnis> WiedereroeffnenAsync(
        Guid hilfegesuchId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var hilfegesuch = await _hilfegesuche.LesenAsync(hilfegesuchId);
        if (hilfegesuch is null)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.NichtGefunden);
        }

        if (hilfegesuch.SuchendeKontoId != kontoId || hilfegesuch.Stand != HilfeRegeln.StandErledigt)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen, hilfegesuchId);
        }

        return await StandSetzenAsync(hilfegesuchId, kontoId, HilfeRegeln.StandGesucht, jetzt);
    }

    /// <summary>Nimmt `hilfe_gefunden` zurueck auf `gesucht` (nur die suchende Person).</summary>
    public async Task<HilfeAblaufErgebnis> RuecknahmeAsync(
        Guid hilfegesuchId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var hilfegesuch = await _hilfegesuche.LesenAsync(hilfegesuchId);
        if (hilfegesuch is null)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.NichtGefunden);
        }

        if (hilfegesuch.SuchendeKontoId != kontoId || hilfegesuch.Stand != HilfeRegeln.StandHilfeGefunden)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen, hilfegesuchId);
        }

        return await StandSetzenAsync(hilfegesuchId, kontoId, HilfeRegeln.StandGesucht, jetzt);
    }

    private async Task<HilfeAblaufErgebnis> StandSetzenAsync(
        Guid hilfegesuchId,
        Guid kontoId,
        string nachStand,
        DateTimeOffset? jetzt)
    {
        var hilfegesuch = await _hilfegesuche.LesenAsync(hilfegesuchId);
        if (hilfegesuch is null)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.NichtGefunden);
        }

        if (hilfegesuch.SuchendeKontoId != kontoId)
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen, hilfegesuchId);
        }

        if (!HilfeRegeln.IstUebergangErlaubt(hilfegesuch.Stand, nachStand))
        {
            return new HilfeAblaufErgebnis(HilfeAblaufStatus.Abgewiesen, hilfegesuchId);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        var geschlossenAm = nachStand == HilfeRegeln.StandErledigt ? zeitpunkt : (DateTimeOffset?)null;
        var wiedereroeffnetAm = hilfegesuch.Stand == HilfeRegeln.StandErledigt
            && nachStand == HilfeRegeln.StandGesucht
                ? zeitpunkt
                : (DateTimeOffset?)null;

        var gesetzt = await _hilfegesuche.StandSetzenAsync(
            hilfegesuchId,
            hilfegesuch.Stand,
            nachStand,
            zeitpunkt,
            geschlossenAm,
            wiedereroeffnetAm);
        return new HilfeAblaufErgebnis(
            gesetzt ? HilfeAblaufStatus.Erfolg : HilfeAblaufStatus.Konflikt, hilfegesuchId);
    }
}
