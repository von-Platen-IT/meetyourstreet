namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Reine Regeln der PLZ-Zuordnung (datastructure.md § 4, § 7, ORT-10).
/// </summary>
public static class PlzZuordnung
{
    public const string StatusAutomatisch = "automatisch";
    public const string StatusManuell = "manuell";
    public const string StatusOffen = "offen";

    /// <summary>Objekttypen, die als Siedlung fuer die PLZ-Zuordnung gelten (ORT-10).</summary>
    public static readonly IReadOnlySet<string> SiedlungsTypen = new HashSet<string>(StringComparer.Ordinal)
    {
        "PPL", "PPLA", "PPLA2", "PPLA3", "PPLA4", "PPLX"
    };

    /// <summary>Genau ein Treffer wird automatisch zugeordnet; keiner oder mehrere bleiben offen.</summary>
    public static string Entscheide(int anzahlKandidaten)
    {
        return anzahlKandidaten == 1 ? StatusAutomatisch : StatusOffen;
    }

    /// <summary>Die PLZ-Quelle legt nie einen Ort an (datastructure.md § 4).</summary>
    public static bool DarfOrtAnlegen(string quelle)
    {
        return !string.Equals(quelle, "geonames-zip", StringComparison.Ordinal);
    }

    /// <summary>Passt ein Ort als Siedlung fuer die PLZ-Zuordnung (ORT-10)?</summary>
    public static bool IstSiedlung(string? featureClass, string? featureCode)
    {
        return string.Equals(featureClass, "P", StringComparison.Ordinal)
            && featureCode is not null
            && SiedlungsTypen.Contains(featureCode);
    }
}
