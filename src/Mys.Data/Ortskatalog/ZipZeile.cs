namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>Eine Zeile aus der geonames-zip-Quelle (Postleitzahlen).</summary>
public sealed record ZipZeile(
    string Land,
    string Plz,
    string OrtName,
    string OrtNameNormalisiert,
    string? Admin1Name,
    string? Admin1Code,
    string? Admin2Name,
    string? Admin2Code,
    string? Admin3Name,
    string? Admin3Code,
    double Lat,
    double Lon);
