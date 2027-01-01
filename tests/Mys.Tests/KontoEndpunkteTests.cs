using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class KontoEndpunkteTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string Basis = "/api/mys/v1/konto";

    static KontoEndpunkteTests()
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

        public TestAnwendung(
            string connectionString,
            bool testbetrieb = false,
            bool testprotokoll = false,
            string? protokollPfad = null)
        {
            // Program.cs liest die Konfiguration vor dem Host-Build; deshalb ueber
            // Umgebungsvariablen (doppelter Unterstrich = Abschnittstrenner).
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");
            Setze("MeetYourStreet__Testbetrieb", testbetrieb ? "true" : "false");
            Setze("MeetYourStreet__Testprotokoll", testprotokoll ? "true" : "false");
            if (protokollPfad is not null)
            {
                Setze("MeetYourStreet__TestprotokollPfad", protokollPfad);
            }

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    if (!testbetrieb)
                    {
                        services.RemoveAll<IVersandNaht>();
                        services.AddSingleton<IVersandNaht>(Naht);
                    }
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
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/registrierung",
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
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email, passwort, geraeteKennung = geraet });
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var cookie = LeseSitzungCookie(antwort);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        return cookie!;
    }

    [Fact]
    public async Task RegistrierungUeberEndpunktUndAnmeldungSetztHttpOnlyCookie()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        var registrierung = await app.Client.PostAsJsonAsync($"{Basis}/registrierung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var registrierungJson = await registrierung.Content.ReadAsStringAsync();
        Assert.Single(app.Naht.Auftraege);
        var token = app.Naht.Auftraege[0].Token;
        Assert.DoesNotContain(token, registrierungJson);

        var bestaetigung = await app.Client.PostAsJsonAsync($"{Basis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        var anmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);

        var anmeldungJson = await anmeldung.Content.ReadAsStringAsync();
        Assert.DoesNotContain(token, anmeldungJson);

        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        Assert.DoesNotContain(cookie!, anmeldungJson);

        var setCookie = anmeldung.Headers.GetValues("Set-Cookie")
            .Single(w => w.StartsWith("mys_sitzung=", StringComparison.Ordinal));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", setCookie, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("no-store", anmeldung.Headers.CacheControl?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        var sitzungen = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie));
        Assert.Equal(HttpStatusCode.OK, sitzungen.StatusCode);
        var sitzungenJson = await sitzungen.Content.ReadAsStringAsync();
        Assert.DoesNotContain("schluessel", sitzungenJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(cookie!, sitzungenJson);

        var konto = await new KontoRepository(Db()).LadenNachEmailNormalisiertAsync("anna@example.de");
        Assert.NotNull(konto);
        Assert.NotNull(konto!.EmailBestaetigtAm);
    }

    [Fact]
    public async Task FalschesPasswortLiefert401UndKeinCookie()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);

        var anmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = "FalschesPasswort123" });
        Assert.Equal(HttpStatusCode.Unauthorized, anmeldung.StatusCode);
        Assert.Null(LeseSitzungCookie(anmeldung));

        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId;", new { KontoId = kontoId }));
    }

    [Fact]
    public async Task OhneCookieLiefert401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        var sitzungen = await app.Client.GetAsync($"{Basis}/sitzungen");
        Assert.Equal(HttpStatusCode.Unauthorized, sitzungen.StatusCode);

        var abmeldung = await app.Client.PostAsync($"{Basis}/abmeldung", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, abmeldung.StatusCode);

        var loeschen = await app.Client.DeleteAsync($"{Basis}/konto");
        Assert.Equal(HttpStatusCode.Unauthorized, loeschen.StatusCode);
    }

    [Fact]
    public async Task GesperrtesKontoWirdAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var ablaeufe = app.Factory.Services.GetRequiredService<IKontoAblaeufe>();
        await ablaeufe.SperrenAsync(kontoId, "Verstoss gegen Regeln");

        var sitzungen = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, sitzungen.StatusCode);

        var anmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort });
        Assert.Equal(HttpStatusCode.Unauthorized, anmeldung.StatusCode);
    }

    [Fact]
    public async Task AbmeldenEinerSitzungLaesstAndereGueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie1 = await MeldeAnAsync(app, geraet: "geraet-1");
        var cookie2 = await MeldeAnAsync(app, geraet: "geraet-2");

        var abmeldung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/abmeldung", cookie1));
        Assert.Equal(HttpStatusCode.NoContent, abmeldung.StatusCode);

        var erste = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie1));
        Assert.Equal(HttpStatusCode.Unauthorized, erste.StatusCode);

        var zweite = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie2));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);

        var widerrufen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId AND widerrufen_am IS NOT NULL;",
            new { KontoId = kontoId });
        var offen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId AND widerrufen_am IS NULL;",
            new { KontoId = kontoId });
        Assert.Equal(1, widerrufen);
        Assert.Equal(1, offen);
    }

    [Fact]
    public async Task AbmeldenAlleWiderruftAlleSitzungen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie1 = await MeldeAnAsync(app, geraet: "geraet-1");
        var cookie2 = await MeldeAnAsync(app, geraet: "geraet-2");

        var abmeldung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/abmeldung/alle", cookie1));
        Assert.Equal(HttpStatusCode.NoContent, abmeldung.StatusCode);

        var erste = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie1));
        Assert.Equal(HttpStatusCode.Unauthorized, erste.StatusCode);
        var zweite = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie2));
        Assert.Equal(HttpStatusCode.Unauthorized, zweite.StatusCode);

        var offen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId AND widerrufen_am IS NULL;",
            new { KontoId = kontoId });
        Assert.Equal(0, offen);
    }

    [Fact]
    public async Task DrosselungGreiftNachVorgabewerten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        for (var i = 0; i < 10; i++)
        {
            var versuch = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
                new { email = "drossel@example.de", passwort = "FalschesPasswort123" });
            Assert.Equal(HttpStatusCode.Unauthorized, versuch.StatusCode);
        }

        var gedrosselt = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "drossel@example.de", passwort = "FalschesPasswort123" });
        Assert.Equal(HttpStatusCode.TooManyRequests, gedrosselt.StatusCode);
    }

    [Fact]
    public async Task LoeschungEntferntSitzungUndWeistAb()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var loeschen = await app.Client.SendAsync(MitCookie(HttpMethod.Delete, $"{Basis}/konto", cookie));
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        var sitzungen = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, sitzungen.StatusCode);

        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId;", new { KontoId = kontoId }));
        var zustand = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM konto WHERE konto_id = @KontoId;", new { KontoId = kontoId });
        Assert.Equal(KontoRegeln.ZustandGeloescht, zustand);

        var anmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort });
        Assert.Equal(HttpStatusCode.Unauthorized, anmeldung.StatusCode);
    }

    [Fact]
    public async Task PasswortResetUeberEndpunkteOhneTokenInAntwort()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var anforderung = await app.Client.PostAsJsonAsync($"{Basis}/passwort-reset",
            new { email = "anna@example.de" });
        Assert.Equal(HttpStatusCode.Accepted, anforderung.StatusCode);
        var anforderungJson = await anforderung.Content.ReadAsStringAsync();
        var resetAuftrag = app.Naht.Auftraege.Last();
        Assert.Equal(KontoRegeln.ZweckPasswortReset, resetAuftrag.Zweck);
        Assert.DoesNotContain(resetAuftrag.Token, anforderungJson);

        const string neuesPasswort = "NeuesPasswort123";
        var bestaetigung = await app.Client.PostAsJsonAsync($"{Basis}/passwort-reset/bestaetigen",
            new { token = resetAuftrag.Token, neuesPasswort });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        var alteSitzung = await app.Client.SendAsync(MitCookie(HttpMethod.Get, $"{Basis}/sitzungen", cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, alteSitzung.StatusCode);

        var altesPasswort = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort });
        Assert.Equal(HttpStatusCode.Unauthorized, altesPasswort.StatusCode);

        var neuesPasswortAnmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = neuesPasswort });
        Assert.Equal(HttpStatusCode.OK, neuesPasswortAnmeldung.StatusCode);

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.True(PasswortHasher.Pruefe(konto!.PasswortHash, neuesPasswort));
    }

    [Fact]
    public async Task WohnortwechselUndOrtsbestaetigungUeberEndpunkte()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2867542", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortA);
        var cookie = await MeldeAnAsync(app);

        var wechsel = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/wohnort", cookie,
            new { neueOrtId = ortB }));
        Assert.Equal(HttpStatusCode.OK, wechsel.StatusCode);
        var wechselJson = await wechsel.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(wechselJson);
        var bestaetigungId = dokument.RootElement.GetProperty("bestaetigungId").GetGuid();

        // Gegenbeispiel 9: Bestaetigung fuer Ort B gilt nicht fuer Ort A.
        var falscherOrt = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/ortsbestaetigung", cookie,
            new { bestaetigungId, ortId = ortA }));
        Assert.Equal(HttpStatusCode.BadRequest, falscherOrt.StatusCode);

        var richtigerOrt = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/ortsbestaetigung", cookie,
            new { bestaetigungId, ortId = ortB }));
        Assert.Equal(HttpStatusCode.NoContent, richtigerOrt.StatusCode);

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal(ortB, konto!.OrtId);
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitBestaetigt, konto.OrtszugehoerigkeitStatus);
    }

    [Fact]
    public async Task AnzeigenameAendernUeberEndpunkt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var aenderung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/anzeigename", cookie,
            new { anzeigename = "  Anna Neu  " }));
        Assert.Equal(HttpStatusCode.NoContent, aenderung.StatusCode);

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal("Anna Neu", konto!.Anzeigename);
    }

    [Fact]
    public async Task AnzeigenameLeerLiefert400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var leer = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/anzeigename", cookie,
            new { anzeigename = "   " }));
        Assert.Equal(HttpStatusCode.BadRequest, leer.StatusCode);

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal("Anna", konto!.Anzeigename);
    }

    [Fact]
    public async Task AnzeigenameOhneSitzungLiefert401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());

        var ohneSitzung = await app.Client.PostAsJsonAsync($"{Basis}/anzeigename",
            new { anzeigename = "Anna Neu" });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);
    }

    [Fact]
    public async Task SitzungAbmeldenJeGeraetUeberEndpunkt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie1 = await MeldeAnAsync(app, geraet: "geraet-1");
        var cookie2 = await MeldeAnAsync(app, geraet: "geraet-2");
        var cookie3 = await MeldeAnAsync(app, geraet: "geraet-3");

        // Sitzungskennungen ueber den Schluessel-Hash des Cookies aus der Ablage lesen.
        async Task<Guid> Kennung(string cookie) => await connection.ExecuteScalarAsync<Guid>(
            "SELECT sitzung_id FROM sitzung WHERE schluessel_hash = @Hash;",
            new { Hash = TokenHasher.Hashe(cookie) });
        var sitzung1 = await Kennung(cookie1);
        var sitzung2 = await Kennung(cookie2);
        var sitzung3 = await Kennung(cookie3);

        // (a) Eigene Sitzung abmelden -> 204, danach 401, Zeile widerrufen mit Grund abgemeldet.
        var eigene = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sitzungen/{sitzung1}", cookie1));
        Assert.Equal(HttpStatusCode.NoContent, eigene.StatusCode);

        var kontoNachher = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie1));
        Assert.Equal(HttpStatusCode.Unauthorized, kontoNachher.StatusCode);

        var widerrufen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE sitzung_id = @Id AND widerrufen_am IS NOT NULL;",
            new { Id = sitzung1 });
        var grund = await connection.ExecuteScalarAsync<string?>(
            "SELECT widerrufen_grund FROM sitzung WHERE sitzung_id = @Id;", new { Id = sitzung1 });
        Assert.Equal(1, widerrufen);
        Assert.Equal(KontoRegeln.WiderrufAbgemeldet, grund);

        // (b) Dieselbe Kennung ein zweites Mal -> 404 (kein 500).
        var zweimal = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sitzungen/{sitzung1}", cookie2));
        Assert.Equal(HttpStatusCode.NotFound, zweimal.StatusCode);

        // (c) Drittes Geraet desselben Kontos widerruft die Sitzung des zweiten Geraets -> 204;
        // zweites Geraet 401, drittes bleibt 200 und sein Cookie gueltig.
        var drittesGeraet = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sitzungen/{sitzung2}", cookie3));
        Assert.Equal(HttpStatusCode.NoContent, drittesGeraet.StatusCode);

        var zweitesGeraetKonto = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie2));
        Assert.Equal(HttpStatusCode.Unauthorized, zweitesGeraetKonto.StatusCode);

        var drittesGeraetKonto = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie3));
        Assert.Equal(HttpStatusCode.OK, drittesGeraetKonto.StatusCode);

        // (d) Sitzung eines fremden Kontos -> 404, die fremde Sitzung bleibt offen.
        var (_, _) = await RegistriereUeberEndpunktAsync(app, ortId, "fremd@example.de");
        var cookieFremd = await MeldeAnAsync(app, email: "fremd@example.de", geraet: "geraet-fremd");
        var fremdeSitzung = await Kennung(cookieFremd);

        var fremdAbmelden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sitzungen/{fremdeSitzung}", cookie3));
        Assert.Equal(HttpStatusCode.NotFound, fremdAbmelden.StatusCode);

        var fremdKonto = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookieFremd));
        Assert.Equal(HttpStatusCode.OK, fremdKonto.StatusCode);
        var fremdOffen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE sitzung_id = @Id AND widerrufen_am IS NULL;",
            new { Id = fremdeSitzung });
        Assert.Equal(1, fremdOffen);
    }

    [Fact]
    public async Task RegistrierungLiefertOffeneOrtsbestaetigungUndBestaetigungSetztStatus()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var kontoAntwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, kontoAntwort.StatusCode);
        using var kontoDokument = JsonDocument.Parse(await kontoAntwort.Content.ReadAsStringAsync());
        var root = kontoDokument.RootElement;
        Assert.Equal(JsonValueKind.String, root.GetProperty("ortsbestaetigungId").ValueKind);
        var bestaetigungId = root.GetProperty("ortsbestaetigungId").GetGuid();
        Assert.Equal(ortId, root.GetProperty("ort_id").GetGuid());

        var bestaetigung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/ortsbestaetigung", cookie,
            new { bestaetigungId, ortId }));
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        var danach = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, danach.StatusCode);
        using var danachDokument = JsonDocument.Parse(await danach.Content.ReadAsStringAsync());
        var danachRoot = danachDokument.RootElement;
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitBestaetigt, danachRoot.GetProperty("ortszugehoerigkeit_status").GetString());
        Assert.Equal(JsonValueKind.Null, danachRoot.GetProperty("ortsbestaetigungId").ValueKind);
    }

    [Fact]
    public async Task WohnortwechselOhneWegLiefert200UndOffeneOrtsbestaetigung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2867542", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortA);
        var cookie = await MeldeAnAsync(app);

        var wechsel = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/wohnort", cookie,
            new { neueOrtId = ortB }));
        Assert.Equal(HttpStatusCode.OK, wechsel.StatusCode);

        var kontoAntwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, Basis, cookie));
        Assert.Equal(HttpStatusCode.OK, kontoAntwort.StatusCode);
        using var kontoDokument = JsonDocument.Parse(await kontoAntwort.Content.ReadAsStringAsync());
        var root = kontoDokument.RootElement;
        Assert.Equal(JsonValueKind.String, root.GetProperty("ortsbestaetigungId").ValueKind);
        var bestaetigungId = root.GetProperty("ortsbestaetigungId").GetGuid();
        Assert.Equal(ortB, root.GetProperty("ort_id").GetGuid());

        var bestaetigung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/ortsbestaetigung", cookie,
            new { bestaetigungId, ortId = ortB }));
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);
    }

    [Fact]
    public async Task WohnortwechselMitUnbekanntemWegLiefert400Eingabe()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2867542", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortA);
        var cookie = await MeldeAnAsync(app);

        var wechsel = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/wohnort", cookie,
            new { neueOrtId = ortB, weg = "ortssuche" }));
        Assert.Equal(HttpStatusCode.BadRequest, wechsel.StatusCode);
        var json = await wechsel.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        Assert.Contains("eingabe", dokument.RootElement.GetProperty("type").GetString() ?? string.Empty);
    }

    [Fact]
    public async Task OhneTestbetrieb_EnthaeltRegistrierungKeinenBestaetigungsLink()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString(), testbetrieb: false);
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/registrierung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.False(dokument.RootElement.TryGetProperty("bestaetigungsLink", out _));
        Assert.True(dokument.RootElement.TryGetProperty("kontoId", out _));
        Assert.True(dokument.RootElement.TryGetProperty("bestaetigungId", out _));
    }

    [Fact]
    public async Task MitTestbetrieb_LinkBestaetigtKonto()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString(), testbetrieb: true);
        var antwort = await app.Client.PostAsJsonAsync($"{Basis}/registrierung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var link = dokument.RootElement.GetProperty("bestaetigungsLink").GetString();
        Assert.NotNull(link);
        Assert.Contains("anmelden.html?schritt=bestaetigen&token=", link);

        var token = Uri.UnescapeDataString(link!.Split("token=", 2)[1]);
        var bestaetigung = await app.Client.PostAsJsonAsync($"{Basis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);
    }

    [Fact]
    public async Task TestprotokollAn_SchreibtGenauEineZeileFuerGastanfrage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var pfad = Path.Combine(Path.GetTempPath(), $"mys-testprotokoll-{Guid.NewGuid():N}.jsonl");
        try
        {
            await using var app = new TestAnwendung(
                ConnectionString(), testbetrieb: false, testprotokoll: true, protokollPfad: pfad);

            var antwort = await app.Client.GetAsync("/api/mys/v1/meta");
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

            Assert.True(File.Exists(pfad));
            var zeilen = await File.ReadAllLinesAsync(pfad);
            var zeile = Assert.Single(zeilen);
            using var dokument = JsonDocument.Parse(zeile);
            var root = dokument.RootElement;
            Assert.Equal("GET", root.GetProperty("methode").GetString());
            Assert.Equal("/api/mys/v1/meta", root.GetProperty("pfad").GetString());
            Assert.Equal(200, root.GetProperty("status").GetInt32());
            Assert.Equal(string.Empty, root.GetProperty("konto").GetString());
        }
        finally
        {
            if (File.Exists(pfad))
            {
                File.Delete(pfad);
            }
        }
    }

    [Fact]
    public async Task AnmeldungUeberHttp_SetztCookieOhneSecureAberHttpOnly()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);

        var anmeldung = await app.Client.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);

        var setCookie = anmeldung.Headers.GetValues("Set-Cookie")
            .Single(w => w.StartsWith("mys_sitzung=", StringComparison.Ordinal));
        Assert.DoesNotContain("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnmeldungUeberHttps_SetztCookieMitSecure()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);

        using var httpsClient = app.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false
        });

        var anmeldung = await httpsClient.PostAsJsonAsync($"{Basis}/anmeldung",
            new { email = "anna@example.de", passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);

        var setCookie = anmeldung.Headers.GetValues("Set-Cookie")
            .Single(w => w.StartsWith("mys_sitzung=", StringComparison.Ordinal));
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AbmeldungUeberHttp_LoeschCookieOhneSecure()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        await RegistriereUeberEndpunktAsync(app, ortId);
        var cookie = await MeldeAnAsync(app);

        var abmeldung = await app.Client.SendAsync(MitCookie(HttpMethod.Post, $"{Basis}/abmeldung", cookie));
        Assert.Equal(HttpStatusCode.NoContent, abmeldung.StatusCode);

        var setCookie = abmeldung.Headers.GetValues("Set-Cookie")
            .Single(w => w.StartsWith("mys_sitzung=", StringComparison.Ordinal));
        Assert.Contains("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TestprotokollAus_SchreibtKeineDatei()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var pfad = Path.Combine(Path.GetTempPath(), $"mys-testprotokoll-{Guid.NewGuid():N}.jsonl");
        try
        {
            await using var app = new TestAnwendung(
                ConnectionString(), testbetrieb: false, testprotokoll: false, protokollPfad: pfad);

            var antwort = await app.Client.GetAsync("/api/mys/v1/meta");
            Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

            Assert.False(File.Exists(pfad));
        }
        finally
        {
            if (File.Exists(pfad))
            {
                File.Delete(pfad);
            }
        }
    }
}
