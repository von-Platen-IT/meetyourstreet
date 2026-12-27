using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Data.Umzug;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Umzug;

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

            var rwiAdresse = optionen.RwiAdresse
                ?? Environment.GetEnvironmentVariable("MeetYourStreet__RwiAdresse");
            if (string.IsNullOrWhiteSpace(rwiAdresse))
            {
                Console.Error.WriteLine("RWI-Adresse fehlt (--rwi-adresse oder MeetYourStreet__RwiAdresse).");
                return 2;
            }

            var konfiguration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["MeetYourStreet:RwiAdresse"] = rwiAdresse
                })
                .Build();
            var dienste = new ServiceCollection();
            dienste.AddMysWeb(konfiguration);
            using var provider = dienste.BuildServiceProvider();
            var rwi = provider.GetRequiredService<IRwiZugriff>();

            var db = new MysDb(verbindung);
            var ablauf = new UmzugAblauf(db, rwi, optionen.AlteHeimatadresse, optionen.NeueHeimatadresse);
            var ergebnis = optionen.Probelauf
                ? await ablauf.ProbelaufAsync()
                : await ablauf.AusfuehrenAsync();

            Console.WriteLine(ergebnis.Probelauf ? "Probelauf (keine Aenderung):" : "Umzugslauf:");
            foreach (var schritt in ergebnis.Schritte)
            {
                Console.WriteLine($"  {schritt.Nummer}. {schritt.Beschreibung}");
            }

            Console.WriteLine($"  oeffentliche Objekte: {ergebnis.OeffentlicheObjekte}");
            Console.WriteLine($"  Karten vorher: {ergebnis.KartenVorher}");
            Console.WriteLine($"  Karten nachher: {ergebnis.KartenNachher}");
            Console.WriteLine($"  umgeschrieben: {ergebnis.Umgeschrieben}");
            Console.WriteLine($"  Weiterleitungen: {ergebnis.Weiterleitungen}");
            Console.WriteLine($"  Kontrolle bestanden: {ergebnis.KontrolleBestanden}");

            if (ergebnis.Abgebrochen)
            {
                Console.Error.WriteLine($"Abgebrochen: {ergebnis.AbbruchGrund}");
                return 1;
            }

            return ergebnis.KontrolleBestanden ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fehler: {ex}");
            return 1;
        }
    }

    private sealed class Optionen
    {
        public string AlteHeimatadresse { get; private set; } = string.Empty;
        public string NeueHeimatadresse { get; private set; } = string.Empty;
        public string VerbindungsVariable { get; private set; } = StandardVerbindungsVariable;
        public string? RwiAdresse { get; private set; }
        public bool Probelauf { get; private set; }

        public static Optionen? Lese(string[] args)
        {
            var optionen = new Optionen();
            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--alt":
                        if (++i >= args.Length) return Fehler("--alt braucht eine Adresse.");
                        optionen.AlteHeimatadresse = args[i];
                        break;
                    case "--neu":
                        if (++i >= args.Length) return Fehler("--neu braucht eine Adresse.");
                        optionen.NeueHeimatadresse = args[i];
                        break;
                    case "--connection-env":
                        if (++i >= args.Length) return Fehler("--connection-env braucht einen Namen.");
                        optionen.VerbindungsVariable = args[i];
                        break;
                    case "--rwi-adresse":
                        if (++i >= args.Length) return Fehler("--rwi-adresse braucht eine Adresse.");
                        optionen.RwiAdresse = args[i];
                        break;
                    case "--probelauf":
                        optionen.Probelauf = true;
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Aufruf: Mys.Umzug --alt <alte Heimatadresse> --neu <neue Heimatadresse> [--connection-env NAME] [--rwi-adresse <url>] [--probelauf]");
                        Console.WriteLine("  --alt              alte Heimatadresse der Instanz (Pflicht)");
                        Console.WriteLine("  --neu              neue Heimatadresse der Instanz (Pflicht)");
                        Console.WriteLine("  --connection-env   Umgebungsvariable mit der Verbindungszeichenfolge (Standard MYS_CONNECTION)");
                        Console.WriteLine("  --rwi-adresse      RWI-Adresse (sonst MeetYourStreet__RwiAdresse)");
                        Console.WriteLine("  --probelauf        zeigt die geplanten Schritte, aendert nichts");
                        Console.WriteLine("  --help             zeigt diese Hilfe");
                        return null;
                    default:
                        return Fehler($"Unbekannte Option: {args[i]}");
                }
            }

            if (string.IsNullOrWhiteSpace(optionen.AlteHeimatadresse))
            {
                return Fehler("--alt fehlt.");
            }

            if (string.IsNullOrWhiteSpace(optionen.NeueHeimatadresse))
            {
                return Fehler("--neu fehlt.");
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
