namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class SitzungEintrag
{
    public Guid SitzungId { get; set; }
    public Guid KontoId { get; set; }
    public string SchluesselHash { get; set; } = string.Empty;
    public string? GeraetKennung { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset ZuletztGesehenAm { get; set; }
    public DateTimeOffset GueltigBis { get; set; }
    public DateTimeOffset? WiderrufenAm { get; set; }
    public string? WiderrufenGrund { get; set; }
}
