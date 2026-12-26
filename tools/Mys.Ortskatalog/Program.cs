using System.Security.Cryptography;
using ItKuemmerer.MeetYourStreet.Data.Ortskatalog;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Ortskatalog;

internal static class Program
{
    private const string StandardVerbindungsVariable = "MYS_CONNECTION";

    public static async Task<int> Main(string[] args)
    {
        try
        {
            var optionen = Optionen.Lese(args);
            if (optionen is null)
            {
                return 2;
            }

            var verbindung = Environment.GetEnvironmentVariable(optionen.VerbindungsVariable);
            if (string.IsNullOrWhiteSpace(verbindung))
            {
                Console.Error.WriteLine($"Umgebungsvariable {optionen.VerbindungsVariable} mit der Verbindungszeichenfolge fehlt.");
                return 2;
            }

            if (optionen.SchemaAnwenden)
            {
                var schemaPfad = FindeSchema();
                if (schemaPfad is null)
                {
                    Console.Error.WriteLine("db/mys-schema.sql nicht gefunden.");
                    return 2;
                }

                Console.WriteLine($"Schema anwenden: {schemaPfad}");
                await using var schemaVerbindung = new NpgsqlConnection(verbindung);
                await schemaVerbindung.OpenAsync();
                await using var befehl = new NpgsqlCommand(await File.ReadAllTextAsync(schemaPfad), schemaVerbindung);
                await befehl.ExecuteNonQueryAsync();
            }

            var dumpFassung = await PruefsummeAsync(optionen.DumpPfad);
            var zipFassung = await PruefsummeAsync(optionen.ZipPfad);
            Console.WriteLine($"Land: {optionen.Land}");
            Console.WriteLine($"dump: {optionen.DumpPfad} (SHA-256 {dumpFassung})");
            Console.WriteLine($"zip:  {optionen.ZipPfad} (SHA-256 {zipFassung})");

            var (dumpZeilen, uebersprungen) = GeonamesQuelle.LeseDump(optionen.DumpPfad, optionen.Land);
            var zipZeilen = GeonamesQuelle.LeseZip(optionen.ZipPfad, optionen.Land);
            Console.WriteLine($"Gelesen: {dumpZeilen.Count} dump-Zeilen ({uebersprungen} ohne Objekttyp uebersprungen), {zipZeilen.Count} zip-Zeilen.");

            var import = new OrtsImport(verbindung);
            var ergebnis = await import.ImportiereAsync(optionen.Land, dumpZeilen, zipZeilen, dumpFassung, zipFassung);

            Console.WriteLine("Ergebnis:");
            Console.WriteLine($"  Land: {ergebnis.Land}");
            Console.WriteLine($"  dump-Zeilen: {ergebnis.DumpZeilen}");
            Console.WriteLine($"  zip-Zeilen: {ergebnis.ZipZeilen}");
            Console.WriteLine($"  neue Orte: {ergebnis.NeueOrte}");
            Console.WriteLine($"  aktualisierte Orte: {ergebnis.AktualisierteOrte}");
            Console.WriteLine($"  neue ort_quelle: {ergebnis.NeueOrtQuellen}");
            Console.WriteLine($"  mehrdeutige dump-Zeilen: {ergebnis.MehrdeutigeDumpZeilen}");
            Console.WriteLine($"  deaktivierte Orte: {ergebnis.DeaktivierteOrte}");
            Console.WriteLine($"  neue ort_plz: {ergebnis.NeueOrtPlz}");
            Console.WriteLine($"  aktualisierte ort_plz: {ergebnis.AktualisierteOrtPlz}");
            Console.WriteLine($"  automatische ort_plz: {ergebnis.AutomatischeOrtPlz}");
            Console.WriteLine($"  offene ort_plz: {ergebnis.OffeneOrtPlz}");
            Console.WriteLine($"  deaktivierte ort_plz: {ergebnis.DeaktivierteOrtPlz}");
            Console.WriteLine($"  ort_nachbar-Zeilen: {ergebnis.NachbarZeilen}");
            Console.WriteLine($"  Dauer: {ergebnis.Dauer.TotalSeconds:F1} s");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fehler: {ex}");
            return 1;
        }
    }

    private static async Task<string> PruefsummeAsync(string pfad)
    {
        await using var stream = File.OpenRead(pfad);
        var hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexStringLower(hash);
    }

    private static string? FindeSchema()
    {
        var kandidaten = new List<string> { Path.Combine(Directory.GetCurrentDirectory(), "db", "mys-schema.sql") };
        var verzeichnis = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && verzeichnis is not null; i++)
        {
            kandidaten.Add(Path.Combine(verzeichnis.FullName, "db", "mys-schema.sql"));
            verzeichnis = verzeichnis.Parent;
        }

        return kandidaten.FirstOrDefault(File.Exists);
    }

    private sealed class Optionen
    {
        public string Land { get; private set; } = string.Empty;
        public string DumpPfad { get; private set; } = string.Empty;
        public string ZipPfad { get; private set; } = string.Empty;
        public bool SchemaAnwenden { get; private set; }
        public string VerbindungsVariable { get; private set; } = StandardVerbindungsVariable;

        public static Optionen? Lese(string[] args)
        {
            var optionen = new Optionen();
            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--land":
                        if (++i >= args.Length) return Fehler("--land braucht einen Wert.");
                        optionen.Land = args[i].Trim().ToUpperInvariant();
                        break;
                    case "--dump":
                        if (++i >= args.Length) return Fehler("--dump braucht einen Pfad.");
                        optionen.DumpPfad = args[i];
                        break;
                    case "--zip":
                        if (++i >= args.Length) return Fehler("--zip braucht einen Pfad.");
                        optionen.ZipPfad = args[i];
                        break;
                    case "--schema":
                        optionen.SchemaAnwenden = true;
                        break;
                    case "--connection-env":
                        if (++i >= args.Length) return Fehler("--connection-env braucht einen Namen.");
                        optionen.VerbindungsVariable = args[i];
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Aufruf: Mys.Ortskatalog --land DE --dump <dump.zip> --zip <zip.zip> [--schema] [--connection-env NAME]");
                        return null;
                    default:
                        return Fehler($"Unbekannte Option: {args[i]}");
                }
            }

            if (optionen.Land.Length != 2)
            {
                return Fehler("--land fehlt oder ist ungueltig.");
            }

            if (string.IsNullOrWhiteSpace(optionen.DumpPfad) || string.IsNullOrWhiteSpace(optionen.ZipPfad))
            {
                return Fehler("--dump und --zip sind Pflicht.");
            }

            if (!File.Exists(optionen.DumpPfad))
            {
                return Fehler($"dump-Datei nicht gefunden: {optionen.DumpPfad}");
            }

            if (!File.Exists(optionen.ZipPfad))
            {
                return Fehler($"zip-Datei nicht gefunden: {optionen.ZipPfad}");
            }

            return optionen;
        }

        private static Optionen? Fehler(string meldung)
        {
            Console.Error.WriteLine(meldung);
            return null;
        }
    }
}
