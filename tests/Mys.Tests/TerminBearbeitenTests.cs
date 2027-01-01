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

public class TerminBearbeitenTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminBearbeitenTests()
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

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default) =>
            Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
            new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        return (kontoId, cookie!);
    }

    private static object TerminBody(
        DateTimeOffset beginn,
        DateTimeOffset ende,
        bool ganztaegig,
        string titel = "Sommerfest",
        string? beschreibung = "Ein Termin im Ortskalender.",
        string zeitzone = "Europe/Berlin",
        string sichtbarkeit = "oeffentlich",
        string? idempotenzSchluessel = null)
    {
        return new
        {
            titel,
            beschreibung,
            beginn_am = beginn,
            ende_am = ende,
            zeitzone,
            ganztaegig,
            kostenlos = true,
            veranstalter = "Heimatverein",
            sichtbarkeit,
            idempotenz_schluessel = idempotenzSchluessel ?? Guid.NewGuid().ToString()
        };
    }

    private static object BearbeitenBody(
        DateTimeOffset beginn,
        DateTimeOffset ende,
        bool ganztaegig,
        string titel = "Sommerfest",
        string? beschreibung = "Ein Termin im Ortskalender.",
        string zeitzone = "Europe/Berlin",
        string sichtbarkeit = "oeffentlich")
    {
        return new
        {
            titel,
            beschreibung,
            beginn_am = beginn,
            ende_am = ende,
            zeitzone,
            ganztaegig,
            sichtbarkeit
        };
    }

    private static async Task<(Guid TerminId, Guid BeitragId)> TerminAnlegenAsync(
        TestAnwendung app, string cookie, object body)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookie, body));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return (
            dokument.RootElement.GetProperty("termin_id").GetGuid(),
            dokument.RootElement.GetProperty("beitrag_id").GetGuid());
    }

    private static async Task<JsonElement> BeitragLesenAsync(
        TestAnwendung app, Guid beitragId, string? cookie)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag").Clone();
    }

    [Fact]
    public async Task VerfasserAendertBeginnUndEnde()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var (terminId, beitragId) = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var neuerBeginn = new DateTimeOffset(2027, 6, 16, 18, 0, 0, TimeSpan.FromHours(2));
        var neuesEnde = new DateTimeOffset(2027, 6, 16, 20, 0, 0, TimeSpan.FromHours(2));
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookie,
            BearbeitenBody(neuerBeginn, neuesEnde, ganztaegig: false)));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var kopf = await BeitragLesenAsync(app, beitragId, cookie);
        var termin = kopf.GetProperty("termin");
        Assert.Equal(neuerBeginn, DateTimeOffset.Parse(termin.GetProperty("beginn_am").GetString()!));
        Assert.Equal(neuesEnde, DateTimeOffset.Parse(termin.GetProperty("ende_am").GetString()!));
        Assert.False(termin.GetProperty("ganztaegig").GetBoolean());
        Assert.Equal("geplant", termin.GetProperty("zustand").GetString());
    }

    [Fact]
    public async Task FremdesKontoGastUndUnbekannteKennungWerdenAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieVerfasser) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieZweiter) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var (terminId, _) = await TerminAnlegenAsync(app, cookieVerfasser, TerminBody(beginn, ende, ganztaegig: false));

        var neuerBeginn = new DateTimeOffset(2027, 6, 16, 18, 0, 0, TimeSpan.FromHours(2));
        var neuesEnde = new DateTimeOffset(2027, 6, 16, 20, 0, 0, TimeSpan.FromHours(2));
        var body = BearbeitenBody(neuerBeginn, neuesEnde, ganztaegig: false);

        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookieZweiter, body));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        var gast = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", null, body));
        Assert.Equal(HttpStatusCode.Unauthorized, gast.StatusCode);

        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{Guid.NewGuid()}", cookieVerfasser, body));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task VerfasserMachtTerminGanztags()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var (terminId, beitragId) = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var ganztagsBeginn = new DateTimeOffset(2027, 6, 15, 0, 0, 0, TimeSpan.FromHours(2));
        var ganztagsEnde = new DateTimeOffset(2027, 6, 16, 0, 0, 0, TimeSpan.FromHours(2));
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookie,
            BearbeitenBody(ganztagsBeginn, ganztagsEnde, ganztaegig: true)));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var kopf = await BeitragLesenAsync(app, beitragId, cookie);
        var termin = kopf.GetProperty("termin");
        Assert.True(termin.GetProperty("ganztaegig").GetBoolean());
        Assert.Equal(
            new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.Zero),
            DateTimeOffset.Parse(termin.GetProperty("ende_am").GetString()!).ToUniversalTime());
    }

    [Fact]
    public async Task GanztagsMitZehnBisZwoelfWirdAbgelehnt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var (terminId, _) = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var zehn = new DateTimeOffset(2027, 6, 15, 10, 0, 0, TimeSpan.FromHours(2));
        var zwoelf = new DateTimeOffset(2027, 6, 15, 12, 0, 0, TimeSpan.FromHours(2));
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookie,
            BearbeitenBody(zehn, zwoelf, ganztaegig: true)));
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
    }

    [Fact]
    public async Task NachAenderungBleibtNeuerZeitraumBeiAbsageErhalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var (terminId, beitragId) = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var neuerBeginn = new DateTimeOffset(2027, 6, 17, 18, 0, 0, TimeSpan.FromHours(2));
        var neuesEnde = new DateTimeOffset(2027, 6, 17, 20, 0, 0, TimeSpan.FromHours(2));
        var aenderung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookie,
            BearbeitenBody(neuerBeginn, neuesEnde, ganztaegig: false)));
        Assert.Equal(HttpStatusCode.OK, aenderung.StatusCode);

        var absage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookie,
            new { absage_grund = "Fällt aus" }));
        Assert.Equal(HttpStatusCode.OK, absage.StatusCode);

        var kopf = await BeitragLesenAsync(app, beitragId, cookie);
        var termin = kopf.GetProperty("termin");
        Assert.Equal("abgesagt", termin.GetProperty("zustand").GetString());
        Assert.Equal(neuerBeginn, DateTimeOffset.Parse(termin.GetProperty("beginn_am").GetString()!));
        Assert.Equal(neuesEnde, DateTimeOffset.Parse(termin.GetProperty("ende_am").GetString()!));
    }
}
