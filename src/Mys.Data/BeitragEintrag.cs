using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class BeitragEintrag
{
    public Guid BeitragId { get; set; }
    public Guid? VerfasserKontoId { get; set; }
    public Guid OrtId { get; set; }
    public string Art { get; set; } = string.Empty;
    public string Kreis { get; set; } = string.Empty;
    public string Treffpunktart { get; set; } = BeitragRegeln.TreffpunktartPersoenlichUndOrt;
    public string[] Hashtags { get; set; } = Array.Empty<string>();
    public int Lesungen { get; set; }
    public string? OrtNennung { get; set; }
    public double? GeoLat { get; set; }
    public double? GeoLon { get; set; }
    public DateTimeOffset? ZeitpunktAm { get; set; }
    public string? Text { get; set; }
    public Guid? ElternbeitragId { get; set; }
    public Guid? GruppeId { get; set; }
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
