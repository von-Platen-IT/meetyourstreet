using System.Globalization;
using System.IO.Compression;
using System.Text;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>Liest die geonames-Quelldateien (ZIP mit einer .txt-Datei) ein.</summary>
public static class GeonamesQuelle
{
    public static (IReadOnlyList<DumpZeile> Zeilen, int Uebersprungen) LeseDump(string zipPfad, string land)
    {
        var zeilen = new List<DumpZeile>();
        var uebersprungen = 0;
        using var archive = ZipFile.OpenRead(zipPfad);
        var eintrag = FindeTextEintrag(archive, zipPfad);
        using var reader = new StreamReader(eintrag.Open(), Encoding.UTF8);
        var nummer = 0;
        while (reader.ReadLine() is { } line)
        {
            nummer++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var spalten = line.Split('\t');
            if (spalten.Length < 19)
            {
                throw new InvalidDataException($"dump {zipPfad}, Zeile {nummer}: zu wenige Spalten ({spalten.Length}).");
            }

            var landCode = spalten[8].Trim();
            if (!string.Equals(landCode, land, StringComparison.Ordinal))
            {
                continue;
            }

            var geonamesId = spalten[0].Trim();
            var name = spalten[1].Trim();
            var featureClass = spalten[6].Trim();
            var featureCode = spalten[7].Trim();
            if (geonamesId.Length == 0 || name.Length == 0)
            {
                throw new InvalidDataException($"dump {zipPfad}, Zeile {nummer}: Pflichtfeld fehlt.");
            }

            // Die Quelle nennt bei einzelnen Nicht-Siedlungsobjekten (S/L) keinen Objekttyp.
            // Solche Zeilen werden nicht als Ort uebernommen und gesondert gezaehlt.
            if (featureClass.Length == 0 || featureCode.Length == 0)
            {
                uebersprungen++;
                continue;
            }

            if (!double.TryParse(spalten[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                || !double.TryParse(spalten[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                throw new InvalidDataException($"dump {zipPfad}, Zeile {nummer}: Koordinaten ungueltig.");
            }

            zeilen.Add(new DumpZeile(
                geonamesId,
                name,
                OrtsnameNormalisierer.Normalisiere(name),
                featureClass,
                featureCode,
                LeerZuNull(spalten[10]),
                LeerZuNull(spalten[11]),
                LeerZuNull(spalten[12]),
                LeerZuNull(spalten[13]),
                lat,
                lon,
                Rasterzelle.Berechne(lat, lon)));
        }

        return (zeilen, uebersprungen);
    }

    public static IReadOnlyList<ZipZeile> LeseZip(string zipPfad, string land)
    {
        var zeilen = new List<ZipZeile>();
        using var archive = ZipFile.OpenRead(zipPfad);
        var eintrag = FindeTextEintrag(archive, zipPfad);
        using var reader = new StreamReader(eintrag.Open(), Encoding.UTF8);
        var nummer = 0;
        while (reader.ReadLine() is { } line)
        {
            nummer++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var spalten = line.Split('\t');
            if (spalten.Length < 12)
            {
                throw new InvalidDataException($"zip {zipPfad}, Zeile {nummer}: zu wenige Spalten ({spalten.Length}).");
            }

            var landCode = spalten[0].Trim();
            if (!string.Equals(landCode, land, StringComparison.Ordinal))
            {
                continue;
            }

            var plz = spalten[1].Trim();
            var ortName = spalten[2].Trim();
            if (plz.Length == 0 || ortName.Length == 0)
            {
                throw new InvalidDataException($"zip {zipPfad}, Zeile {nummer}: Pflichtfeld fehlt.");
            }

            if (!double.TryParse(spalten[9], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                || !double.TryParse(spalten[10], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                throw new InvalidDataException($"zip {zipPfad}, Zeile {nummer}: Koordinaten ungueltig.");
            }

            zeilen.Add(new ZipZeile(
                landCode,
                plz,
                ortName,
                OrtsnameNormalisierer.Normalisiere(ortName),
                LeerZuNull(spalten[3]),
                LeerZuNull(spalten[4]),
                LeerZuNull(spalten[5]),
                LeerZuNull(spalten[6]),
                LeerZuNull(spalten[7]),
                LeerZuNull(spalten[8]),
                lat,
                lon));
        }

        return zeilen;
    }

    private static ZipArchiveEntry FindeTextEintrag(ZipArchive archive, string zipPfad)
    {
        var eintrag = archive.Entries.FirstOrDefault(e =>
            e.Name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
            && !e.Name.Equals("readme.txt", StringComparison.OrdinalIgnoreCase));
        return eintrag ?? throw new InvalidDataException($"zip {zipPfad}: keine .txt-Datei gefunden.");
    }

    private static string? LeerZuNull(string wert)
    {
        var getrimmt = wert.Trim();
        return getrimmt.Length == 0 ? null : getrimmt;
    }
}
