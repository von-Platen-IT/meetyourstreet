namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class BestaetigungEintrag
{
    public Guid BestaetigungId { get; set; }
    public Guid KontoId { get; set; }
    public Guid? OrtId { get; set; }
    public string Zweck { get; set; } = string.Empty;
    public string? Weg { get; set; }
    public string? TokenHash { get; set; }
    public string? Kennzeichen { get; set; }
    public DateTimeOffset GueltigBis { get; set; }
    public DateTimeOffset? VerbrauchtAm { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public string? Hinweis { get; set; }
}
