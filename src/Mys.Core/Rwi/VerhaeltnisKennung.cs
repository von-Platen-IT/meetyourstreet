using ItKuemmerer.Rwi.Core.Ableitung;

namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>
/// Rechnet die Kennungen der RWI-Verhältnisse aus mys nach Z4:
/// <c>UUIDv5(Kennung.Namensraum, "anwendung:mys|verhaeltnis:ART:BEZUG")</c>.
/// <c>Kennung.AusAnwendung</c> fehlt im eingebundenen Paket 0.1.0; deshalb rechnet mys die UUIDv5
/// selbst, mit derselben Rechnung wie das RWI-Paket (gemeinsam in <see cref="Uuid5"/>).
/// </summary>
public static class VerhaeltnisKennung
{
    private const string KennungAnwendung = "anwendung:mys|";

    /// <summary>Kennung des Kommentarverhältnisses zu einem Elternbeitrag.</summary>
    public static Guid Kommentar(Guid elternbeitragId)
        => Bilden("verhaeltnis:kommentar:" + elternbeitragId.ToString("D"));

    /// <summary>Kennung des Verfasser-Verhältnisses eines Beitrags (MYS-13-02A).</summary>
    public static Guid Verfasser(Guid beitragId)
        => Bilden("verhaeltnis:verfasser:" + beitragId.ToString("D"));

    /// <summary>Kennung des Standort-Verhältnisses eines Beitrags (MYS-13-02A).</summary>
    public static Guid Standort(Guid beitragId)
        => Bilden("verhaeltnis:standort:" + beitragId.ToString("D"));

    /// <summary>Kennung des Thema-Verhältnisses eines Hashtags (MYS-13-02A).</summary>
    public static Guid Thema(string tag)
        => Bilden("verhaeltnis:thema:" + tag);

    /// <summary>Kennung des Mitgliedschafts-Verhältnisses einer Gruppe (MYS-13-06, Art 15).</summary>
    public static Guid MitgliedVon(Guid gruppeId)
        => Bilden("verhaeltnis:mitglied_von:" + gruppeId.ToString("D"));

    private static Guid Bilden(string schluessel)
        => Uuid5.Bilden(Kennung.Namensraum, KennungAnwendung + schluessel);
}
