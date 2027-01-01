using System.Text;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Hashtag-Regel (E-MYS-184, datastructure.md § 59.2): <c>#wort</c> im Text, normiert auf
/// Kleinbuchstaben und nur Buchstaben/Ziffern, hoechstens fuenf je Beitrag. Reine Funktion
/// ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class HashtagRegeln
{
    /// <summary>Hoechstens fuenf Hashtags je Beitrag (E-MYS-184).</summary>
    public const int Hoechstens = 5;

    /// <summary>Hoechstens 50 Zeichen nach der Normierung (E-MYS-184, MYS-13-03).</summary>
    public const int HoechstensZeichen = 50;

    /// <summary>
    /// Gemeinsame Zeichenregel fuer <see cref="AusText"/> und <see cref="Normiere"/>:
    /// nur Buchstaben und Ziffern zaehlen, klein geschrieben.
    /// </summary>
    private static bool IstTagZeichen(char zeichen) => char.IsLetterOrDigit(zeichen);

    private static char Klein(char zeichen) => char.ToLowerInvariant(zeichen);

    /// <summary>
    /// Normiert einen Tag (E-MYS-184, MYS-13-03): alle Zeichen ausser Buchstaben und Ziffern
    /// werden entfernt (nicht als Trenner benutzt), das Ergebnis ist klein geschrieben.
    /// Leerer Rest oder mehr als 50 Zeichen gilt als unbrauchbar (<c>null</c>).
    /// </summary>
    public static string? Normiere(string? wert)
    {
        if (string.IsNullOrEmpty(wert))
        {
            return null;
        }

        var rest = new StringBuilder(wert.Length);
        foreach (var zeichen in wert)
        {
            if (IstTagZeichen(zeichen))
            {
                rest.Append(Klein(zeichen));
            }
        }

        if (rest.Length == 0 || rest.Length > HoechstensZeichen)
        {
            return null;
        }

        return rest.ToString();
    }

    /// <summary>
    /// Liest die Hashtags aus dem Text. Ein <c>#</c> beginnt ein Tag; Buchstaben und Ziffern
    /// werden klein geschrieben uebernommen, jedes andere Zeichen trennt das Wort. Leere Tags
    /// fallen weg, Dubletten werden zusammengefasst, weitere Tags stillschweigend ignoriert.
    /// </summary>
    public static IReadOnlyList<string> AusText(string? text)
    {
        var ergebnis = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return ergebnis;
        }

        var tag = new StringBuilder();
        var imTag = false;

        void Abschliessen()
        {
            if (imTag && tag.Length > 0)
            {
                var wert = tag.ToString();
                if (!ergebnis.Contains(wert) && ergebnis.Count < Hoechstens)
                {
                    ergebnis.Add(wert);
                }
            }

            tag.Clear();
            imTag = false;
        }

        foreach (var zeichen in text)
        {
            if (zeichen == '#')
            {
                Abschliessen();
                imTag = true;
            }
            else if (imTag)
            {
                if (IstTagZeichen(zeichen))
                {
                    tag.Append(Klein(zeichen));
                }
                else
                {
                    Abschliessen();
                }
            }
        }

        Abschliessen();
        return ergebnis;
    }
}
