namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Stands- und Uebergangsregeln fuer das Hilfegesuch (datastructure.md Teil 3 § 28, § 30; M34).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class HilfeRegeln
{
    public const string StandGesucht = "gesucht";
    public const string StandHilfeGefunden = "hilfe_gefunden";
    public const string StandErledigt = "erledigt";

    public static bool IstStand(string? stand) =>
        stand is StandGesucht or StandHilfeGefunden or StandErledigt;

    /// <summary>
    /// Erlaubte Uebergaenge (M34, datastructure.md § 30):
    /// gesucht -> hilfe_gefunden; hilfe_gefunden -> erledigt/gesucht (Ruecknahme);
    /// erledigt -> gesucht (Wiedereroeffnen).
    /// </summary>
    public static bool IstUebergangErlaubt(string? von, string? nach)
    {
        if (!IstStand(von) || !IstStand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            StandGesucht => nach is StandHilfeGefunden,
            StandHilfeGefunden => nach is StandErledigt or StandGesucht,
            StandErledigt => nach is StandGesucht,
            _ => false
        };
    }

    /// <summary>Nur `gesucht` erscheint in der offenen Liste (M34).</summary>
    public static bool ErscheintInOffenerListe(string? stand) =>
        stand == StandGesucht;
}
