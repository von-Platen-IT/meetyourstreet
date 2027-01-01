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

public class TreffpunkteDatenTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";

    static TreffpunkteDatenTests()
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
        TestAnwendung app, string? cookie, string? text, string? art, string? schluessel,
        string? treffpunktart = null)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = schluessel, treffpunktart }));
    }

    private static async Task<Guid> LeseBeitragIdAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    [Fact]
    public async Task Treffpunktart_standard_nur_ort_und_ungueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // Standard: persoenlich_und_ort.
        var standard = await AushangAnlegenAsync(app, cookie, GueltigerText, "Nachricht", "s-1");
        Assert.Equal(HttpStatusCode.Created, standard.StatusCode);
        var standardId = await LeseBeitragIdAsync(standard);
        var standardJson = await standard.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(standardJson))
        {
            Assert.Equal(BeitragRegeln.TreffpunktartPersoenlichUndOrt,
                dokument.RootElement.GetProperty("treffpunktart").GetString());
        }

        var gespeichert = await connection.ExecuteScalarAsync<string>(
            "SELECT treffpunktart FROM beitrag WHERE beitrag_id = @Id;", new { Id = standardId });
        Assert.Equal(BeitragRegeln.TreffpunktartPersoenlichUndOrt, gespeichert);

        // nur_ort gespeichert und in der Antwort.
        var nurOrt = await AushangAnlegenAsync(
            app, cookie, "Eine Verlautbarung nur fuer den Ort.", "Nachricht", "s-2",
            BeitragRegeln.TreffpunktartNurOrt);
        Assert.Equal(HttpStatusCode.Created, nurOrt.StatusCode);
        var nurOrtId = await LeseBeitragIdAsync(nurOrt);
        var nurOrtJson = await nurOrt.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(nurOrtJson))
        {
            Assert.Equal(BeitragRegeln.TreffpunktartNurOrt,
                dokument.RootElement.GetProperty("treffpunktart").GetString());
        }

        var gespeichertNurOrt = await connection.ExecuteScalarAsync<string>(
            "SELECT treffpunktart FROM beitrag WHERE beitrag_id = @Id;", new { Id = nurOrtId });
        Assert.Equal(BeitragRegeln.TreffpunktartNurOrt, gespeichertNurOrt);

        // Ungueltiger Wert: 400.
        var ungueltig = await AushangAnlegenAsync(
            app, cookie, GueltigerText, "Nachricht", "s-3", "irgendwas");
        Assert.Equal(HttpStatusCode.BadRequest, ungueltig.StatusCode);
    }

    [Fact]
    public void HashtagNormierung_reineFunktion()
    {
        Assert.Equal(new[] { "hilfe" }, HashtagRegeln.AusText("#Hilfe"));
        Assert.Equal(new[] { "hilfe" }, HashtagRegeln.AusText("#Hilfe!"));
        Assert.Equal(new[] { "hilfe" }, HashtagRegeln.AusText("#Hilfe und #hilfe"));
        Assert.Equal(new[] { "grün" }, HashtagRegeln.AusText("#grün"));
        Assert.Equal(5, HashtagRegeln.AusText("#eins #zwei #drei #vier #fuenf #sechs").Count);
        Assert.Empty(HashtagRegeln.AusText("kein Tag hier"));
    }

    [Fact]
    public async Task HashtagZeilen_werden_geschrieben_und_normiert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var antwort = await AushangAnlegenAsync(
            app, cookie, "Wir suchen #Hilfe und #hilfe und #Hilfe! und #grün.", "Nachricht", "s-1");
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var tags = (await connection.QueryAsync<string>(
            """
            SELECT h.tag FROM beitrag_hashtag bh
            JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
            WHERE bh.beitrag_id = @Id
            ORDER BY h.tag;
            """, new { Id = beitragId })).AsList();
        Assert.Equal(new[] { "grün", "hilfe" }, tags);

        var quellen = (await connection.QueryAsync<string>(
            "SELECT quelle FROM beitrag_hashtag WHERE beitrag_id = @Id;", new { Id = beitragId })).AsList();
        Assert.All(quellen, q => Assert.Equal("user", q));

        // Sechs Tags: nur fuenf Zeilen.
        var sechs = await AushangAnlegenAsync(
            app, cookie, "#eins #zwei #drei #vier #fuenf #sechs und noch etwas Text.", "Nachricht", "s-2");
        Assert.Equal(HttpStatusCode.Created, sechs.StatusCode);
        var sechsId = await LeseBeitragIdAsync(sechs);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag_hashtag WHERE beitrag_id = @Id;", new { Id = sechsId });
        Assert.Equal(5, anzahl);
    }

    [Fact]
    public async Task Lesung_gast_401_fremd_204_eigen_204_ohne_zeile_nicht_veroeffentlicht_404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var antwort = await AushangAnlegenAsync(app, cookieA, GueltigerText, "Nachricht", "s-1");
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        // Gast: 401.
        var gast = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", null));
        Assert.Equal(HttpStatusCode.Unauthorized, gast.StatusCode);

        // Fremder Beitrag: 204 und genau eine Zeile.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, fremd.StatusCode);
        var nachErster = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag_lesung WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, nachErster);

        // Wiederholung: weiterhin eine Zeile.
        var wiederholung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, wiederholung.StatusCode);
        var nachZweiter = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag_lesung WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, nachZweiter);

        // Eigener Beitrag: 204 und keine Zeile.
        var eigen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, eigen.StatusCode);
        var nachEigen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag_lesung WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, nachEigen);

        // Nicht veroeffentlichter Beitrag: 404.
        await connection.ExecuteAsync(
            "UPDATE beitrag SET zustand = 'entwurf' WHERE beitrag_id = @Id;", new { Id = beitragId });
        var nichtVeroeffentlicht = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", cookieB));
        Assert.Equal(HttpStatusCode.NotFound, nichtVeroeffentlicht.StatusCode);
    }

    [Fact]
    public async Task Lesungen_hashtags_und_treffpunktart_in_liste_suche_und_verlauf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var antwort = await AushangAnlegenAsync(
            app, cookieA, "Ein Text mit #Hilfe fuer den Ort.", "Nachricht", "s-1",
            BeitragRegeln.TreffpunktartNurOrt);
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var beitragId = await LeseBeitragIdAsync(antwort);

        var lesung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/lesung", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, lesung.StatusCode);

        // Liste (Ortstreffpunkt).
        var liste = await app.Client.GetAsync($"{Basis}/beitraege?ort_id={ortId}");
        Assert.Equal(HttpStatusCode.OK, liste.StatusCode);
        var listeJson = await liste.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(listeJson))
        {
            var zeile = dokument.RootElement.GetProperty("beitraege")[0];
            Assert.Equal(1, zeile.GetProperty("lesungen").GetInt32());
            Assert.Equal(BeitragRegeln.TreffpunktartNurOrt,
                zeile.GetProperty("treffpunktart").GetString());
            Assert.Equal("hilfe", zeile.GetProperty("hashtags")[0].GetString());
        }

        // Suche.
        var suche = await app.Client.GetAsync($"{Basis}/suche?q=Text&ort_id={ortId}");
        Assert.Equal(HttpStatusCode.OK, suche.StatusCode);
        var sucheJson = await suche.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(sucheJson))
        {
            var treffer = dokument.RootElement.GetProperty("treffer")[0];
            Assert.Equal(1, treffer.GetProperty("lesungen").GetInt32());
            Assert.Equal(BeitragRegeln.TreffpunktartNurOrt,
                treffer.GetProperty("treffpunktart").GetString());
            Assert.Equal("hilfe", treffer.GetProperty("hashtags")[0].GetString());
        }

        // Verlaufskopf.
        var verlauf = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}");
        Assert.Equal(HttpStatusCode.OK, verlauf.StatusCode);
        var verlaufJson = await verlauf.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(verlaufJson))
        {
            var kopf = dokument.RootElement.GetProperty("beitrag");
            Assert.Equal(1, kopf.GetProperty("lesungen").GetInt32());
            Assert.Equal(BeitragRegeln.TreffpunktartNurOrt,
                kopf.GetProperty("treffpunktart").GetString());
            Assert.Equal("hilfe", kopf.GetProperty("hashtags")[0].GetString());
        }
    }

    [Fact]
    public async Task Schema_spalte_und_tabellen_vorhanden_und_zweimal_einspielbar()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        // Zweites Einspielen der Datei (Wiederholbarkeit).
        await connection.ExecuteAsync(Schema());

        var spalte = await connection.ExecuteScalarAsync<long>(
            """
            SELECT count(*) FROM information_schema.columns
            WHERE table_name = 'beitrag' AND column_name = 'treffpunktart';
            """);
        Assert.Equal(1, spalte);

        foreach (var tabelle in new[] { "hashtag", "beitrag_hashtag", "beitrag_lesung" })
        {
            var vorhanden = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM information_schema.tables WHERE table_name = @Name;",
                new { Name = tabelle });
            Assert.Equal(1, vorhanden);
        }
    }
}
