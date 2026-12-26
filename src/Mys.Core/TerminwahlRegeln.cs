namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Regeln fuer die interne Terminwahl (datastructure.md Teil 4 § 42; M36, E-MYS-46).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// Stimmen bleiben intern; keine automatische Mehrheit und kein Quorum.
/// </summary>
public static class TerminwahlRegeln
{
    public const string ZustandOffen = "offen";
    public const string ZustandBestaetigt = "bestaetigt";
    public const string ZustandVerworfen = "verworfen";

    public const string StimmeJa = "ja";
    public const string StimmeNein = "nein";

    /// <summary>Die Leitung schlaegt mindestens zwei Zeiten vor (M36).</summary>
    public const int MinVorschlaege = 2;

    public static bool IstStimmeGueltig(string? stimme) =>
        stimme is StimmeJa or StimmeNein;

    /// <summary>Das Ende liegt nach dem Beginn und die Zeitzone ist eine gueltige IANA-Zeitzone (§ 42).</summary>
    public static bool IstVorschlagGueltig(string? zeitzone, DateTimeOffset beginn, DateTimeOffset ende) =>
        ende > beginn && TerminRegeln.IstZeitzoneGueltig(zeitzone);

    /// <summary>Stimmen nur bei offener Wahl (§ 42, § 30).</summary>
    public static bool NimmtStimmenAn(string? zustand) =>
        zustand == ZustandOffen;

    /// <summary>Bestaetigen nur bei offener Wahl (§ 42, § 30).</summary>
    public static bool KannBestaetigen(string? zustand) =>
        zustand == ZustandOffen;

    /// <summary>Freigeben nur bei bestaetigter Wahl (§ 42, M36).</summary>
    public static bool KannFreigeben(string? zustand) =>
        zustand == ZustandBestaetigt;
}
