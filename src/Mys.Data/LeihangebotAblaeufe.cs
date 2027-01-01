using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum LeihangebotAblaufStatus
{
    Erfolg,
    NichtGefunden,
    KeinRecht,
    Ungueltig
}

public sealed record LeihangebotAblaufErgebnis(
    LeihangebotAblaufStatus Status,
    Guid? LeihangebotId = null,
    bool Neu = false);

/// <summary>
/// Faehigkeiten und Leihangebote nach M40 (datastructure.md § 58; E-MYS-175).
/// Regeln getrennt von SQL (Muster HilfeAblaeufe). Kein Endpunkt, kein RWI-Aufruf.
/// </summary>
public sealed class LeihangebotAblaeufe
{
    public const string ArtFaehigkeit = "faehigkeit";
    public const string ArtLeihe = "leihe";
    public const string StandAngeboten = "angeboten";
    public const string StandZurueckgezogen = "zurueckgezogen";

    private readonly LeihangebotRepository _leihangebote;
    private readonly BeitragRepository _beitraege;

    public LeihangebotAblaeufe(LeihangebotRepository leihangebote, BeitragRepository beitraege)
    {
        _leihangebote = leihangebote;
        _beitraege = beitraege;
    }

    public static bool IstArt(string? art) =>
        art is ArtFaehigkeit or ArtLeihe;

    public static bool IstGegenstandGueltig(string? gegenstand)
    {
        var getrimmt = gegenstand?.Trim();
        return getrimmt is not null && getrimmt.Length is >= 3 and <= 80;
    }

    /// <summary>
    /// Legt ein Leihangebot nur aus einem eigenen, veroeffentlichten Beitrag an.
    /// Ein zweiter Aufruf zum selben Beitrag liefert die bestehende Zeile (Neu = false).
    /// </summary>
    public async Task<LeihangebotAblaufErgebnis> AnlegenAsync(
        Guid beitragId,
        Guid kontoId,
        string? art,
        string? gegenstand,
        DateTimeOffset? jetzt = null)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != kontoId
            || beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.KeinRecht);
        }

        if (!IstArt(art) || !IstGegenstandGueltig(gegenstand))
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.Ungueltig);
        }

        var (eintrag, neu) = await _leihangebote.AnlegenAsync(new LeihangebotEintrag
        {
            BeitragId = beitragId,
            AnbietendeKontoId = kontoId,
            Art = art!,
            Gegenstand = gegenstand!.Trim(),
            Stand = StandAngeboten,
            AngebotenAm = jetzt ?? DateTimeOffset.UtcNow
        });
        return new LeihangebotAblaufErgebnis(
            LeihangebotAblaufStatus.Erfolg, eintrag.LeihangebotId, neu);
    }

    /// <summary>
    /// Zieht ein eigenes Angebot zurueck; bereits zurueckgezogen gilt als Erfolg (idempotent).
    /// </summary>
    public async Task<LeihangebotAblaufErgebnis> ZurueckziehenAsync(
        Guid leihangebotId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var vorhanden = await _leihangebote.LesenAsync(leihangebotId);
        if (vorhanden is null)
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.NichtGefunden);
        }

        if (vorhanden.AnbietendeKontoId != kontoId)
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.KeinRecht, leihangebotId);
        }

        if (vorhanden.Stand == StandZurueckgezogen)
        {
            return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.Erfolg, leihangebotId);
        }

        await _leihangebote.ZurueckziehenAsync(
            leihangebotId, kontoId, jetzt ?? DateTimeOffset.UtcNow);
        return new LeihangebotAblaufErgebnis(LeihangebotAblaufStatus.Erfolg, leihangebotId);
    }
}
