using System.Security.Cryptography;
using System.Text;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Erzeugt und hasht Bestaetigungs-Token und Sitzungsschluessel.
/// Token und Schluessel werden nie im Klartext gespeichert (datastructure.md Teil 2 § 15, § 16).
/// </summary>
public static class TokenHasher
{
    public static string ErzeugeToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Hashe(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new ArgumentException("Token darf nicht leer sein.", nameof(token));
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
