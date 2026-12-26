namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands-, Rollen- und Zugriffsregeln fuer Initiative und Mitgliedschaft
/// (datastructure.md Teil 4 § 40; M33, M37).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// Eine Zusage (M32) ist kein Beitritt und oeffnet weder Mitgliedschaft noch Gruppenraum.
/// </summary>
public static class InitiativeRegeln
{
    public const string ZustandAktiv = "aktiv";
    public const string ZustandAbgeschlossen = "abgeschlossen";
    public const string ZustandGeschlossen = "geschlossen";

    public const string RolleMitglied = "mitglied";
    public const string RolleLeitung = "leitung";

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandAktiv or ZustandAbgeschlossen or ZustandGeschlossen;

    public static bool IstRolle(string? rolle) =>
        rolle is RolleMitglied or RolleLeitung;

    /// <summary>
    /// Erlaubte Uebergaenge (M33, M37):
    /// aktiv -> abgeschlossen/geschlossen; abgeschlossen -> aktiv (Weiterfuehren)/geschlossen;
    /// geschlossen ist endgueltig.
    /// </summary>
    public static bool IstUebergangErlaubt(string? von, string? nach)
    {
        if (!IstZustand(von) || !IstZustand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            ZustandAktiv => nach is ZustandAbgeschlossen or ZustandGeschlossen,
            ZustandAbgeschlossen => nach is ZustandAktiv or ZustandGeschlossen,
            _ => false
        };
    }

    /// <summary>Titel und Ziel sind nicht leer (datastructure.md § 40).</summary>
    public static bool TitelZielGueltig(string? titel, string? ziel) =>
        !string.IsNullOrWhiteSpace(titel) && !string.IsNullOrWhiteSpace(ziel);

    /// <summary>Nur eine aktive Initiative nimmt neue Mitglieder auf (M33, M37).</summary>
    public static bool NimmtNeueMitgliederAn(string? zustand) =>
        zustand == ZustandAktiv;

    /// <summary>
    /// Lesen und Schreiben im Gruppenraum nur bei aktiver Mitgliedschaft (gueltig_bis leer)
    /// und nicht geschlossener Initiative (M33). Eine Zusage ist kein Beitritt (M32).
    /// </summary>
    public static bool DarfLesenUndSchreiben(string? zustand, DateTimeOffset? mitgliedGueltigBis) =>
        zustand != ZustandGeschlossen && mitgliedGueltigBis is null;

    /// <summary>Leitung nur mit der Rolle `leitung` (M33).</summary>
    public static bool DarfLeitung(string? rolle) =>
        rolle == RolleLeitung;

    /// <summary>Leitung ist nur gueltig, solange die Mitgliedschaft aktiv ist (gueltig_bis leer).</summary>
    public static bool LeitungGueltig(string? rolle, DateTimeOffset? mitgliedGueltigBis) =>
        rolle == RolleLeitung && mitgliedGueltigBis is null;
}
