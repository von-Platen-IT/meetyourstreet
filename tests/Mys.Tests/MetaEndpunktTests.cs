using System.Net;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Web;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class MetaEndpunktTests
{
    private const string Basis = "/api/mys/v1";

    static MetaEndpunktTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
        }
    }

    private sealed class TestRwiErreichbarkeit : IRwiErreichbarkeit
    {
        public bool Erreichbar { get; set; } = true;
        public int Aufrufe { get; private set; }

        public Task<bool> IstErreichbarAsync(CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(Erreichbar);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestRwiZugriff Rwi { get; } = new();
        public TestRwiErreichbarkeit RwiErreichbarkeit { get; } = new();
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
                    services.RemoveAll<IRwiZugriff>();
                    services.AddSingleton<IRwiZugriff>(Rwi);
                    services.RemoveAll<IRwiErreichbarkeit>();
                    services.AddSingleton<IRwiErreichbarkeit>(RwiErreichbarkeit);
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

    private static async Task<JsonElement> GetAsync(
        HttpClient client, string pfad, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await client.GetAsync(pfad);
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public async Task KopfzustandBeispielUndGegenbeispiel()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        // Beispiel: RWI erreichbar -> 200 { mys: true, rwi: true }.
        app.RwiErreichbarkeit.Erreichbar = true;
        var erreichbar = await GetAsync(app.Client, $"{Basis}/meta");
        Assert.True(erreichbar.GetProperty("mys").GetBoolean());
        Assert.True(erreichbar.GetProperty("rwi").GetBoolean());
        Assert.Equal(1, app.RwiErreichbarkeit.Aufrufe);

        // Gegenbeispiel: RWI nicht erreichbar -> 200 { mys: true, rwi: false }, kein Fehler.
        app.RwiErreichbarkeit.Erreichbar = false;
        var nichtErreichbar = await GetAsync(app.Client, $"{Basis}/meta");
        Assert.True(nichtErreichbar.GetProperty("mys").GetBoolean());
        Assert.False(nichtErreichbar.GetProperty("rwi").GetBoolean());
        Assert.Equal(2, app.RwiErreichbarkeit.Aufrufe);

        // Abgrenzung: kein Kartenaufruf ueber IRwiZugriff aus /meta.
        Assert.Equal(0, app.Rwi.Aufrufe);
    }

    [Fact]
    public async Task EigeneDatenbankNichtErreichbarLiefert503()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");
        var vorher = Environment.GetEnvironmentVariable("ConnectionStrings__Mys");
        var kaputt = "Host=127.0.0.1;Port=1;Database=mys_test;Username=mys;Password=kaputt;Timeout=1";
        Environment.SetEnvironmentVariable("ConnectionStrings__Mys", kaputt);

        try
        {
            await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IRwiErreichbarkeit>();
                    services.AddSingleton<IRwiErreichbarkeit>(new TestRwiErreichbarkeit());
                });
            });

            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });

            await GetAsync(client, $"{Basis}/meta", HttpStatusCode.ServiceUnavailable);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", vorher);
        }
    }

    [Fact]
    public async Task OeffentlichkeitUndAbgrenzung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        // Oeffentlichkeit: Gast ohne Sitzung liest /meta; kein Sitzungszwang.
        var meta = await GetAsync(app.Client, $"{Basis}/meta");
        Assert.True(meta.GetProperty("mys").GetBoolean());
        Assert.True(meta.GetProperty("rwi").GetBoolean());

        // Abgrenzung: der Endpunkt MetaEndpunkte loest selbst keinen Echtzeithinweis aus:
        // kein Hub/SignalR in seinen Typen.
        var felder = typeof(MetaEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(felder, f =>
            f.FieldType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
            || f.FieldType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase));
        var methoden = typeof(MetaEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));

        // Abgrenzung: IRwiZugriff unveraendert (keine Erreichbarkeitsmethode dort).
        var zugriffMethoden = typeof(IRwiZugriff).GetMethods(BindingFlags.Public | BindingFlags.Instance);
        Assert.Equal(3, zugriffMethoden.Length);
        Assert.DoesNotContain(zugriffMethoden, m => m.Name.Contains("Erreichbar", StringComparison.Ordinal));
    }
}
