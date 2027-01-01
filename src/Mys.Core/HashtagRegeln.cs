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
                if (char.IsLetterOrDigit(zeichen))
                {
                    tag.Append(char.ToLowerInvariant(zeichen));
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
