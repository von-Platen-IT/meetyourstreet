namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Regeln für Gruppen (MYS-13-06, datastructure.md § 59.4, E-MYS-185): Sichtbarkeiten,
/// Namensprüfung und Namensnormierung. Reine Kernregeln, keine Datenbank, keine Oberfläche (V2).
/// </summary>
public static class GruppenRegeln
{
    public const string SichtbarkeitOeffentlichKommentierbar = "oeffentlich_kommentierbar";
    public const string SichtbarkeitOeffentlichLesbar = "oeffentlich_lesbar";
    public const string SichtbarkeitPrivat = "privat";

    public const string RolleErsteller = "ersteller";
    public const string RolleModerator = "moderator";
    public const string RolleMitglied = "mitglied";

    public const int NameMinLaenge = 3;
    public const int NameMaxLaenge = 80;

    public static bool IstSichtbarkeit(string? wert) =>
        wert is SichtbarkeitOeffentlichKommentierbar
            or SichtbarkeitOeffentlichLesbar
            or SichtbarkeitPrivat;

    public static bool IstRolle(string? wert) =>
        wert is RolleErsteller or RolleModerator or RolleMitglied;

    /// <summary>Name 3–80 Zeichen nach Trim, keine reinen Leerzeichen.</summary>
    public static bool IstNameGueltig(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        var getrimmt = name.Trim();
        return getrimmt.Length >= NameMinLaenge && getrimmt.Length <= NameMaxLaenge;
    }

    /// <summary>
    /// <c>name_norm</c> = <c>lower(trim(name))</c> mit zusammengezogenen Leerzeichen; Umlaute
    /// bleiben, wie sie sind. Dieselbe Regel im Dienst, nicht in der Datenbank.
    /// </summary>
    public static string NormalisiereName(string name)
    {
        var getrimmt = name.Trim();
        var teile = getrimmt.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', teile).ToLowerInvariant();
    }

    /// <summary>Öffentliche Gruppe (nicht privat) — auffindbar und namensgeschützt.</summary>
    public static bool IstOeffentlich(string? sichtbarkeit) =>
        sichtbarkeit is SichtbarkeitOeffentlichKommentierbar or SichtbarkeitOeffentlichLesbar;

    /// <summary>Jedes Konto mit bestätigtem Ort darf in einer öffentlich-kommentierbaren Gruppe schreiben.</summary>
    public static bool DarfJederSchreiben(string? sichtbarkeit) =>
        sichtbarkeit == SichtbarkeitOeffentlichKommentierbar;
}
