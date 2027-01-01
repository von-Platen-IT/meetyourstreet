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

public class KontoLesenEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string Basis = "/api/mys/v1/konto";

    static KontoLesenEndpunktTests()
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

    private static HttpRequestMessage MitCookie(HttpMethod methode, string pfad, string? cookie)
    {
        var request = new HttpRequestMessage(methode, pfad);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"mys_sitzung={cookie}");
        }

        return request;
    }

    private static async Task<Guid> RegistriereUndBestaetigeAsync(
        TestAnwendung app,
        Guid ortId,
        string email,
        string anzeigename)
    {
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename, ortId });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();
        var token = app.Naht.Auftraege.Last().Token;

        var bestaetigung = await app.Client.PostAsJsonAsync($"{Basis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);
        return kontoId;
    }

    private static async Task<string> MeldeAnAsync(
        TestAnwendung app,
        string email,
        string? geraet = "geraet-1")
    {
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = geraet });
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var cookie = LeseSitzungCookie(antwort);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        return cookie!;
    }

    [Fact]
    public async Task EigenesKontoLesenLiefertKopfUnd401OhneSitzung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var kontoId = await RegistriereUndBestaetigeAsync(app, ortId, "anna@example.de", "Anna");
        var cookie = await MeldeAnAsync(app, "anna@example.de");

        var ohneCookie = await app.Client.GetAsync(Basis);
        Assert.Equal(HttpStatusCode.Unauthorized, ohneCookie.StatusCode);

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Contains("no-store", antwort.Headers.CacheControl?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var root = dokument.RootElement;
        Assert.Equal(kontoId, root.GetProperty("konto_id").GetGuid());
        Assert.Equal("Anna", root.GetProperty("anzeigename").GetString());
        Assert.Equal(ortId, root.GetProperty("ort_id").GetGuid());
        Assert.Equal("Wassenberg", root.GetProperty("ort").GetString());
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitUnbestaetigt, root.GetProperty("ortszugehoerigkeit_status").GetString());
        Assert.Equal(KontoRegeln.ZustandAktiv, root.GetProperty("zustand").GetString());

        Assert.DoesNotContain("passwort", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", json, StringComparison.OrdinalIgnoreCase);

        var abmeldung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/abmeldung", cookie));
        Assert.Equal(HttpStatusCode.NoContent, abmeldung.StatusCode);

        var nachAbmeldung = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, nachAbmeldung.StatusCode);
    }

    [Fact]
    public async Task ZweitesKontoSiehtNurSeinenEigenenAnzeigenamen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var ersteId = await RegistriereUndBestaetigeAsync(app, ortId, "anna@example.de", "Anna");
        var zweiteId = await RegistriereUndBestaetigeAsync(app, ortId, "bernd@example.de", "Bernd");

        var cookieZweite = await MeldeAnAsync(app, "bernd@example.de");
        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookieZweite));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var root = dokument.RootElement;
        Assert.Equal(zweiteId, root.GetProperty("konto_id").GetGuid());
        Assert.NotEqual(ersteId, root.GetProperty("konto_id").GetGuid());
        Assert.Equal("Bernd", root.GetProperty("anzeigename").GetString());
        Assert.DoesNotContain("Anna", json);
    }

    [Fact]
    public async Task FehlenderOrtErgibtNullOhneAbbruch()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());
        var konten = new KontoRepository(Db());
        var kontoId = await konten.AnlegenAsync(new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = "ohneort@example.de",
            Anzeigename = "Ohne Ort",
            PasswortHash = PasswortHasher.Hashe(GueltigesPasswort),
            SicherheitsStempel = TokenHasher.ErzeugeToken(),
            OrtId = null,
            OrtszugehoerigkeitStatus = null,
            Zustand = KontoRegeln.ZustandGeloescht,
            GeloeschtAm = DateTimeOffset.UtcNow,
            ErstelltAm = DateTimeOffset.UtcNow
        });

        var ablaeufe = (KontoAblaeufe)app.Factory.Services.GetRequiredService<IKontoAblaeufe>();
        var ergebnis = await ablaeufe.KontoLesenAsync(kontoId);
        Assert.NotNull(ergebnis);
        Assert.Equal(kontoId, ergebnis!.KontoId);
        Assert.Null(ergebnis.OrtId);
        Assert.Null(ergebnis.Ort);
        Assert.Equal("Ohne Ort", ergebnis.Anzeigename);
    }

    [Fact]
    public async Task MetaBleibtUnveraendert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());
        var antwort = await app.Client.GetAsync("/api/mys/v1/meta");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var root = dokument.RootElement;
        Assert.True(root.TryGetProperty("mys", out _));
        Assert.True(root.TryGetProperty("rwi", out _));
        Assert.False(root.TryGetProperty("ort", out _));
        Assert.False(root.TryGetProperty("anzeigename", out _));
    }
}
