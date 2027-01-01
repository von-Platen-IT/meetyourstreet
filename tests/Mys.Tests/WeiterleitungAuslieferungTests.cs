using System.Net;
using System.Reflection;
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

public class WeiterleitungAuslieferungTests
{
    private const string AlteHeimatadresse = "https://alt.test";
    private const string NeueHeimatadresse = "https://neu.test";

    static WeiterleitungAuslieferungTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestVersandNaht : IVersandNaht
    {
        public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString, string? pfadbasis = null)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", AlteHeimatadresse);

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                if (pfadbasis is not null)
                {
                    builder.UseSetting("MeetYourStreet:Pfadbasis", pfadbasis);
                }
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IVersandNaht>();
                    services.AddSingleton<IVersandNaht>(new TestVersandNaht());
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

    private static async Task WeiterleitungAnlegenAsync(string alteAdresse, string neueAdresse)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO weiterleitung (alte_adresse, neue_adresse, neue_kennung, beitrag_id, angelegt_am)
            VALUES (@alteAdresse, @neueAdresse, NULL, NULL, now());
            """,
            new { alteAdresse, neueAdresse });
    }

    private static async Task<HttpResponseMessage> SendeAsync(HttpClient client, HttpMethod methode, string adresse)
    {
        using var request = new HttpRequestMessage(methode, adresse);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task AlteAdresse_mit_Host_der_alten_Heimatadresse_wird_301_umgeleitet()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        var alteAdresse = $"{AlteHeimatadresse}/b/{beitragId:D}";
        var neueAdresse = $"{NeueHeimatadresse}/b/{beitragId:D}";
        await WeiterleitungAnlegenAsync(alteAdresse, neueAdresse);

        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await SendeAsync(app.Client, HttpMethod.Get, alteAdresse);

        Assert.Equal(HttpStatusCode.MovedPermanently, antwort.StatusCode);
        Assert.Equal(neueAdresse, antwort.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Unbekannte_Adresse_wird_nicht_umgeleitet()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        await WeiterleitungAnlegenAsync(
            $"{AlteHeimatadresse}/b/{beitragId:D}",
            $"{NeueHeimatadresse}/b/{beitragId:D}");

        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await SendeAsync(app.Client, HttpMethod.Get, $"{AlteHeimatadresse}/b/{Guid.NewGuid():D}");

        Assert.NotEqual(HttpStatusCode.MovedPermanently, antwort.StatusCode);
        Assert.False(antwort.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Neue_Adresse_wird_nicht_umgeleitet()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        var neueAdresse = $"{NeueHeimatadresse}/b/{beitragId:D}";
        await WeiterleitungAnlegenAsync($"{AlteHeimatadresse}/b/{beitragId:D}", neueAdresse);

        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await SendeAsync(app.Client, HttpMethod.Get, neueAdresse);

        Assert.NotEqual(HttpStatusCode.MovedPermanently, antwort.StatusCode);
        Assert.False(antwort.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Post_auf_alte_Adresse_wird_nicht_umgeleitet()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        var alteAdresse = $"{AlteHeimatadresse}/b/{beitragId:D}";
        await WeiterleitungAnlegenAsync(alteAdresse, $"{NeueHeimatadresse}/b/{beitragId:D}");

        await using var app = new TestAnwendung(ConnectionString());

        var antwort = await SendeAsync(app.Client, HttpMethod.Post, alteAdresse);

        Assert.NotEqual(HttpStatusCode.MovedPermanently, antwort.StatusCode);
        Assert.False(antwort.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Privates_Objekt_ohne_Weiterleitung_wird_nicht_umgeleitet()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        await WeiterleitungAnlegenAsync(
            $"{AlteHeimatadresse}/b/{beitragId:D}",
            $"{NeueHeimatadresse}/b/{beitragId:D}");

        await using var app = new TestAnwendung(ConnectionString());

        // Private Objekte (Konten, Nachrichten) erhalten keine Zeile in weiterleitung (E30, § 5.6).
        var antwort = await SendeAsync(app.Client, HttpMethod.Get, $"{AlteHeimatadresse}/n/{Guid.NewGuid():D}");

        Assert.NotEqual(HttpStatusCode.MovedPermanently, antwort.StatusCode);
        Assert.False(antwort.Headers.Contains("Location"));
    }

    [Fact]
    public async Task Mit_Pfadbasis_wirkt_die_Umleitung_nur_innerhalb_der_mys_Pfadbasis()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await SchemaAnwendenAsync(connection);
        }

        var beitragId = Guid.NewGuid();
        var alteAdresse = $"{AlteHeimatadresse}/verein/mys/b/{beitragId:D}";
        var neueAdresse = $"{NeueHeimatadresse}/verein/mys/b/{beitragId:D}";
        await WeiterleitungAnlegenAsync(alteAdresse, neueAdresse);

        await using var app = new TestAnwendung(ConnectionString(), "/verein/mys");

        var innerhalb = await SendeAsync(app.Client, HttpMethod.Get, alteAdresse);
        Assert.Equal(HttpStatusCode.MovedPermanently, innerhalb.StatusCode);
        Assert.Equal(neueAdresse, innerhalb.Headers.Location?.ToString());

        var ausserhalb = await SendeAsync(app.Client, HttpMethod.Get, $"{AlteHeimatadresse}/b/{beitragId:D}");
        Assert.NotEqual(HttpStatusCode.MovedPermanently, ausserhalb.StatusCode);
        Assert.False(ausserhalb.Headers.Contains("Location"));
    }
}
