using System.Reflection;
using System.Text.Json;

namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>
/// Versionierte, laenderspezifische Verwaltungscode-Datendatei (ORT-09).
/// Keine fest programmierten Zuordnungen; unbekannter Code = Kriterium nicht erfuellt.
/// </summary>
public sealed class Verwaltungscodes
{
    private readonly Dictionary<string, string> _admin1;

    private Verwaltungscodes(string land, string fassung, string stand, Dictionary<string, string> admin1)
    {
        Land = land;
        Fassung = fassung;
        Stand = stand;
        _admin1 = admin1;
    }

    public string Land { get; }
    public string Fassung { get; }
    public string Stand { get; }

    public static Verwaltungscodes? Lade(string land)
    {
        var name = $"Mys.Data.Ortskatalog.verwaltungscodes.{land}.json";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }

        using var dokument = JsonDocument.Parse(stream);
        var wurzel = dokument.RootElement;
        var admin1 = new Dictionary<string, string>(StringComparer.Ordinal);
        if (wurzel.TryGetProperty("admin1", out var admin1Element))
        {
            foreach (var eintrag in admin1Element.EnumerateObject())
            {
                admin1[eintrag.Name] = eintrag.Value.GetString() ?? string.Empty;
            }
        }

        return new Verwaltungscodes(
            wurzel.GetProperty("land").GetString() ?? land,
            wurzel.GetProperty("fassung").GetString() ?? string.Empty,
            wurzel.GetProperty("stand").GetString() ?? string.Empty,
            admin1);
    }

    public bool VersucheAdmin1(string? quellCode, out string? zielCode)
    {
        zielCode = null;
        if (string.IsNullOrWhiteSpace(quellCode))
        {
            return false;
        }

        if (_admin1.TryGetValue(quellCode.Trim(), out var ziel))
        {
            zielCode = ziel;
            return true;
        }

        return false;
    }
}
