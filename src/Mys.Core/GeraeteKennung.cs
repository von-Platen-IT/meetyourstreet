namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Datensparsame Geraetekennung (KONTO-06, docs/entscheidungen.md).
/// Der Aufrufer liefert eine Kennung; gespeichert wird nur ein gekuerzter SHA-256-Wert.
/// Keine IP-Adresse, keine Rohdaten des Geraets.
/// </summary>
public static class GeraeteKennung
{
    /// <summary>Anzahl Hex-Zeichen des gekuerzten SHA-256-Werts (64 Bit).</summary>
    public const int Laenge = 16;

    public static string? Bilde(string? roh)
    {
        if (string.IsNullOrWhiteSpace(roh))
        {
            return null;
        }

        var hash = TokenHasher.Hashe(roh.Trim());
        return hash[..Laenge];
    }
}
