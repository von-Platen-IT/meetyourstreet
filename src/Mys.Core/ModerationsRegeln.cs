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

    public static bool IstEntscheidung(string? entscheidung) =>
        entscheidung is EntscheidungAusblenden or EntscheidungSperren or EntscheidungKeineMassnahme;

    public static bool IstModeratorRolle(string? rollenname) =>
        string.Equals(rollenname, RolleModerator, StringComparison.Ordinal);
}
