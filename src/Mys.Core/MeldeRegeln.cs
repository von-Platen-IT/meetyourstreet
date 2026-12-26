namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands- und Uebergangsregeln fuer Meldung und Sperre
/// (datastructure.md Teil 4 § 43; M25, M27; E-MYS-23, E-MYS-24).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class MeldeRegeln
{
    public const string ZielArtBeitrag = "beitrag";
    public const string ZielArtNachricht = "nachricht";
    public const string ZielArtKontaktanfrage = "kontaktanfrage";
    public const string ZielArtGruppe = "gruppe";

    public const string MeldungOffen = "offen";
    public const string MeldungGeprueft = "geprueft";
    public const string MeldungEntschieden = "entschieden";

    public static bool IstZielArt(string? art) =>
        art is ZielArtBeitrag or ZielArtNachricht or ZielArtKontaktanfrage or ZielArtGruppe;

    public static bool IstMeldungZustand(string? zustand) =>
        zustand is MeldungOffen or MeldungGeprueft or MeldungEntschieden;

    /// <summary>
    /// Erlaubte Uebergaenge der Meldung (E-MYS-23):
    /// offen -> geprueft -> entschieden und offen -> entschieden; entschieden ist endgueltig.
    /// </summary>
    public static bool IstMeldungUebergangErlaubt(string? von, string? nach)
    {
        if (!IstMeldungZustand(von) || !IstMeldungZustand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            MeldungOffen => nach is MeldungGeprueft or MeldungEntschieden,
            MeldungGeprueft => nach is MeldungEntschieden,
            _ => false
        };
    }

    /// <summary>Eine Sperre ist aktiv, solange gueltig_bis leer ist (E-MYS-24).</summary>
    public static bool IstSperreAktiv(DateTimeOffset? gueltigBis) => gueltigBis is null;

    /// <summary>Eine Sperre wirkt zweiseitig: eine aktive Sperre in eine Richtung blockiert beide (E-MYS-24).</summary>
    public static bool BlockiertSperre(Guid sperrerKontoId, Guid gesperrtesKontoId, Guid vonKontoId, Guid anKontoId) =>
        (sperrerKontoId == vonKontoId && gesperrtesKontoId == anKontoId)
        || (sperrerKontoId == anKontoId && gesperrtesKontoId == vonKontoId);
}
