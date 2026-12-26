using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Sichtbarkeit im gemeinsamen Raum (M25, M26; E-MYS-26).
/// Fuehrt BeitragRepository und SperreRepository zusammen und liefert die Pinnwand
/// fuer eine lesende Person oder einen Gast (leserKontoId = null).
/// </summary>
public sealed class SichtbarkeitsAblaeufe
{
    private readonly BeitragRepository _beitraege;
    private readonly SperreRepository _sperren;

    public SichtbarkeitsAblaeufe(BeitragRepository beitraege, SperreRepository sperren)
    {
        _beitraege = beitraege;
        _sperren = sperren;
    }

    /// <summary>
    /// Pinnwand eines Ortes fuer die lesende Person bzw. einen Gast.
    /// Blockieren blendet nur fuer die blockierende Person aus; eine aktive
    /// Moderationsentscheidung ausblenden wirkt fuer alle (M25, M26).
    /// </summary>
    public Task<IReadOnlyList<BeitragEintrag>> PinnwandAsync(
        Guid ortId,
        Guid? leserKontoId,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        int limit) =>
        _beitraege.PinnwandAsync(ortId, vorVeroeffentlichtAm, vorBeitragId, limit, leserKontoId);

    /// <summary>Prueft, ob zwischen zwei Konten eine aktive Sperre in eine Richtung besteht.</summary>
    public Task<bool> IstBlockiertAsync(Guid vonKontoId, Guid anKontoId) =>
        _sperren.IstBlockiertAsync(vonKontoId, anKontoId);
}
