namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Regeln fuer den oeffentlichen Ortskalender (datastructure.md Teil 3 § 29, § 30; M35).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class TerminRegeln
{
    public const string SichtbarkeitIntern = "intern";
    public const string SichtbarkeitOeffentlich = "oeffentlich";

    public const string ZustandGeplant = "geplant";
    public const string ZustandBestaetigt = "bestaetigt";
    public const string ZustandAbgesagt = "abgesagt";
    public const string ZustandVergangen = "vergangen";

    /// <summary>Titel nach Trim 1 bis 200 Zeichen (datastructure.md § 29).</summary>
    public static bool IstTitelGueltig(string? titel)
    {
        if (string.IsNullOrWhiteSpace(titel))
        {
            return false;
        }

        var getrimmt = titel.Trim();
        return getrimmt.Length is >= 1 and <= 200;
    }

    /// <summary>Das Ende liegt nach dem Beginn (datastructure.md § 29).</summary>
    public static bool IstZeitraumGueltig(DateTimeOffset beginn, DateTimeOffset ende) =>
        ende > beginn;

    /// <summary>
    /// Ganztags-Regel (datastructure.md § 29, BEITRAG-07, E-MYS-161): Bei ganztaegig liegt der
    /// Beginn in der Zeitzone genau auf 00:00 und das Ende genau auf 00:00 des folgenden
    /// Kalendertags; die Tageslaenge darf 23, 24 oder 25 Stunden betragen (Zeitumstellung).
    /// Ungueltige Zeitzone ergibt false ohne Ausnahme.
    /// </summary>
    public static bool IstGanztagsZeitraumGueltig(
        DateTimeOffset beginn, DateTimeOffset ende, string? zeitzone)
    {
        if (!IstZeitzoneGueltig(zeitzone))
        {
            return false;
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(zeitzone!);
        var beginnLokal = TimeZoneInfo.ConvertTime(beginn, tz);
        var endeLokal = TimeZoneInfo.ConvertTime(ende, tz);

        if (beginnLokal.TimeOfDay != TimeSpan.Zero || endeLokal.TimeOfDay != TimeSpan.Zero)
        {
            return false;
        }

        if (endeLokal.Date != beginnLokal.Date.AddDays(1))
        {
            return false;
        }

        var dauer = ende - beginn;
        return dauer >= TimeSpan.FromHours(23) && dauer <= TimeSpan.FromHours(25);
    }

    /// <summary>
    /// IANA-Zeitzone, nicht leer und ueber TimeZoneInfo aufloesbar; ungueltig ergibt false ohne Ausnahme.
    /// </summary>
    public static bool IstZeitzoneGueltig(string? zeitzone)
    {
        if (string.IsNullOrWhiteSpace(zeitzone))
        {
            return false;
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(zeitzone);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    public static bool IstSichtbarkeitGueltig(string? sichtbarkeit) =>
        sichtbarkeit is SichtbarkeitIntern or SichtbarkeitOeffentlich;

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandGeplant or ZustandBestaetigt or ZustandAbgesagt or ZustandVergangen;
}
