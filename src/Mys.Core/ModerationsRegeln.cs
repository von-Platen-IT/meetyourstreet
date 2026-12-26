namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Regeln fuer die Moderation (datastructure.md Teil 4 § 43; M26; E-MYS-25).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class ModerationsRegeln
{
    public const string EntscheidungAusblenden = "ausblenden";
    public const string EntscheidungSperren = "sperren";
    public const string EntscheidungKeineMassnahme = "keine_massnahme";

    public const string RolleModerator = "moderator";

    /// <summary>Ausblendgrund: die lesende Person hat das Verfasser-Konto blockiert (M25).</summary>
    public const string AusblendgrundBlockiert = "blockiert";

    /// <summary>Ausblendgrund: eine aktive Moderationsentscheidung blendet den Inhalt aus (M26).</summary>
    public const string AusblendgrundModeriert = "moderiert";

    public static bool IstEntscheidung(string? entscheidung) =>
        entscheidung is EntscheidungAusblenden or EntscheidungSperren or EntscheidungKeineMassnahme;

    public static bool IstModeratorRolle(string? rollenname) =>
        string.Equals(rollenname, RolleModerator, StringComparison.Ordinal);

    public static bool IstAusblendgrund(string? grund) =>
        grund is AusblendgrundBlockiert or AusblendgrundModeriert;

    /// <summary>Ziel-Art, die moderativ ausgeblendet werden kann (M26).</summary>
    public static bool IstModerationsZielArt(string? art) => MeldeRegeln.IstZielArt(art);

    /// <summary>
    /// Reine Sichtbarkeitsregel fuer den gemeinsamen Raum (M25, M26; E-MYS-26):
    /// sichtbar, solange weder blockiert noch moderativ ausgeblendet.
    /// </summary>
    public static bool IstSichtbar(bool blockiert, bool moderiert) => !blockiert && !moderiert;
}
