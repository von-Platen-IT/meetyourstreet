using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class VoreinstellungEndpunkteTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1/konto/voreinstellungen";

    static VoreinstellungEndpunkteTests()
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

    private sealed class TestAnwendung : IAsyncDisposable
    {
        private readonly Dictionary<string, string?> _vorher = new();

        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");
            Setze("MeetYourStreet__Testbetrieb", "false");
            Setze("MeetYourStreet__Testprotokoll", "false");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IVersandNaht>();
                    services.AddSingleton<IVersandNaht>(Naht);
                });
            });

            Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });
        }

        private void Setze(string name, string? wert)
        {
            _vorher[name] = Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, wert);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
            foreach (var paar in _vorher)
            {
                Environment.SetEnvironmentVariable(paar.Key, paar.Value);
            }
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

    private static async Task<(Guid KontoId, string Token)> RegistriereUeberEndpunktAsync(
        TestAnwendung app,
        Guid ortId,
        string email = "anna@example.de")
    {
        var antwort = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();
        var token = app.Naht.Auftraege.Last().Token;
        return (kontoId, token);
    }

    private static async Task<string> MeldeAnAsync(
        TestAnwendung app,
        string email = "anna@example.de",
        string passwort = GueltigesPasswort,
        string? geraet = "geraet-1")
    {
        var antwort = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort, geraeteKennung = geraet });
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var cookie = LeseSitzungCookie(antwort);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        return cookie!;
    }

    [Fact]
    public async Task GetOhneZeileLiefertVorgaben()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var root = dokument.RootElement;
        Assert.Equal("nicht_bestimmt", root.GetProperty("art").GetString());
        Assert.Equal(ortId, root.GetProperty("ortId").GetGuid());
        Assert.Equal("Wassenberg", root.GetProperty("ortName").GetString());
        Assert.Equal("nachbarschaft", root.GetProperty("empfaengerkreis").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("zeitVon").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("zeitBis").ValueKind);
    }

    [Fact]
    public async Task PatchArtUndEmpfaengerkreisIstIdempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var body = new { art = "gesuch", empfaengerkreis = "heimatort" };
        var erste = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie, body));
        Assert.Equal(HttpStatusCode.OK, erste.StatusCode);

        var zweite = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie, body));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);

        var lesen = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, lesen.StatusCode);
        using var dokument = JsonDocument.Parse(await lesen.Content.ReadAsStringAsync());
        Assert.Equal("gesuch", dokument.RootElement.GetProperty("art").GetString());
        Assert.Equal("heimatort", dokument.RootElement.GetProperty("empfaengerkreis").GetString());
    }

    [Fact]
    public async Task UnbekanntesFeldIst400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie,
            new { unbekannt = "x" }));
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
    }

    [Fact]
    public async Task EmpfaengerkreisQuatschIst400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie,
            new { empfaengerkreis = "quatsch" }));
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
    }

    [Fact]
    public async Task NurZeitVonOhneZeitBisIst400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie,
            new { zeitVon = "08:00" }));
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
    }

    [Fact]
    public async Task OhneSitzungIst401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        var lesen = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, null));
        Assert.Equal(HttpStatusCode.Unauthorized, lesen.StatusCode);

        var aendern = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, null,
            new { art = "gesuch" }));
        Assert.Equal(HttpStatusCode.Unauthorized, aendern.StatusCode);
    }

    [Fact]
    public async Task KontoloeschungEntferntZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var patch = await app.Client.SendAsync(MitCookie(HttpMethod.Patch, Basis, cookie,
            new { art = "gesuch" }));
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        var vorher = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_voreinstellung WHERE konto_id = @KontoId;",
            new { KontoId = kontoId });
        Assert.Equal(1, vorher);

        var loeschen = await app.Client.SendAsync(MitCookie(HttpMethod.Delete, $"{KontoBasis}/konto", cookie));
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        var nachher = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_voreinstellung WHERE konto_id = @KontoId;",
            new { KontoId = kontoId });
        Assert.Equal(0, nachher);
    }
}
