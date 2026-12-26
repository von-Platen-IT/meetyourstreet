namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>Eine Zeile aus der geonames-dump-Quelle (DE.txt).</summary>
public sealed record DumpZeile(
    string GeonamesId,
    string Name,
    string NameNormalisiert,
    string FeatureClass,
    string FeatureCode,
    string? Admin1Code,
    string? Admin2Code,
    string? Admin3Code,
    string? Admin4Code,
    double Lat,
    double Lon,
    string RasterZelle);
