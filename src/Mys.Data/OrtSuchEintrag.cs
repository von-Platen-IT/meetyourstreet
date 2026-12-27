namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Reine Lesezeile eines Ortsuchtreffers samt unterscheidender Angaben
/// (PLZ-Liste, Landkreis, Region; E-MYS-125).
/// </summary>
public sealed class OrtSuchEintrag
{
    public Guid OrtId { get; set; }
    public string Land { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Landkreis { get; set; }
    public string? Region { get; set; }
    public string[] Plz { get; set; } = [];
}
