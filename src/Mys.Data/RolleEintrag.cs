namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class RolleEintrag
{
    public Guid RolleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Beschreibung { get; set; }
}
