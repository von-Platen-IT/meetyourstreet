namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands- und Uebergangsregeln des Beitrags (datastructure.md Teil 3 § 26, § 30; M06, M09, ZM5).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class BeitragRegeln
{
    public const string ZustandEntwurf = "entwurf";
    public const string ZustandUnveroeffentlicht = "unveroeffentlicht";
    public const string ZustandVeroeffentlicht = "veroeffentlicht";
    public const string ZustandWiderrufen = "widerrufen";
    public const string ZustandGeloescht = "geloescht";

    public const string VeroeffentlichungsStatusNichtIndexiert = "nicht_indexiert";
    public const string VeroeffentlichungsStatusIndexiert = "indexiert";
    public const string VeroeffentlichungsStatusVeroeffentlicht = "veroeffentlicht";
    public const string VeroeffentlichungsStatusFehlgeschlagen = "fehlgeschlagen";

    public const string WiderrufStatusNichtErforderlich = "nicht_erforderlich";
    public const string WiderrufStatusAusstehend = "ausstehend";
    public const string WiderrufStatusBestaetigt = "bestaetigt";
    public const string WiderrufStatusFehlgeschlagen = "fehlgeschlagen";

    /// <summary>Textlaenge 10-2.000 Zeichen (M06).</summary>
    public const int TextMindestlaenge = 10;
    public const int TextHoechstlaenge = 2000;

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandEntwurf or ZustandUnveroeffentlicht or ZustandVeroeffentlicht
            or ZustandWiderrufen or ZustandGeloescht;

    public static bool IstVeroeffentlichungsStatus(string? status) =>
        status is VeroeffentlichungsStatusNichtIndexiert or VeroeffentlichungsStatusIndexiert
            or VeroeffentlichungsStatusVeroeffentlicht or VeroeffentlichungsStatusFehlgeschlagen;

    public static bool IstWiderrufStatus(string? status) =>
        status is WiderrufStatusNichtErforderlich or WiderrufStatusAusstehend
            or WiderrufStatusBestaetigt or WiderrufStatusFehlgeschlagen;

    public static bool IstTextGueltig(string? text) =>
        text is not null && text.Length >= TextMindestlaenge && text.Length <= TextHoechstlaenge;

    /// <summary>Bei widerrufen und geloescht werden Text und Verfasserzuordnung geleert (M09, ZM5).</summary>
    public static bool BrauchtInhalt(string? zustand) =>
        zustand is not ZustandWiderrufen and not ZustandGeloescht;

    /// <summary>
    /// Erlaubte Zustandsuebergaenge nach datastructure.md § 30.
    /// entwurf/unveroeffentlicht -> veroeffentlicht; veroeffentlicht -> widerrufen; widerrufen -> geloescht.
    /// Widerruf und Loeschung sind aus jedem nicht abgeschlossenen Zustand moeglich.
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
            ZustandEntwurf => nach is ZustandUnveroeffentlicht or ZustandWiderrufen or ZustandGeloescht,
            ZustandUnveroeffentlicht => nach is ZustandVeroeffentlicht or ZustandWiderrufen or ZustandGeloescht,
            ZustandVeroeffentlicht => nach is ZustandWiderrufen or ZustandGeloescht,
            ZustandWiderrufen => nach is ZustandGeloescht,
            ZustandGeloescht => false,
            _ => false
        };
    }
}
