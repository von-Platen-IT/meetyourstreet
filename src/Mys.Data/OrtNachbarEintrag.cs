namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Reine Lesezeile eines Nachbarorts aus <c>ort_nachbar</c> samt Anzeigefeldern des Ziels
/// (datastructure.md § 5, § 9; E-MYS-53).
/// </summary>
public sealed class OrtNachbarEintrag
{
    public Guid OrtId { get; set; }
    public string Land { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int EntfernungM { get; set; }
    public int Rang { get; set; }
    public string? Landkreis { get; set; }
    public string? Region { get; set; }
    public string[] Plz { get; set; } = [];
}
