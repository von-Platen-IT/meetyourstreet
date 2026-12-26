using Microsoft.AspNetCore.Identity;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Passwort-Hashing ueber das etablierte ASP.NET-Core-Verfahren (PasswordHasher).
/// Nur fuer betriebsart = eigenstaendig (datastructure.md Teil 2 § 14, § 20).
/// </summary>
public static class PasswortHasher
{
    private static readonly PasswordHasher<object> Hasher = new();

    public static string Hashe(string passwort)
    {
        if (string.IsNullOrEmpty(passwort))
        {
            throw new ArgumentException("Passwort darf nicht leer sein.", nameof(passwort));
        }

        return Hasher.HashPassword(new object(), passwort);
    }

    public static bool Pruefe(string? hash, string? passwort)
    {
        if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(passwort))
        {
            return false;
        }

        var ergebnis = Hasher.VerifyHashedPassword(new object(), hash, passwort);
        return ergebnis is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
