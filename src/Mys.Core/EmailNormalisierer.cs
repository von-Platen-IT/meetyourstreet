using System.Globalization;
using System.Text;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Normalisiert E-Mail-Adressen fuer Anmeldung und Eindeutigkeit (datastructure.md Teil 2 § 14).
/// Reine Regel ohne Datenbank.
/// </summary>
public static class EmailNormalisierer
{
    public static string Normalisiere(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var zerlegt = email.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(zerlegt.Length);
        foreach (var zeichen in zerlegt)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(zeichen) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(zeichen);
        }

        var ohneDiakritika = builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        return ohneDiakritika
            .Replace("ß", "ss", StringComparison.Ordinal)
            .Replace("ø", "o", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal)
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("ł", "l", StringComparison.Ordinal)
            .Replace("đ", "d", StringComparison.Ordinal);
    }
}
