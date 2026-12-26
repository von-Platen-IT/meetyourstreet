using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class KontoEintrag
{
    public Guid KontoId { get; set; }
    public string Betriebsart { get; set; } = KontoRegeln.BetriebsartEigenstaendig;
    public string? Email { get; set; }
    public string? EmailNormalisiert { get; set; }
    public DateTimeOffset? EmailBestaetigtAm { get; set; }
    public string? Anzeigename { get; set; }
    public string? PasswortHash { get; set; }
    public DateTimeOffset? PasswortGeaendertAm { get; set; }
    public string? SicherheitsStempel { get; set; }
    public Guid? OrtId { get; set; }
    public string? OrtszugehoerigkeitStatus { get; set; }
    public string Zustand { get; set; } = KontoRegeln.ZustandAktiv;
    public DateTimeOffset? GesperrtAm { get; set; }
    public string? Sperrgrund { get; set; }
    public DateTimeOffset? GeloeschtAm { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? ZuletztAngemeldetAm { get; set; }
}
