namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class OrtEintrag
{
    public Guid OrtId { get; set; }
    public string? GeonamesId { get; set; }
    public string Land { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NameNormalisiert { get; set; } = string.Empty;
    public string FeatureClass { get; set; } = string.Empty;
    public string FeatureCode { get; set; } = string.Empty;
    public string? Admin1Code { get; set; }
    public string? Admin1Name { get; set; }
    public string? Admin2Code { get; set; }
    public string? Admin2Name { get; set; }
    public string? Admin3Code { get; set; }
    public string? Admin3Name { get; set; }
    public string? Admin4Code { get; set; }
    public string? Admin4Name { get; set; }
    public Guid? HauptortId { get; set; }
    public double AnkerLat { get; set; }
    public double AnkerLon { get; set; }
    public string RasterZelle { get; set; } = string.Empty;
    public int UmkreisM { get; set; }
    public DateTimeOffset GueltigVon { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
    public DateTimeOffset ZuletztGesehenAm { get; set; }
}
