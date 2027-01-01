using System.Security.Cryptography;
using System.Text;

namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>
/// UUIDv5 nach RFC 4122 mit SHA-1, dieselbe Rechnung wie das RWI-Paket. Das eingebundene
/// Paket 0.1.0 kennt <c>Kennung.AusAnwendung</c> nicht; deshalb steht die Rechnung hier an
/// einer Stelle und wird von <see cref="VerhaeltnisKennung"/> und <see cref="KnotenKennung"/>
/// gemeinsam genutzt (MYS-13-02A).
/// </summary>
internal static class Uuid5
{
    public static Guid Bilden(Guid namensraum, string name)
    {
        Span<byte> namensraumBytes = stackalloc byte[16];
        namensraum.TryWriteBytes(namensraumBytes, bigEndian: true, out _);

        var nameBytes = Encoding.UTF8.GetBytes(name);
        var eingabe = new byte[16 + nameBytes.Length];
        namensraumBytes.CopyTo(eingabe);
        nameBytes.CopyTo(eingabe, 16);

        Span<byte> hash = stackalloc byte[20];
        SHA1.HashData(eingabe, hash);

        Span<byte> uuidBytes = stackalloc byte[16];
        hash[..16].CopyTo(uuidBytes);
        uuidBytes[6] = (byte)((uuidBytes[6] & 0x0F) | 0x50);
        uuidBytes[8] = (byte)((uuidBytes[8] & 0x3F) | 0x80);

        return new Guid(uuidBytes, bigEndian: true);
    }
}
