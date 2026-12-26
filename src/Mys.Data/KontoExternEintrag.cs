namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class KontoExternEintrag
{
    public Guid KontoExternId { get; set; }
    public Guid KontoId { get; set; }
    public string Quelle { get; set; } = string.Empty;
    public string ExterneKennung { get; set; } = string.Empty;
    public DateTimeOffset GueltigVon { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
}
