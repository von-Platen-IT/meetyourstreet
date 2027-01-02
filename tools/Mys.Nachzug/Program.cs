using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ItKuemmerer.MeetYourStreet.Nachzug;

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
            var verhaeltnisse = provider.GetRequiredService<IRwiVerhaeltnisse>();

            var db = new MysDb(verbindung);
            var ablauf = new RwiVerhaeltnisAblaeufe(
                new RwiNachholRepository(db),
                verhaeltnisse,
                new RwiKnotenNachholRepository(db));
            var nachzug = new NachzugAblauf(db, ablauf);
            var ergebnis = await nachzug.AusfuehrenAsync(
                optionen.Probelauf,
                optionen.Grenze,
                optionen.Art);

            foreach (var zeile in ergebnis.Arten)
            {
                Console.WriteLine($"{zeile.Art};{zeile.Offen};{zeile.Eingereiht};{zeile.Fehler}");
            }

            Console.WriteLine($"summe;{ergebnis.Offen};{ergebnis.Eingereiht};{ergebnis.Fehler}");
            return ergebnis.Fehler == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fehler: {ex}");
            return 1;
        }
    }

    private sealed class Optionen
    {
        public string VerbindungsVariable { get; private set; } = StandardVerbindungsVariable;
        public string? RwiAdresse { get; private set; }
        public bool Probelauf { get; private set; }
        public int Grenze { get; private set; } = 200;
        public string? Art { get; private set; }

        public static Optionen? Lese(string[] args)
        {
            var optionen = new Optionen();
            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--probelauf":
                        optionen.Probelauf = true;
                        break;
                    case "--grenze":
                        if (++i >= args.Length) return Fehler("--grenze braucht eine Zahl.");
                        if (!int.TryParse(args[i], out var grenze) || grenze <= 0)
                        {
                            return Fehler("--grenze muss eine positive ganze Zahl sein.");
                        }

                        optionen.Grenze = grenze;
                        break;
                    case "--art":
                        if (++i >= args.Length) return Fehler("--art braucht einen Namen.");
                        optionen.Art = args[i];
                        break;
                    case "--connection-env":
                        if (++i >= args.Length) return Fehler("--connection-env braucht einen Namen.");
                        optionen.VerbindungsVariable = args[i];
                        break;
                    case "--rwi-adresse":
                        if (++i >= args.Length) return Fehler("--rwi-adresse braucht eine Adresse.");
                        optionen.RwiAdresse = args[i];
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Aufruf: Mys.Nachzug [--probelauf] [--grenze N] [--art <name>] [--connection-env NAME] [--rwi-adresse <url>]");
                        Console.WriteLine("  --probelauf        zaehlt nur, schreibt nichts");
                        Console.WriteLine("  --grenze N         hoechstens N offene Bezuege je Art (Vorgabe 200)");
                        Console.WriteLine("  --art <name>       beschraenkt auf eine Bezugsart (beitrag, kontakt, mitglied_von, blockiert, kommentar, thema, standort_von)");
                        Console.WriteLine("  --connection-env   Umgebungsvariable mit der Verbindungszeichenfolge (Standard MYS_CONNECTION)");
                        Console.WriteLine("  --rwi-adresse      RWI-Adresse (sonst MeetYourStreet__RwiAdresse)");
                        Console.WriteLine("  --help             zeigt diese Hilfe");
                        return null;
                    default:
                        return Fehler($"Unbekannte Option: {args[i]}");
                }
            }

            if (optionen.Art is not null && !NachzugAblauf.Arten.Contains(optionen.Art))
            {
                return Fehler($"Unbekannte Bezugsart: {optionen.Art}");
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
