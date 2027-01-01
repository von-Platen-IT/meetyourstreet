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

public class BeitragAntwortTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";
    private const string GueltigeAntwort = "Eine gueltige Antwort auf den Aushang.";

    static BeitragAntwortTests()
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
        private readonly Func<RwiKarte, RwiKartenAnlage> _antwort;

        public RwiDoppel(Func<RwiKarte, RwiKartenAnlage> antwort)
        {
            _antwort = antwort;
        }

        public int AnzahlKartenAnlage { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            AnzahlKartenAnlage++;
            return Task.FromResult(_antwort(karte));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public RwiDoppel Rwi { get; }
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString, Func<RwiKarte, RwiKartenAnlage>? rwiAntwort = null)
        {
            Rwi = new RwiDoppel(rwiAntwort
                ?? (_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid())));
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
        TestAnwendung app, string? cookie, string? text, string? art, string? schluessel)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = schluessel }));
    }

    private static async Task<HttpResponseMessage> AntwortenAsync(
        TestAnwendung app, string? cookie, Guid elternbeitragId, string? text, string? schluessel)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{elternbeitragId}/antworten", cookie,
            new { text, idempotenz_schluessel = schluessel }));
    }

    private static async Task<Guid> LeseBeitragIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<Guid> ElternteilDirektAnlegenAsync(
        Guid ortId, Guid kontoId, string zustand = BeitragRegeln.ZustandVeroeffentlicht,
        string kreis = "nachbarschaft")
    {
        var repository = new BeitragRepository(Db());
        var jetzt = DateTimeOffset.UtcNow;
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Kreis = kreis,
            Text = GueltigerText,
            Zustand = zustand,
            VeroeffentlichungsStatus = zustand == BeitragRegeln.ZustandVeroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = zustand == BeitragRegeln.ZustandVeroeffentlicht ? jetzt : null,
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            ErstelltAm = jetzt,
            ZuletztGeaendertAm = jetzt
        });
    }

    [Fact]
    public async Task Antworten_erfolgreich_201_und_veroeffentlicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);
        var elternteil = await new BeitragRepository(Db()).LesenAsync(elternteilId);

        var antwort = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);
        Assert.NotEqual(Guid.Empty, beitragId);
        Assert.NotEqual(elternteilId, beitragId);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        Assert.Equal(elternteilId, dokument.RootElement.GetProperty("elternbeitrag_id").GetGuid());
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht,
            dokument.RootElement.GetProperty("zustand").GetString());
        Assert.NotEqual(JsonValueKind.Null,
            dokument.RootElement.GetProperty("veroeffentlicht_am").ValueKind);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(2, anzahl);

        var gelesen = await new BeitragRepository(Db()).LesenAsync(beitragId);
        Assert.NotNull(gelesen);
        Assert.Equal(elternteilId, gelesen!.ElternbeitragId);
        Assert.Equal(elternteil!.Art, gelesen.Art);
        Assert.Equal(elternteil.OrtId, gelesen.OrtId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen.Zustand);
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antworten_ungueltige_eingabe_400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var zuKurz = await AntwortenAsync(app, cookie, elternteilId, new string('x', 9), "s-1");
        Assert.Equal(HttpStatusCode.BadRequest, zuKurz.StatusCode);

        var zuLang = await AntwortenAsync(app, cookie, elternteilId, new string('x', 2001), "s-2");
        Assert.Equal(HttpStatusCode.BadRequest, zuLang.StatusCode);

        var ohneSchluessel = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, null);
        Assert.Equal(HttpStatusCode.BadRequest, ohneSchluessel.StatusCode);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(1, anzahl);
        Assert.Equal(0, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antworten_ohne_bestaetigung_403_und_ohne_sitzung_401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var ohneSitzung = await AntwortenAsync(app, null, elternteilId, GueltigeAntwort, "s-1");
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);
        var unbestaetigt = await AntwortenAsync(
            app, cookieUnbestaetigt, elternteilId, GueltigeAntwort, "s-2");
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigt.StatusCode);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task Antworten_unbekannter_elternteil_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AntwortenAsync(app, cookie, Guid.NewGuid(), GueltigeAntwort, "s-1");

        Assert.Equal(HttpStatusCode.NotFound, antwort.StatusCode);
        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(0, anzahl);
        Assert.Equal(0, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antworten_unveroeffentlichter_elternteil_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(
            ortId, kontoId, BeitragRegeln.ZustandUnveroeffentlicht);

        var antwort = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "s-1");

        Assert.Equal(HttpStatusCode.NotFound, antwort.StatusCode);
        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(1, anzahl);
        Assert.Equal(0, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antworten_wiederholt_gleicher_schluessel_gleicher_inhalt_200()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var erste = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteId = await LeseBeitragIdAsync(erste);

        var zweite = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var zweiteId = await LeseBeitragIdAsync(zweite);
        Assert.Equal(ersteId, zweiteId);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(2, anzahl);
        Assert.Equal(1, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antworten_gleicher_schluessel_anderer_inhalt_409()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var erste = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);

        var zweite = await AntwortenAsync(
            app, cookie, elternteilId, "Ein anderer Antworttext mit gleichem Schluessel.", "antwort-1");
        Assert.Equal(HttpStatusCode.Conflict, zweite.StatusCode);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;");
        Assert.Equal(2, anzahl);
    }

    [Fact]
    public async Task Antworten_auf_antwort_201()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var erste = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteId = await LeseBeitragIdAsync(erste);

        var zweite = await AntwortenAsync(
            app, cookie, ersteId, "Eine Antwort auf die Antwort ist moeglich.", "antwort-2");
        Assert.Equal(HttpStatusCode.Created, zweite.StatusCode);
        var zweiteId = await LeseBeitragIdAsync(zweite);

        var gelesen = await new BeitragRepository(Db()).LesenAsync(zweiteId);
        Assert.NotNull(gelesen);
        Assert.Equal(ersteId, gelesen!.ElternbeitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen.Zustand);
        Assert.Equal(3, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM beitrag;"));
    }

    [Fact]
    public async Task Antworten_rwi_ausfall_doppel_wirft_503_und_lokal_gesichert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString(),
            _ => throw new HttpRequestException("RWI nicht erreichbar"));
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var antwort = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);
        Assert.NotEqual(Guid.Empty, beitragId);

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht,
            dokument.RootElement.GetProperty("zustand").GetString());

        var zustand = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        var status = await connection.ExecuteScalarAsync<string>(
            "SELECT veroeffentlichungs_status FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, status);
    }

    [Fact]
    public async Task Antworten_rwi_ausfall_ergebnis_503_und_lokal_gesichert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString(),
            _ => new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId);

        var antwort = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var zustand = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        var status = await connection.ExecuteScalarAsync<string>(
            "SELECT veroeffentlichungs_status FROM beitrag WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, status);
    }

    [Fact]
    public async Task Antworten_201_traegt_geerbten_kreis_des_Elternteils()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var elternteilId = await ElternteilDirektAnlegenAsync(ortId, kontoId, kreis: "heimatort");

        var antwort = await AntwortenAsync(app, cookie, elternteilId, GueltigeAntwort, "antwort-1");

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        Assert.Equal("heimatort", dokument.RootElement.GetProperty("kreis").GetString());
    }

    [Fact]
    public void KeinSignalRInBeitragAntwortEndpunkten()
    {
        var methoden = typeof(BeitragEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));
    }
}
