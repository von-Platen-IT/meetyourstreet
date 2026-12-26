using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum ZusageAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden
}

public sealed record ZusageAblaufErgebnis(
    ZusageAblaufStatus Status,
    Guid? ZusageId = null,
    bool Neu = false);

public sealed record ZusagelisteErgebnis(
    ZusageAblaufStatus Status,
    IReadOnlyList<ZusageEintrag> Zusagen);

/// <summary>
/// Zusagen nach M32 (datastructure.md Teil 4 § 41).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf; eine Zusage ist kein Beitritt.
/// </summary>
public sealed class ZusageAblaeufe
{
    private readonly ZusageRepository _zusagen;
    private readonly BeitragRepository _beitraege;

    public ZusageAblaeufe(ZusageRepository zusagen, BeitragRepository beitraege)
    {
        _zusagen = zusagen;
        _beitraege = beitraege;
    }

    /// <summary>
    /// Sagt zu. Doppelte Betoetigung erzeugt keine zweite Zusage; erneutes Zusagen nach
    /// Ruecknahme reaktiviert dieselbe Zeile.
    /// </summary>
    public async Task<ZusageAblaufErgebnis> ZusagenAsync(
        Guid beitragId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new ZusageAblaufErgebnis(ZusageAblaufStatus.NichtGefunden);
        }

        var (zusageId, neu) = await _zusagen.ZusagenAsync(
            beitragId, kontoId, jetzt ?? DateTimeOffset.UtcNow);
        return new ZusageAblaufErgebnis(ZusageAblaufStatus.Erfolg, zusageId, neu);
    }

    /// <summary>Nimmt eine Zusage zurueck (zustand = zurueckgezogen).</summary>
    public async Task<ZusageAblaufErgebnis> ZuruecknehmenAsync(
        Guid beitragId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var vorhanden = await _zusagen.LesenJeBeitragUndKontoAsync(beitragId, kontoId);
        if (vorhanden is null)
        {
            return new ZusageAblaufErgebnis(ZusageAblaufStatus.NichtGefunden);
        }

        if (vorhanden.Zustand == ZusageRegeln.ZustandZugesagt)
        {
            await _zusagen.ZuruecknehmenAsync(beitragId, kontoId, jetzt ?? DateTimeOffset.UtcNow);
        }

        return new ZusageAblaufErgebnis(ZusageAblaufStatus.Erfolg, vorhanden.ZusageId);
    }

    /// <summary>
    /// Zusageliste eines Beitrags. Nur die Organisation (Verfasser des Beitrags) liest sie;
    /// ein Dritter wird abgewiesen.
    /// </summary>
    public async Task<ZusagelisteErgebnis> ZusagelisteAsync(Guid beitragId, Guid leserKontoId)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new ZusagelisteErgebnis(ZusageAblaufStatus.NichtGefunden, Array.Empty<ZusageEintrag>());
        }

        if (!ZusageRegeln.DarfZusagelisteLesen(beitrag.VerfasserKontoId, leserKontoId))
        {
            return new ZusagelisteErgebnis(ZusageAblaufStatus.Abgewiesen, Array.Empty<ZusageEintrag>());
        }

        var liste = await _zusagen.ZusagelisteAsync(beitragId);
        return new ZusagelisteErgebnis(ZusageAblaufStatus.Erfolg, liste);
    }
}
