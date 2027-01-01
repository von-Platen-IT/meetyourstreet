using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// WP-10b (E-MYS-139): Art-Standard "nicht_bestimmt", optionaler Ort und optionale Zeit
/// beim Anlegen, Lesen und Bearbeiten.
/// </summary>
public class BeitragAngabenTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";

    static BeitragAngabenTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestVersandNaht : IVersandNaht
    {
        public List<VersandAuftrag> Auftraege { get; } = new();

        public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
        {
            Auftraege.Add(auftrag);
            return Task.CompletedTask;
        }
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IVersandNaht>();
                    services.AddSingleton<IVersandNaht>(Naht);
                    services.RemoveAll<IRwiZugriff>();
                    services.AddSingleton<IRwiZugriff>(new RwiDoppel());
                });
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

    private static MysDb Db() => new(ConnectionString());

    private static string Schema()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mys.Tests.mys-schema.sql")
            ?? throw new InvalidOperationException("Schema-Ressource fehlt.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task SchemaAnwendenAsync(NpgsqlConnection connection)
    {
        await connection.ExecuteAsync(
                        "DROP TABLE IF EXISTS konto_verbundenheit, konto_voreinstellung CASCADE; DROP TABLE IF EXISTS ort_lesestand CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, leihangebot, beitrag_hashtag, beitrag_lesung, hashtag, beitrag, konto_extern, konto_rolle, rolle, rwi_knoten_nachhol, rwi_nachhol, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort, gruppe_mitglied, gruppe CASCADE;");
        await connection.ExecuteAsync("DROP FUNCTION IF EXISTS mys_ort_plz_land_pruefen() CASCADE;");
        await connection.ExecuteAsync(Schema());
    }

    private static async Task<Guid> OrtAnlegenAsync(string geonamesId = "2813786", string name = "Wassenberg")
    {
        var repository = new OrtRepository(Db());
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = "DE",
            Name = name,
            NameNormalisiert = name.ToLowerInvariant(),
            FeatureClass = "P",
            FeatureCode = "PPL",
            AnkerLat = 51.09,
            AnkerLon = 6.15,
            RasterZelle = Rasterzelle.Berechne(51.09, 6.15),
            UmkreisM = 8000,
            GueltigVon = DateTimeOffset.UtcNow,
            ZuletztGesehenAm = DateTimeOffset.UtcNow
        });
    }

    private static string? LeseSitzungCookie(HttpResponseMessage antwort)
    {
        if (!antwort.Headers.TryGetValues("Set-Cookie", out var werte))
        {
            return null;
        }

        foreach (var wert in werte)
        {
            if (wert.StartsWith("mys_sitzung=", StringComparison.Ordinal))
            {
                var ende = wert.IndexOf(';');
                var paar = ende >= 0 ? wert[..ende] : wert;
                return paar["mys_sitzung=".Length..];
            }
        }

        return null;
    }

    private static HttpRequestMessage MitCookie(HttpMethod methode, string pfad, string? cookie, object? body = null)
    {
        var request = new HttpRequestMessage(methode, pfad);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"mys_sitzung={cookie}");
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static async Task<(Guid KontoId, string Cookie)> RegistriereUndMeldeAnAsync(
        TestAnwendung app, Guid ortId, string email)
    {
        var registrierung = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var json = await registrierung.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();

        var token = app.Naht.Auftraege.Last().Token;
        var bestaetigung = await app.Client.PostAsJsonAsync($"{KontoBasis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
                new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });
        }

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        return (kontoId, cookie!);
    }

    private static async Task<HttpResponseMessage> AnlegenAsync(
        TestAnwendung app, string cookie, object body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie, body));
    }

    private static async Task<Guid> LeseBeitragIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<JsonElement> EinzelbeitragAsync(TestAnwendung app, Guid beitragId)
    {
        var antwort = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag").Clone();
    }

    private static async Task<JsonElement> PinnwandZeileAsync(TestAnwendung app, Guid ortId, Guid beitragId)
    {
        var antwort = await app.Client.GetAsync($"{Basis}/beitraege?ort_id={ortId}&limit=50");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        foreach (var zeile in dokument.RootElement.GetProperty("beitraege").EnumerateArray())
        {
            if (zeile.GetProperty("beitrag_id").GetGuid() == beitragId)
            {
                return zeile.Clone();
            }
        }

        throw new InvalidOperationException("Beitrag nicht in der Pinnwand gefunden.");
    }

    private static async Task<HttpResponseMessage> BearbeitenAsync(
        TestAnwendung app, string cookie, Guid beitragId, object body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookie, body));
    }

    [Fact]
    public async Task Anlegen_ohne_art_201_und_nicht_bestimmt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AnlegenAsync(app, cookie,
            new { text = GueltigerText, idempotenz_schluessel = "s-1" });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var kopf = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal(BeitragRegeln.ArtNichtBestimmt, kopf.GetProperty("art").GetString());
    }

    [Fact]
    public async Task Anlegen_mit_art_Biete_unveraendert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AnlegenAsync(app, cookie,
            new { text = GueltigerText, art = "Biete", idempotenz_schluessel = "s-1" });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var kopf = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal("Biete", kopf.GetProperty("art").GetString());
    }

    [Fact]
    public async Task Anlegen_ort_nur_name_und_nur_koordinaten_und_beides()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // Nur Name.
        var nurName = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-1",
            ort = new { name = "Marktplatz" }
        });
        Assert.Equal(HttpStatusCode.Created, nurName.StatusCode);
        var kopfName = await EinzelbeitragAsync(app, await LeseBeitragIdAsync(nurName));
        Assert.Equal("Marktplatz", kopfName.GetProperty("ortNennung").GetString());
        Assert.Equal(JsonValueKind.Null, kopfName.GetProperty("geoLat").ValueKind);
        Assert.Equal(JsonValueKind.Null, kopfName.GetProperty("geoLon").ValueKind);

        // Nur Koordinaten.
        var nurKoordinaten = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-2",
            ort = new { lat = 51.1, lon = 6.15 }
        });
        Assert.Equal(HttpStatusCode.Created, nurKoordinaten.StatusCode);
        var kopfKoordinaten = await EinzelbeitragAsync(app, await LeseBeitragIdAsync(nurKoordinaten));
        Assert.Equal(JsonValueKind.Null, kopfKoordinaten.GetProperty("ortNennung").ValueKind);
        Assert.Equal(51.1, kopfKoordinaten.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, kopfKoordinaten.GetProperty("geoLon").GetDouble(), 5);

        // Name und Koordinaten.
        var beides = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-3",
            ort = new { name = "Marktplatz", lat = 51.1, lon = 6.15 }
        });
        Assert.Equal(HttpStatusCode.Created, beides.StatusCode);
        var kopfBeides = await EinzelbeitragAsync(app, await LeseBeitragIdAsync(beides));
        Assert.Equal("Marktplatz", kopfBeides.GetProperty("ortNennung").GetString());
        Assert.Equal(51.1, kopfBeides.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, kopfBeides.GetProperty("geoLon").GetDouble(), 5);
    }

    [Fact]
    public async Task Anlegen_ort_ungueltig_400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // lat ohne lon.
        var latOhneLon = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-1",
            ort = new { lat = 51.1 }
        });
        Assert.Equal(HttpStatusCode.BadRequest, latOhneLon.StatusCode);

        // lat = 91.
        var latZuGross = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-2",
            ort = new { lat = 91.0, lon = 6.15 }
        });
        Assert.Equal(HttpStatusCode.BadRequest, latZuGross.StatusCode);

        // Name 121 Zeichen.
        var nameZuLang = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-3",
            ort = new { name = new string('x', 121) }
        });
        Assert.Equal(HttpStatusCode.BadRequest, nameZuLang.StatusCode);
    }

    [Fact]
    public async Task Anlegen_zeitpunkt_mit_offset_utc_und_1999_400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var mitOffset = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-1",
            zeitpunktAm = "2026-12-31T18:00:00+01:00"
        });
        Assert.Equal(HttpStatusCode.Created, mitOffset.StatusCode);
        var kopf = await EinzelbeitragAsync(app, await LeseBeitragIdAsync(mitOffset));
        var zeitpunkt = kopf.GetProperty("zeitpunktAm").GetString();
        Assert.NotNull(zeitpunkt);
        Assert.EndsWith("Z", zeitpunkt);
        Assert.Equal(
            new DateTimeOffset(2026, 12, 31, 17, 0, 0, TimeSpan.Zero),
            DateTimeOffset.Parse(zeitpunkt!, System.Globalization.CultureInfo.InvariantCulture));

        var jahr1999 = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-2",
            zeitpunktAm = "1999-12-31T18:00:00Z"
        });
        Assert.Equal(HttpStatusCode.BadRequest, jahr1999.StatusCode);
    }

    [Fact]
    public async Task Einzelbeitrag_und_Liste_tragen_die_felder()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-1",
            ort = new { name = "Marktplatz", lat = 51.1, lon = 6.15 },
            zeitpunktAm = "2026-12-31T18:00:00+01:00"
        });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var kopf = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal(BeitragRegeln.ArtNichtBestimmt, kopf.GetProperty("art").GetString());
        Assert.Equal("Marktplatz", kopf.GetProperty("ortNennung").GetString());
        Assert.Equal(51.1, kopf.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, kopf.GetProperty("geoLon").GetDouble(), 5);
        Assert.EndsWith("Z", kopf.GetProperty("zeitpunktAm").GetString());

        var zeile = await PinnwandZeileAsync(app, ortId, beitragId);
        Assert.Equal(BeitragRegeln.ArtNichtBestimmt, zeile.GetProperty("art").GetString());
        Assert.Equal("Marktplatz", zeile.GetProperty("ortNennung").GetString());
        Assert.Equal(51.1, zeile.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, zeile.GetProperty("geoLon").GetDouble(), 5);
        Assert.EndsWith("Z", zeile.GetProperty("zeitpunktAm").GetString());
    }

    [Fact]
    public async Task Patch_setzt_art_ort_zeitpunkt_und_leert_ort_mit_null()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            idempotenz_schluessel = "s-1"
        });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        // Art setzen.
        var art = await BearbeitenAsync(app, cookie, beitragId, new { text = GueltigerText, art = "Biete" });
        Assert.Equal(HttpStatusCode.OK, art.StatusCode);
        var nachArt = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal("Biete", nachArt.GetProperty("art").GetString());

        // Ort setzen.
        var ort = await BearbeitenAsync(app, cookie, beitragId, new
        {
            text = GueltigerText,
            ort = new { name = "Marktplatz", lat = 51.1, lon = 6.15 }
        });
        Assert.Equal(HttpStatusCode.OK, ort.StatusCode);
        var nachOrt = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal("Marktplatz", nachOrt.GetProperty("ortNennung").GetString());
        Assert.Equal(51.1, nachOrt.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, nachOrt.GetProperty("geoLon").GetDouble(), 5);

        // Zeitpunkt setzen.
        var zeit = await BearbeitenAsync(app, cookie, beitragId, new
        {
            text = GueltigerText,
            zeitpunktAm = "2026-12-31T18:00:00+01:00"
        });
        Assert.Equal(HttpStatusCode.OK, zeit.StatusCode);
        var nachZeit = await EinzelbeitragAsync(app, beitragId);
        Assert.EndsWith("Z", nachZeit.GetProperty("zeitpunktAm").GetString());

        // Ort mit null leeren; Art und Zeit bleiben unveraendert.
        var leeren = await BearbeitenAsync(app, cookie, beitragId, new
        {
            text = GueltigerText,
            ort = (object?)null
        });
        Assert.Equal(HttpStatusCode.OK, leeren.StatusCode);
        var nachLeeren = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal(JsonValueKind.Null, nachLeeren.GetProperty("ortNennung").ValueKind);
        Assert.Equal(JsonValueKind.Null, nachLeeren.GetProperty("geoLat").ValueKind);
        Assert.Equal(JsonValueKind.Null, nachLeeren.GetProperty("geoLon").ValueKind);
        Assert.Equal("Biete", nachLeeren.GetProperty("art").GetString());
        Assert.EndsWith("Z", nachLeeren.GetProperty("zeitpunktAm").GetString());
    }

    [Fact]
    public async Task Patch_fehlendes_feld_laesst_alles_unveraendert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AnlegenAsync(app, cookie, new
        {
            text = GueltigerText,
            art = "Biete",
            idempotenz_schluessel = "s-1",
            ort = new { name = "Marktplatz", lat = 51.1, lon = 6.15 },
            zeitpunktAm = "2026-12-31T18:00:00+01:00"
        });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var bearbeiten = await BearbeitenAsync(app, cookie, beitragId, new { text = "Ein neuer Text fuer den Ort." });
        Assert.Equal(HttpStatusCode.OK, bearbeiten.StatusCode);

        var kopf = await EinzelbeitragAsync(app, beitragId);
        Assert.Equal("Biete", kopf.GetProperty("art").GetString());
        Assert.Equal("Marktplatz", kopf.GetProperty("ortNennung").GetString());
        Assert.Equal(51.1, kopf.GetProperty("geoLat").GetDouble(), 5);
        Assert.Equal(6.15, kopf.GetProperty("geoLon").GetDouble(), 5);
        Assert.EndsWith("Z", kopf.GetProperty("zeitpunktAm").GetString());
    }
}
