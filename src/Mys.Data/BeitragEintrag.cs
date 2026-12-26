using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class BeitragEintrag
{
    public Guid BeitragId { get; set; }
    public Guid? VerfasserKontoId { get; set; }
    public Guid OrtId { get; set; }
    public string Art { get; set; } = string.Empty;
    public string? Text { get; set; }
    public Guid? ElternbeitragId { get; set; }
    public Guid? ThemaId { get; set; }
    public string Zustand { get; set; } = BeitragRegeln.ZustandUnveroeffentlicht;
    public string VeroeffentlichungsStatus { get; set; } = BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert;
    public DateTimeOffset? VeroeffentlichtAm { get; set; }
    public DateTimeOffset? BearbeitetAm { get; set; }
    public DateTimeOffset? WiderrufenAm { get; set; }
    public DateTimeOffset? GeloeschtAm { get; set; }
    public string? RwiKennung { get; set; }
    public string? RwiAdresse { get; set; }
    public DateTimeOffset? RwiVeroeffentlichtAm { get; set; }
    public DateTimeOffset? RwiWiderrufenAm { get; set; }
    public string WiderrufStatus { get; set; } = BeitragRegeln.WiderrufStatusNichtErforderlich;
    public string? IdempotenzSchluessel { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset ZuletztGeaendertAm { get; set; }
}
