using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ItKuemmerer.MeetYourStreet.Web;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class KontrastTests
{
    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
            });

            Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
        }
    }

    private static string ConnectionString()
    {
        return Environment.GetEnvironmentVariable("MYS_TEST_CONNECTION")
            ?? throw new InvalidOperationException("MYS_TEST_CONNECTION fehlt.");
    }

    private static Dictionary<string, string>? ExtrahiereBlockOptional(string css, string selektor)
    {
        Dictionary<string, string>? bester = null;
        var pos = 0;
        while (true)
        {
            var start = css.IndexOf(selektor, pos, StringComparison.Ordinal);
            if (start < 0)
                break;
            var nach = start + selektor.Length;
            while (nach < css.Length && char.IsWhiteSpace(css[nach]))
                nach++;
            if (nach >= css.Length || css[nach] != '{')
            {
                pos = start + selektor.Length;
                continue;
            }
            var inhaltStart = nach + 1;
            var ende = css.IndexOf('}', inhaltStart);
            if (ende < 0)
                break;
            var inhalt = css.Substring(inhaltStart, ende - inhaltStart);

            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var teil in inhalt.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = teil.IndexOf(':');
                if (idx <= 0)
                    continue;
                var name = teil.Substring(0, idx).Trim();
                var wert = teil.Substring(idx + 1).Trim();
                if (name.StartsWith("--bs-", StringComparison.Ordinal))
                    dict[name] = wert;
            }
            if (bester is null || dict.Count > bester.Count)
                bester = dict;
            pos = ende + 1;
        }
        return bester;
    }

    private static Dictionary<string, string> ExtrahiereBlock(string css, string selektor)
    {
        return ExtrahiereBlockOptional(css, selektor)
            ?? throw new InvalidOperationException($"Block {selektor} nicht gefunden.");
    }

    private static Dictionary<string, string> Kopie(Dictionary<string, string> quelle)
    {
        return new Dictionary<string, string>(quelle, StringComparer.Ordinal);
    }

    private static void Ueberschreibe(Dictionary<string, string> ziel, Dictionary<string, string> quelle)
    {
        foreach (var kv in quelle)
            ziel[kv.Key] = kv.Value;
    }

    private static (int r, int g, int b, double a) LoeseFarbe(string wert, Dictionary<string, string> vars)
    {
        wert = wert.Trim();
        if (wert.StartsWith("var(", StringComparison.Ordinal))
        {
            var name = wert.Substring(4, wert.Length - 5).Trim();
            if (!vars.TryGetValue(name, out var innen))
                throw new InvalidOperationException($"Variable {name} nicht gefunden.");
            return LoeseFarbe(innen, vars);
        }
        if (wert.StartsWith("#", StringComparison.Ordinal))
        {
            var hex = wert.Substring(1);
            if (hex.Length == 3)
                hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
            var r = int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
            var g = int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
            var b = int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
            return (r, g, b, 1.0);
        }
        var m = Regex.Match(wert, @"rgba?\(([^)]+)\)");
        if (m.Success)
        {
            var teile = m.Groups[1].Value.Split(',');
            var r = int.Parse(teile[0].Trim(), CultureInfo.InvariantCulture);
            var g = int.Parse(teile[1].Trim(), CultureInfo.InvariantCulture);
            var b = int.Parse(teile[2].Trim(), CultureInfo.InvariantCulture);
            var a = teile.Length > 3 ? double.Parse(teile[3].Trim(), CultureInfo.InvariantCulture) : 1.0;
            return (r, g, b, a);
        }
        throw new InvalidOperationException($"Farbe nicht erkannt: {wert}");
    }

    private static (int r, int g, int b) Mische((int r, int g, int b, double a) vg, (int r, int g, int b) hg)
    {
        var r = (int)Math.Round(vg.r * vg.a + hg.r * (1 - vg.a));
        var g = (int)Math.Round(vg.g * vg.a + hg.g * (1 - vg.a));
        var b = (int)Math.Round(vg.b * vg.a + hg.b * (1 - vg.a));
        return (r, g, b);
    }

    private static double Luminanz((int r, int g, int b) c)
    {
        double Kanal(int v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Kanal(c.r) + 0.7152 * Kanal(c.g) + 0.0722 * Kanal(c.b);
    }

    private static double Kontrast((int r, int g, int b) a, (int r, int g, int b) b)
    {
        var la = Luminanz(a);
        var lb = Luminanz(b);
        var hell = Math.Max(la, lb);
        var dunkel = Math.Min(la, lb);
        return (hell + 0.05) / (dunkel + 0.05);
    }

    private static string? PruefePaar(string name, string vgWert, string hgWert, Dictionary<string, string> vars, double schwelle)
    {
        var vg = LoeseFarbe(vgWert, vars);
        var hg = LoeseFarbe(hgWert, vars);
        var hgRgb = (hg.r, hg.g, hg.b);
        var vgRgb = vg.a < 1.0 ? Mische(vg, hgRgb) : (vg.r, vg.g, vg.b);
        var verhaeltnis = Kontrast(vgRgb, hgRgb);
        return verhaeltnis >= schwelle ? null : $"{name}: {verhaeltnis:F2} < {schwelle:F1}";
    }

    [Fact]
    public void KontrastRechnungBeispielUndGegenbeispiel()
    {
        var schwarz = (0, 0, 0);
        var weiss = (255, 255, 255);

        Assert.InRange(Kontrast(schwarz, weiss), 20.9, 21.1);
        Assert.InRange(Kontrast(weiss, schwarz), 20.9, 21.1);
        Assert.InRange(Kontrast(weiss, weiss), 0.99, 1.01);
        Assert.InRange(Kontrast(schwarz, schwarz), 0.99, 1.01);
    }

    [Fact]
    public async Task KontrastPaareHaltenAA()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var bootstrap = await app.Client.GetStringAsync("/lib/bootstrap/bootstrap.min.css");
        var appCss = await app.Client.GetStringAsync("/app.css");

        // app.css setzt keine eigenen Farbwerte, nur Bootstrap-Variablen.
        Assert.DoesNotContain("#", appCss);

        var hell = ExtrahiereBlock(bootstrap, ":root,[data-bs-theme=light]");
        var dunkel = ExtrahiereBlock(bootstrap, "[data-bs-theme=dark]");
        var btnPrimary = ExtrahiereBlock(bootstrap, ".btn-primary");
        var btnSecondary = ExtrahiereBlock(bootstrap, ".btn-secondary");
        var btnOutlinePrimary = ExtrahiereBlock(bootstrap, ".btn-outline-primary");
        var btnOutlineSecondary = ExtrahiereBlock(bootstrap, ".btn-outline-secondary");
        var btnOutlineDanger = ExtrahiereBlock(bootstrap, ".btn-outline-danger");
        var nav = ExtrahiereBlock(bootstrap, ".nav");
        var listGroup = ExtrahiereBlock(bootstrap, ".list-group");

        // app.css wird in jeder Vorlage nach bootstrap.min.css geladen und gewinnt daher.
        Ueberschreibe(hell, ExtrahiereBlockOptional(appCss, ":root") ?? new Dictionary<string, string>());
        Ueberschreibe(dunkel, ExtrahiereBlockOptional(appCss, "[data-bs-theme=dark]") ?? new Dictionary<string, string>());

        var appOutlinePrimaryDunkel = ExtrahiereBlockOptional(appCss, "[data-bs-theme=dark] .btn-outline-primary") ?? new Dictionary<string, string>();
        var appOutlineSecondaryDunkel = ExtrahiereBlockOptional(appCss, "[data-bs-theme=dark] .btn-outline-secondary") ?? new Dictionary<string, string>();
        var appOutlineDangerDunkel = ExtrahiereBlockOptional(appCss, "[data-bs-theme=dark] .btn-outline-danger") ?? new Dictionary<string, string>();

        var fehler = new List<string>();
        void Sammle(string? meldung)
        {
            if (meldung is not null)
                fehler.Add(meldung);
        }

        foreach (var (themeName, vars) in new[] { ("hell", hell), ("dunkel", dunkel) })
        {
            var bodyBg = vars["--bs-body-bg"];

            var outlinePrimary = Kopie(btnOutlinePrimary);
            var outlineSecondary = Kopie(btnOutlineSecondary);
            var outlineDanger = Kopie(btnOutlineDanger);
            if (themeName == "dunkel")
            {
                Ueberschreibe(outlinePrimary, appOutlinePrimaryDunkel);
                Ueberschreibe(outlineSecondary, appOutlineSecondaryDunkel);
                Ueberschreibe(outlineDanger, appOutlineDangerDunkel);
            }

            Sammle(PruefePaar($"{themeName} body", vars["--bs-body-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} link", vars["--bs-link-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} secondary", vars["--bs-secondary-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} btn-primary", btnPrimary["--bs-btn-color"], btnPrimary["--bs-btn-bg"], vars, 4.5));
            Sammle(PruefePaar($"{themeName} btn-secondary", btnSecondary["--bs-btn-color"], btnSecondary["--bs-btn-bg"], vars, 4.5));
            Sammle(PruefePaar($"{themeName} btn-outline-primary", outlinePrimary["--bs-btn-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} btn-outline-secondary", outlineSecondary["--bs-btn-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} btn-outline-danger", outlineDanger["--bs-btn-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} form-control", vars["--bs-body-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} nav-link", nav["--bs-nav-link-color"], bodyBg, vars, 4.5));
            Sammle(PruefePaar($"{themeName} list-group-item", listGroup["--bs-list-group-color"], listGroup["--bs-list-group-bg"], vars, 4.5));
            var focus = vars.TryGetValue("--bs-focus-ring-color", out var f) ? f : hell["--bs-focus-ring-color"];
            Sammle(PruefePaar($"{themeName} focus-ring", focus, bodyBg, vars, 3.0));
        }

        Assert.True(fehler.Count == 0, string.Join(" | ", fehler));
    }
}
