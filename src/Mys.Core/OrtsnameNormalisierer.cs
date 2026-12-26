using System.Globalization;
using System.Text;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Normalisiert Ortsnamen fuer Suche und Zusammenfuehrung (datastructure.md § 3, § 7).
/// Reine Regel ohne Datenbank.
/// </summary>
public static class OrtsnameNormalisierer
{
    public static string Normalisiere(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var zerlegt = name.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(zerlegt.Length);
        foreach (var zeichen in zerlegt)
        {
            var kategorie = CharUnicodeInfo.GetUnicodeCategory(zeichen);
            if (kategorie == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(zeichen);
        }

        var ohneDiakritika = builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        ohneDiakritika = ohneDiakritika
            .Replace("ß", "ss", StringComparison.Ordinal)
            .Replace("ø", "o", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal)
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("ł", "l", StringComparison.Ordinal)
            .Replace("đ", "d", StringComparison.Ordinal);

        var teile = ohneDiakritika.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', teile);
    }
}
