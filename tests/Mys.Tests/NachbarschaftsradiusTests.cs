using System.Net;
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
/// Prüfungen WP-13-08 Teil A: Systemeinstellung Nachbarschaftsradius (E-MYS-196,
/// datastructure.md § 61).
/// </summary>
public class NachbarschaftsradiusTests
{
    private const string Basis = "/api/mys/v1";

    static NachbarschaftsradiusTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString, int? radiusM = null)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                if (radiusM is not null)
                {
                    builder.UseSetting("MeetYourStreet:Nachbarschaft:RadiusM", radiusM.Value.ToString());
                }

                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IRwiZugriff>();
                    services.AddSingleton<IRwiZugriff>(new TestRwiZugriff());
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

    private static async Task<Guid> OrtAnlegenAsync(string geonamesId, string name, double lat, double lon)
    {
        var repository = new OrtRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = "DE",
            Name = name,
            NameNormalisiert = OrtsnameNormalisierer.Normalisiere(name),
            FeatureClass = "P",
            FeatureCode = "PPL",
            AnkerLat = lat,
            AnkerLon = lon,
            RasterZelle = Rasterzelle.Berechne(lat, lon),
            UmkreisM = 8000,
            GueltigVon = DateTimeOffset.UtcNow,
            ZuletztGesehenAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task NachbarAnlegenAsync(Guid ortId, Guid nachbarId, int entfernungM, int rang)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO ort_nachbar (ort_id, nachbar_ort_id, entfernung_m, rang, berechnet_am, quell_fassung)
            VALUES (@OrtId, @NachbarId, @EntfernungM, @Rang, @Jetzt, '1');
            """, new
            {
                OrtId = ortId,
                NachbarId = nachbarId,
                EntfernungM = entfernungM,
                Rang = rang,
                Jetzt = DateTimeOffset.UtcNow
            });
    }

    private static async Task<JsonElement> GetAsync(
        TestAnwendung app, string pfad, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.GetAsync(pfad);
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public void Pruefe_Vorgabe_und_Grenzen()
    {
        Assert.Equal(8000, Nachbarschaftsradius.Pruefe(null));
        Assert.Equal(8000, Nachbarschaftsradius.Pruefe(""));
        Assert.Equal(8000, Nachbarschaftsradius.Pruefe("   "));
        Assert.Equal(1000, Nachbarschaftsradius.Pruefe("1000"));
        Assert.Equal(50000, Nachbarschaftsradius.Pruefe("50000"));
        Assert.Equal(8000, Nachbarschaftsradius.Pruefe("8000"));
    }

    [Theory]
    [InlineData("999")]
    [InlineData("50001")]
    [InlineData("abc")]
    [InlineData("8000,5")]
    [InlineData("-1")]
    public void Pruefe_ungueltig_wirft_deutsche_Meldung(string wert)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Nachbarschaftsradius.Pruefe(wert));
        Assert.Contains("MeetYourStreet:Nachbarschaft:RadiusM", ex.Message);
        Assert.Contains("1000", ex.Message);
        Assert.Contains("50000", ex.Message);
        Assert.Contains(wert, ex.Message);
    }

    [Fact]
    public async Task Meta_enthaelt_nachbarschaft_radiusM()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());
        var meta = await GetAsync(app, $"{Basis}/meta");
        Assert.True(meta.GetProperty("mys").GetBoolean());
        Assert.True(meta.GetProperty("rwi").GetBoolean());
        Assert.Equal(8000, meta.GetProperty("nachbarschaft").GetProperty("radiusM").GetInt32());
    }

    [Fact]
    public async Task Nachbarn_werden_nach_Radius_abgeschnitten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ankerId = await OrtAnlegenAsync("2813786", "Wassenberg", 51.09, 6.15);
        var nahId = await OrtAnlegenAsync("2813787", "Nahort", 51.10, 6.16);
        var fernId = await OrtAnlegenAsync("2813788", "Fernort", 51.20, 6.26);
        await NachbarAnlegenAsync(ankerId, nahId, 5000, 1);
        await NachbarAnlegenAsync(ankerId, fernId, 30000, 2);

        // Vorgabe 8000: nur der 5-km-Nachbar.
        await using (var app8000 = new TestAnwendung(ConnectionString()))
        {
            var nachbarn = await GetAsync(app8000, $"{Basis}/orte/{ankerId}/nachbarn");
            var liste = nachbarn.GetProperty("nachbarn").EnumerateArray().ToList();
            Assert.Single(liste);
            Assert.Equal(nahId, liste[0].GetProperty("ort_id").GetGuid());
        }

        // Radius 40000: beide Nachbarn, Ordnung rang.
        await using (var app40000 = new TestAnwendung(ConnectionString(), 40000))
        {
            var nachbarn = await GetAsync(app40000, $"{Basis}/orte/{ankerId}/nachbarn");
            var liste = nachbarn.GetProperty("nachbarn").EnumerateArray().ToList();
            Assert.Equal(2, liste.Count);
            Assert.Equal(nahId, liste[0].GetProperty("ort_id").GetGuid());
            Assert.Equal(fernId, liste[1].GetProperty("ort_id").GetGuid());
        }
    }
}
