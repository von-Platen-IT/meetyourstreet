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

public class TerminGanztagsTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminGanztagsTests()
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

    private static async Task<HttpResponseMessage> TerminSendenAsync(
        TestAnwendung app, string cookie, object body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookie, body));
    }

    private static async Task<Guid> TerminAnlegenAsync(
        TestAnwendung app, string cookie, object body)
    {
        var antwort = await TerminSendenAsync(app, cookie, body);
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("termin_id").GetGuid();
    }

    private static async Task<JsonElement> TageslisteAsync(
        TestAnwendung app, string cookie, Guid ortId, string tag)
    {
        var pfad = $"{Basis}/termine?ort_id={ortId}&von={tag}&bis={tag}&zeitzone=Europe/Berlin";
        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, pfad, cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("termine").Clone();
    }

    private static bool EnthaeltTermin(JsonElement liste, Guid terminId)
    {
        foreach (var eintrag in liste.EnumerateArray())
        {
            if (eintrag.GetProperty("termin_id").GetGuid() == terminId)
            {
                return true;
            }
        }

        return false;
    }

    [Fact]
    public async Task GanztagsFruehjahrsUmstellung23Stunden()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // 2027-03-28 00:00 +01:00 bis 2027-03-29 00:00 +02:00 (23 h).
        var beginn = new DateTimeOffset(2027, 3, 28, 0, 0, 0, TimeSpan.FromHours(1));
        var ende = new DateTimeOffset(2027, 3, 29, 0, 0, 0, TimeSpan.FromHours(2));
        var terminId = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: true));

        var termin = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(termin);
        Assert.True(termin!.Ganztaegig);
        Assert.Equal(new DateTimeOffset(2027, 3, 28, 22, 0, 0, TimeSpan.Zero), termin.EndeAm);
    }

    [Fact]
    public async Task GanztagsHerbstUmstellung25Stunden()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // 2027-10-31 00:00 +02:00 bis 2027-11-01 00:00 +01:00 (25 h).
        var beginn = new DateTimeOffset(2027, 10, 31, 0, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 11, 1, 0, 0, 0, TimeSpan.FromHours(1));
        var terminId = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: true));

        var termin = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(termin);
        Assert.True(termin!.Ganztaegig);
        Assert.Equal(new DateTimeOffset(2027, 10, 31, 23, 0, 0, TimeSpan.Zero), termin.EndeAm);
    }

    [Fact]
    public async Task GanztagsMitBeginn0900WirdAbgelehnt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 3, 28, 9, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 3, 29, 0, 0, 0, TimeSpan.FromHours(2));
        var antwort = await TerminSendenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: true));

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        Assert.Contains(
            "Bei einem ganztägigen Termin müssen Beginn und Ende auf Mitternacht in der Zeitzone des Termins liegen.",
            json);
    }

    [Fact]
    public async Task Termin2000Bis2200ErscheintAmSelbenTag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var terminId = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var liste = await TageslisteAsync(app, cookie, ortId, "2027-06-15");
        Assert.True(EnthaeltTermin(liste, terminId));
    }

    [Fact]
    public async Task Termin2300Bis0100ErscheintAnBeidenTagen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 23, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 16, 1, 0, 0, TimeSpan.FromHours(2));
        var terminId = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var ersterTag = await TageslisteAsync(app, cookie, ortId, "2027-06-15");
        var zweiterTag = await TageslisteAsync(app, cookie, ortId, "2027-06-16");
        Assert.True(EnthaeltTermin(ersterTag, terminId));
        Assert.True(EnthaeltTermin(zweiterTag, terminId));
    }

    [Fact]
    public async Task AbgesagterTerminBleibtMitGrundInTagesliste()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2027, 6, 15, 20, 0, 0, TimeSpan.FromHours(2));
        var ende = new DateTimeOffset(2027, 6, 15, 22, 0, 0, TimeSpan.FromHours(2));
        var terminId = await TerminAnlegenAsync(app, cookie, TerminBody(beginn, ende, ganztaegig: false));

        var absage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookie,
            new { absage_grund = "Fällt aus" }));
        Assert.Equal(HttpStatusCode.OK, absage.StatusCode);

        var liste = await TageslisteAsync(app, cookie, ortId, "2027-06-15");
        var gefunden = false;
        foreach (var eintrag in liste.EnumerateArray())
        {
            if (eintrag.GetProperty("termin_id").GetGuid() != terminId)
            {
                continue;
            }

            gefunden = true;
            Assert.Equal("abgesagt", eintrag.GetProperty("zustand").GetString());
            Assert.Equal("Fällt aus", eintrag.GetProperty("absage_grund").GetString());
        }

        Assert.True(gefunden);
    }
}
