namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Regeln des freien Themas (datastructure.md § 27; M14; E-MYS-73).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class ThemaRegeln
{
    public const int Mindestlaenge = 2;
    public const int Hoechstlaenge = 60;

    public const string ZustandAktiv = "aktiv";
    public const string ZustandGeloescht = "geloescht";

    /// <summary>
    /// Normalisierter Name fuer <c>thema.name_normalisiert</c>: Trimmen, Mehrfach-Leerzeichen
    /// zu einem Leerzeichen, kleingeschrieben (E-MYS-73); ss/ß werden gleich behandelt, damit
    /// „Straßenlaterne“ und „strassenlaterne“ dasselbe Thema treffen.
    /// </summary>
    public static string Normalisiere(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        return Anzeigeform(name).ToLowerInvariant().Replace("ß", "ss");
    }

    /// <summary>
    /// Anzeigeform des Namens: Trimmen und Mehrfach-Leerzeichen zu einem Leerzeichen.
    /// </summary>
    public static string Anzeigeform(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var teile = name.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', teile);
    }

    /// <summary>2 bis 60 Zeichen nach Trimmen (E-MYS-73).</summary>
    public static bool IstGueltig(string? name)
    {
        if (name is null)
        {
            return false;
        }

        var getrimmt = name.Trim();
        return getrimmt.Length >= Mindestlaenge && getrimmt.Length <= Hoechstlaenge;
    }
}
