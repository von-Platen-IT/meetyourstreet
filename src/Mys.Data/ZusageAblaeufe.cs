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

public sealed record ZusageListenEintrag(
    ZusageEintrag Zusage,
    string? Anzeigename);

public sealed record ZusagelisteErgebnis(
    ZusageAblaufStatus Status,
    IReadOnlyList<ZusageListenEintrag> Zusagen);

/// <summary>
/// Zusagen nach M32 (datastructure.md Teil 4 § 41).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf; eine Zusage ist kein Beitritt.
/// </summary>
public sealed class ZusageAblaeufe
{
    private readonly ZusageRepository _zusagen;
    private readonly BeitragRepository _beitraege;
    private readonly KontoRepository? _konten;

    public ZusageAblaeufe(
        ZusageRepository zusagen,
        BeitragRepository beitraege,
        KontoRepository? konten = null)
    {
        _zusagen = zusagen;
        _beitraege = beitraege;
        _konten = konten;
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
            return new ZusagelisteErgebnis(ZusageAblaufStatus.NichtGefunden, Array.Empty<ZusageListenEintrag>());
        }

        if (!ZusageRegeln.DarfZusagelisteLesen(beitrag.VerfasserKontoId, leserKontoId))
        {
            return new ZusagelisteErgebnis(ZusageAblaufStatus.Abgewiesen, Array.Empty<ZusageListenEintrag>());
        }

        var liste = await _zusagen.ZusagelisteAsync(beitragId);
        var eintraege = new List<ZusageListenEintrag>(liste.Count);
        foreach (var zusage in liste)
        {
            eintraege.Add(new ZusageListenEintrag(zusage, await AnzeigenameAsync(zusage.KontoId)));
        }

        return new ZusagelisteErgebnis(ZusageAblaufStatus.Erfolg, eintraege);
    }

    private async Task<string?> AnzeigenameAsync(Guid kontoId)
    {
        if (_konten is null || kontoId == Guid.Empty)
        {
            return null;
        }

        var konto = await _konten.LadenAsync(kontoId);
        return konto?.Anzeigename;
    }
}
