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

public class ThemaEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";

    static ThemaEndpunktTests()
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
        public int AnzahlKartenAnlage { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            AnzahlKartenAnlage++;
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public RwiDoppel Rwi { get; } = new();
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
                    services.AddSingleton<IRwiZugriff>(Rwi);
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
            "DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, thema, beitrag, konto_extern, konto_rolle, rolle, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort CASCADE;");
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
        TestAnwendung app, Guid ortId, string email, bool bestaetigt = true)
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

        if (bestaetigt)
        {
            await using var connection = new NpgsqlConnection(ConnectionString());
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

    private static async Task<HttpResponseMessage> AushangAnlegenAsync(
        TestAnwendung app, string? cookie, string? text, string? art, string? schluessel, string? thema = null)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = schluessel, thema }));
    }

    private static async Task<Guid> LeseBeitragIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<Guid> LeseThemaIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag").GetProperty("thema_id").GetGuid();
    }

    [Fact]
    public async Task Anlegen_mit_thema_201_und_einzelbeitrag_traegt_thema()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var einzel = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}");
        Assert.Equal(HttpStatusCode.OK, einzel.StatusCode);
        using var dokument = JsonDocument.Parse(await einzel.Content.ReadAsStringAsync());
        var kopf = dokument.RootElement.GetProperty("beitrag");
        var themaId = kopf.GetProperty("thema_id").GetGuid();
        Assert.NotEqual(Guid.Empty, themaId);
        Assert.Equal("Straßenlaterne", kopf.GetProperty("thema_name").GetString());

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM thema;");
        Assert.Equal(1, anzahl);
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Anlegen_anderer_schreibweise_kein_zweites_thema()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var erste = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteId = await LeseBeitragIdAsync(erste);

        var zweite = await AushangAnlegenAsync(
            app, cookie, "Ein zweiter Aushang zum selben Thema.", "Nachricht", "schluessel-2", "strassenlaterne");
        Assert.Equal(HttpStatusCode.Created, zweite.StatusCode);
        var zweiteId = await LeseBeitragIdAsync(zweite);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM thema;");
        Assert.Equal(1, anzahl);

        var ersteThema = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = ersteId });
        var zweiteThema = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = zweiteId });
        Assert.Equal(ersteThema, zweiteThema);
    }

    [Fact]
    public async Task Anlegen_thema_zu_kurz_400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "x");
        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(0, anzahl);
        var themen = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM thema;");
        Assert.Equal(0, themen);
        Assert.Equal(0, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Bearbeiten_setzt_neues_thema_200()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var angelegt = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, angelegt.StatusCode);
        var beitragId = await LeseBeitragIdAsync(angelegt);
        var vorher = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });

        var patch = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookie,
            new { text = "Ein neuer Text fuer den Aushang.", thema = "Gehweg" }));
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        var nachher = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.NotEqual(vorher, nachher);
        var name = await connection.ExecuteScalarAsync<string>(
            "SELECT name FROM thema WHERE thema_id = @Id;", new { Id = nachher });
        Assert.Equal("Gehweg", name);
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Bearbeiten_ohne_thema_laesst_zuordnung_unveraendert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var angelegt = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, angelegt.StatusCode);
        var beitragId = await LeseBeitragIdAsync(angelegt);
        var vorher = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });

        var patch = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookie,
            new { text = "Ein neuer Text fuer den Aushang." }));
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        var nachher = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(vorher, nachher);
    }

    [Fact]
    public async Task Bearbeiten_thema_dritter_403_und_ohne_sitzung_401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieVerfasser) = await RegistriereUndMeldeAnAsync(app, ortId, "verfasser@example.de");
        var (_, cookieDritter) = await RegistriereUndMeldeAnAsync(app, ortId, "dritter@example.de");

        var angelegt = await AushangAnlegenAsync(
            app, cookieVerfasser, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, angelegt.StatusCode);
        var beitragId = await LeseBeitragIdAsync(angelegt);

        var ohneSitzung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", null,
            new { text = "Ein neuer Text fuer den Aushang.", thema = "Gehweg" }));
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var dritter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/beitraege/{beitragId}", cookieDritter,
            new { text = "Ein neuer Text fuer den Aushang.", thema = "Gehweg" }));
        Assert.Equal(HttpStatusCode.Forbidden, dritter.StatusCode);

        var themen = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM thema;");
        Assert.Equal(1, themen);
    }

    [Fact]
    public async Task Themenseite_zwei_orte_neueste_zuerst_anzahl()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Orsbeck");

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortA, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortB, "b@example.de");

        var erste = await AushangAnlegenAsync(
            app, cookieA, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteId = await LeseBeitragIdAsync(erste);

        var zweite = await AushangAnlegenAsync(
            app, cookieB, "Ein Aushang aus dem Nachbarort zum selben Thema.", "Nachricht", "schluessel-2", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, zweite.StatusCode);
        var zweiteId = await LeseBeitragIdAsync(zweite);

        var themaId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = ersteId });

        await connection.ExecuteAsync(
            "UPDATE beitrag SET veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
            new { Am = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero), Id = ersteId });
        await connection.ExecuteAsync(
            "UPDATE beitrag SET veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
            new { Am = new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero), Id = zweiteId });

        // Gast liest A7 ohne Konto.
        var seite = await app.Client.GetAsync($"{Basis}/themen/{themaId}");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        var json = await seite.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var root = dokument.RootElement;
        Assert.Equal(themaId, root.GetProperty("thema_id").GetGuid());
        Assert.Equal("Straßenlaterne", root.GetProperty("name").GetString());
        Assert.Equal(2, root.GetProperty("anzahl").GetInt32());
        var beitraege = root.GetProperty("beitraege");
        Assert.Equal(2, beitraege.GetArrayLength());
        Assert.Equal(zweiteId, beitraege[0].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(ersteId, beitraege[1].GetProperty("beitrag_id").GetGuid());
        Assert.Equal("Orsbeck", beitraege[0].GetProperty("ort").GetString());
        Assert.Equal("Wassenberg", beitraege[1].GetProperty("ort").GetString());
        Assert.True(beitraege[0].GetProperty("text_anfang").GetString()!.Length <= 160);
        Assert.DoesNotContain("konto", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Themenseite_unveroeffentlicht_nicht_enthalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var erste = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteId = await LeseBeitragIdAsync(erste);

        var zweite = await AushangAnlegenAsync(
            app, cookie, "Ein zweiter Aushang zum selben Thema.", "Nachricht", "schluessel-2", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, zweite.StatusCode);
        var zweiteId = await LeseBeitragIdAsync(zweite);

        await connection.ExecuteAsync(
            "UPDATE beitrag SET zustand = 'unveroeffentlicht' WHERE beitrag_id = @Id;",
            new { Id = zweiteId });

        var themaId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = ersteId });

        var seite = await app.Client.GetAsync($"{Basis}/themen/{themaId}");
        Assert.Equal(HttpStatusCode.OK, seite.StatusCode);
        using var dokument = JsonDocument.Parse(await seite.Content.ReadAsStringAsync());
        Assert.Equal(1, dokument.RootElement.GetProperty("anzahl").GetInt32());
        Assert.Equal(ersteId, dokument.RootElement.GetProperty("beitraege")[0].GetProperty("beitrag_id").GetGuid());
    }

    [Fact]
    public async Task Themenseite_unbekannt_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        var seite = await app.Client.GetAsync($"{Basis}/themen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, seite.StatusCode);
    }

    [Fact]
    public async Task Themenseite_letzter_widerrufen_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var angelegt = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "schluessel-1", "Straßenlaterne");
        Assert.Equal(HttpStatusCode.Created, angelegt.StatusCode);
        var beitragId = await LeseBeitragIdAsync(angelegt);
        var themaId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT thema_id FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });

        var loeschen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{beitragId}", cookie));
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        var seite = await app.Client.GetAsync($"{Basis}/themen/{themaId}");
        Assert.Equal(HttpStatusCode.NotFound, seite.StatusCode);
    }
}
