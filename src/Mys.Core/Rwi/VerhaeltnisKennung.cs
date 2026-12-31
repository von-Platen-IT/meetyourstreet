using System.Security.Cryptography;
using System.Text;
using ItKuemmerer.Rwi.Core.Ableitung;

namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>
/// Rechnet die Kennung eines Kommentarverhältnisses nach Z4:
/// <c>UUIDv5(Kennung.Namensraum, "anwendung:mys|verhaeltnis:kommentar:elternbeitrag_id")</c>.
/// <c>Kennung.AusAnwendung</c> fehlt im eingebundenen Paket 0.1.0; deshalb rechnet mys die UUIDv5
/// selbst, mit derselben Rechnung wie das RWI-Paket.
/// </summary>
public static class VerhaeltnisKennung
{
    private const string KennungAnwendung = "anwendung:";

    /// <summary>Kennung des Kommentarverhältnisses zu einem Elternbeitrag.</summary>
    public static Guid Kommentar(Guid elternbeitragId)
    {
        var schluessel = "verhaeltnis:kommentar:" + elternbeitragId.ToString("D");
        return UuidV5(Kennung.Namensraum, KennungAnwendung + "mys|" + schluessel);
    }

    private static Guid UuidV5(Guid namensraum, string name)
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
