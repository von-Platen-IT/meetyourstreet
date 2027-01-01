using ItKuemmerer.Rwi.Core.Ableitung;

namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>
/// Kennungen der anwendungsinternen Knoten aus mys (datastructure.md § 59.5, MYS-13-02A):
/// <c>UUIDv5(Kennung.Namensraum, "anwendung:mys|SCHLUESSEL")</c>.
/// </summary>
public static class KnotenKennung
{
    private const string KennungAnwendung = "anwendung:mys|";

    /// <summary>Knoten eines Kontos: <c>mys|konto:ID</c>.</summary>
    public static Guid Konto(Guid kontoId)
        => Uuid5.Bilden(Kennung.Namensraum, KennungAnwendung + "konto:" + kontoId.ToString("D"));

    /// <summary>Knoten eines Ortes: <c>mys|ort:ID</c>.</summary>
    public static Guid Ort(Guid ortId)
        => Uuid5.Bilden(Kennung.Namensraum, KennungAnwendung + "ort:" + ortId.ToString("D"));

    /// <summary>Knoten eines Themas: <c>mys|thema:TAG</c> (Tag wie gespeichert, klein, ohne <c>#</c>).</summary>
    public static Guid Thema(string tag)
        => Uuid5.Bilden(Kennung.Namensraum, KennungAnwendung + "thema:" + tag);
}
