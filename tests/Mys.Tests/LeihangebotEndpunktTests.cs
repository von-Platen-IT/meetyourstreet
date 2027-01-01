using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class LeihangebotEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static LeihangebotEndpunktTests()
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

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(
        Guid ortId, Guid kontoId, bool veroeffentlicht = true)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = veroeffentlicht
                ? BeitragRegeln.ZustandVeroeffentlicht
                : BeitragRegeln.ZustandEntwurf,
            VeroeffentlichungsStatus = veroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = veroeffentlicht ? DateTimeOffset.UtcNow : null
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

    private static async Task<HttpResponseMessage> LeihangebotAnlegenAsync(
        TestAnwendung app, string? cookie, Guid beitragId, string art, string gegenstand)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege/{beitragId}/leihangebot", cookie,
            new { art, gegenstand }));
    }

    private static async Task<Guid> LeihangebotAnlegenUndIdAsync(
        TestAnwendung app, string cookie, Guid beitragId, string art, string gegenstand)
    {
        var antwort = await LeihangebotAnlegenAsync(app, cookie, beitragId, art, gegenstand);
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("leihangebotId").GetGuid();
    }

    private static async Task<JsonElement> ListeLesenAsync(
        TestAnwendung app, string? cookie, string query = "",
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/leihangebote{query}", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static async Task ModerativAusblendenAsync(Guid beitragId, Guid melderKontoId, Guid moderatorKontoId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var meldungId = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO meldung (melder_konto_id, ziel_art, ziel_id, grund, zustand, erstellt_am)
            VALUES (@Melder, 'beitrag', @Ziel, 'Testmeldung', 'offen', @Jetzt)
            RETURNING meldung_id;
            """, new { Melder = melderKontoId, Ziel = beitragId, Jetzt = DateTimeOffset.UtcNow });
        await connection.ExecuteAsync(
            """
            INSERT INTO moderationsentscheidung (meldung_id, moderator_konto_id, entscheidung, begruendung, erstellt_am)
            VALUES (@Meldung, @Moderator, 'ausblenden', 'Testentscheidung', @Jetzt);
            """, new { Meldung = meldungId, Moderator = moderatorKontoId, Jetzt = DateTimeOffset.UtcNow });
    }

    private static async Task SperreAnlegenAsync(Guid sperrerKontoId, Guid gesperrtesKontoId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO sperre (sperrer_konto_id, gesperrtes_konto_id, erstellt_am, gueltig_bis)
            VALUES (@Sperrer, @Gesperrt, @Jetzt, NULL);
            """, new { Sperrer = sperrerKontoId, Gesperrt = gesperrtesKontoId, Jetzt = DateTimeOffset.UtcNow });
    }

    [Fact]
    public async Task AnlegenZweiterAufrufUndKeineKontoKennung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        // (a) eigenes, veroeffentlichtes Beitrag -> 201, Antwort ohne anbietende_konto_id.
        var erste = await LeihangebotAnlegenAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteJson = await erste.Content.ReadAsStringAsync();
        Assert.DoesNotContain("anbietendeKontoId", ersteJson);
        Assert.DoesNotContain("kontoId", ersteJson);
        Assert.DoesNotContain(a.ToString(), ersteJson);
        using var ersteDok = JsonDocument.Parse(ersteJson);
        var id = ersteDok.RootElement.GetProperty("leihangebotId").GetGuid();
        Assert.Equal("leihe", ersteDok.RootElement.GetProperty("art").GetString());
        Assert.Equal("Bohrmaschine", ersteDok.RootElement.GetProperty("gegenstand").GetString());
        Assert.Equal("Anna", ersteDok.RootElement.GetProperty("anzeigename").GetString());

        // (b) zweiter POST auf denselben Beitrag -> 200, weiterhin genau eine Zeile.
        var zweite = await LeihangebotAnlegenAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var zweiteJson = await zweite.Content.ReadAsStringAsync();
        using var zweiteDok = JsonDocument.Parse(zweiteJson);
        Assert.Equal(id, zweiteDok.RootElement.GetProperty("leihangebotId").GetGuid());
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM leihangebot WHERE beitrag_id = @B;", new { B = beitragA });
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task GastOhneSitzungErhaelt401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        // (c) Gast ohne Sitzung -> 401 auf allen drei Wegen.
        var post = await app.Client.PostAsJsonAsync(
            $"{Basis}/beitraege/{Guid.NewGuid()}/leihangebot",
            new { art = "leihe", gegenstand = "Bohrmaschine" });
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);

        var delete = await app.Client.DeleteAsync($"{Basis}/leihangebote/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);

        var get = await app.Client.GetAsync($"{Basis}/leihangebote");
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
    }

    [Fact]
    public async Task FremderBeitragUndUnbekannterBeitrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        // (d) fremder Beitrag -> 403; unbekannter Beitrag -> 404.
        var fremd = await LeihangebotAnlegenAsync(app, cookieB, beitragA, "leihe", "Bohrmaschine");
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);
        Assert.Contains("kein_recht", await fremd.Content.ReadAsStringAsync());

        var unbekannt = await LeihangebotAnlegenAsync(app, cookieA, Guid.NewGuid(), "leihe", "Bohrmaschine");
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
        Assert.Contains("beitrag_nicht_gefunden", await unbekannt.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UngueltigeEingabenErgeben400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        // (e) art "werkzeug" -> 400; gegenstand "ab" -> 400; gegenstand mit 81 Zeichen -> 400.
        var falscheArt = await LeihangebotAnlegenAsync(app, cookieA, beitragA, "werkzeug", "Bohrmaschine");
        Assert.Equal(HttpStatusCode.BadRequest, falscheArt.StatusCode);
        Assert.Contains("Die Art ist unbekannt.", await falscheArt.Content.ReadAsStringAsync());

        var zuKurz = await LeihangebotAnlegenAsync(app, cookieA, beitragA, "leihe", "ab");
        Assert.Equal(HttpStatusCode.BadRequest, zuKurz.StatusCode);
        Assert.Contains("Der Gegenstand muss 3 bis 80 Zeichen haben.", await zuKurz.Content.ReadAsStringAsync());

        var zuLang = await LeihangebotAnlegenAsync(app, cookieA, beitragA, "leihe", new string('x', 81));
        Assert.Equal(HttpStatusCode.BadRequest, zuLang.StatusCode);
        Assert.Contains("Der Gegenstand muss 3 bis 80 Zeichen haben.", await zuLang.Content.ReadAsStringAsync());

        // Unbekannter art-Wert in der Liste -> 400.
        await ListeLesenAsync(app, cookieA, "?art=werkzeug", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ZurueckziehenUndIdempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var id = await LeihangebotAnlegenUndIdAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");

        // (f) DELETE durch den Anbieter -> 204, danach nicht mehr in GET /leihangebote; zweites DELETE -> 204.
        var zurueck = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/leihangebote/{id}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, zurueck.StatusCode);

        var liste = await ListeLesenAsync(app, cookieA);
        Assert.DoesNotContain(id.ToString(), liste.GetRawText());

        var zweites = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/leihangebote/{id}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, zweites.StatusCode);

        // Unbekanntes Angebot -> 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/leihangebote/{Guid.NewGuid()}", cookieA));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task FremdesZurueckziehenErgibt403()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var id = await LeihangebotAnlegenUndIdAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");

        // (g) DELETE durch ein fremdes Konto -> 403, Angebot bleibt in der Liste.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/leihangebote/{id}", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);
        Assert.Contains("kein_recht", await fremd.Content.ReadAsStringAsync());

        var liste = await ListeLesenAsync(app, cookieB);
        Assert.Contains(id.ToString(), liste.GetRawText());
    }

    [Fact]
    public async Task ListeFilterAusblendungUndSperre()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortA, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortA, "b@example.de");
        var (c, cookieC) = await RegistriereUndMeldeAnAsync(app, ortA, "c@example.de");
        var (d, cookieD) = await RegistriereUndMeldeAnAsync(app, ortB, "d@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortA, a);
        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortA, b);
        var beitragC = await VeroeffentlichtenBeitragAnlegenAsync(ortA, c);
        var beitragD = await VeroeffentlichtenBeitragAnlegenAsync(ortB, d);

        var idA = await LeihangebotAnlegenUndIdAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");
        var idB = await LeihangebotAnlegenUndIdAsync(app, cookieB, beitragB, "faehigkeit", "Leiter");
        var idC = await LeihangebotAnlegenUndIdAsync(app, cookieC, beitragC, "leihe", "Zelt");
        var idD = await LeihangebotAnlegenUndIdAsync(app, cookieD, beitragD, "leihe", "Bohrmaschine");

        // (h) suche= findet nach gegenstand.
        var suche = await ListeLesenAsync(app, cookieA, "?suche=Bohrmaschine");
        var sucheText = suche.GetRawText();
        Assert.Contains(idA.ToString(), sucheText);
        Assert.Contains(idD.ToString(), sucheText);
        Assert.DoesNotContain(idB.ToString(), sucheText);
        Assert.DoesNotContain(idC.ToString(), sucheText);

        // suche ohne Treffer -> leere Liste 200.
        var leer = await ListeLesenAsync(app, cookieA, "?suche=GibtEsNicht");
        Assert.Equal(0, leer.GetArrayLength());

        // ort= nur Angebote dieses Ortes.
        var ortListe = await ListeLesenAsync(app, cookieA, $"?ort={ortA}");
        var ortText = ortListe.GetRawText();
        Assert.Contains(idA.ToString(), ortText);
        Assert.Contains(idB.ToString(), ortText);
        Assert.Contains(idC.ToString(), ortText);
        Assert.DoesNotContain(idD.ToString(), ortText);

        // art=leihe nur Leihen.
        var leihen = await ListeLesenAsync(app, cookieA, "?art=leihe");
        var leihenText = leihen.GetRawText();
        Assert.Contains(idA.ToString(), leihenText);
        Assert.Contains(idC.ToString(), leihenText);
        Assert.Contains(idD.ToString(), leihenText);
        Assert.DoesNotContain(idB.ToString(), leihenText);

        // Ausgeblendeter Beitrag erscheint nicht.
        await ModerativAusblendenAsync(beitragB, a, a);
        var nachAusblenden = await ListeLesenAsync(app, cookieA);
        Assert.DoesNotContain(idB.ToString(), nachAusblenden.GetRawText());

        // Blockierter Verfasser erscheint nicht (Sicht des blockierenden Kontos).
        await SperreAnlegenAsync(a, c);
        var nachSperre = await ListeLesenAsync(app, cookieA);
        Assert.DoesNotContain(idC.ToString(), nachSperre.GetRawText());
        Assert.Contains(idA.ToString(), nachSperre.GetRawText());

        // Gegenprobe: anderes Konto (nicht blockiert) sieht C weiterhin.
        var sichtB = await ListeLesenAsync(app, cookieB);
        Assert.Contains(idC.ToString(), sichtB.GetRawText());
    }

    [Fact]
    public async Task AnzeigeAmBeitrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        var id = await LeihangebotAnlegenUndIdAsync(app, cookieA, beitragA, "leihe", "Bohrmaschine");

        // (a) Beitrag mit offenem Angebot: GET mit Sitzung traegt leihangebot.
        var mitAngebot = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}", cookieA));
        Assert.Equal(HttpStatusCode.OK, mitAngebot.StatusCode);
        using (var dok = JsonDocument.Parse(await mitAngebot.Content.ReadAsStringAsync()))
        {
            var angebot = dok.RootElement.GetProperty("beitrag").GetProperty("leihangebot");
            Assert.Equal(id, angebot.GetProperty("leihangebot_id").GetGuid());
            Assert.Equal("leihe", angebot.GetProperty("art").GetString());
            Assert.Equal("Bohrmaschine", angebot.GetProperty("gegenstand").GetString());
            Assert.False(string.IsNullOrEmpty(angebot.GetProperty("angeboten_am").GetString()));
            Assert.DoesNotContain("anbietende", angebot.GetRawText());
            Assert.DoesNotContain(a.ToString(), angebot.GetRawText());
        }

        // (b) Beitrag ohne Angebot: leihangebot ist null.
        var ohneAngebot = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragB}", cookieA));
        Assert.Equal(HttpStatusCode.OK, ohneAngebot.StatusCode);
        using (var dok = JsonDocument.Parse(await ohneAngebot.Content.ReadAsStringAsync()))
        {
            Assert.Equal(JsonValueKind.Null,
                dok.RootElement.GetProperty("beitrag").GetProperty("leihangebot").ValueKind);
        }

        // (d) Gast ohne Sitzung: leihangebot ist null.
        var gast = await app.Client.GetAsync($"{Basis}/beitraege/{beitragA}");
        Assert.Equal(HttpStatusCode.OK, gast.StatusCode);
        using (var dok = JsonDocument.Parse(await gast.Content.ReadAsStringAsync()))
        {
            Assert.Equal(JsonValueKind.Null,
                dok.RootElement.GetProperty("beitrag").GetProperty("leihangebot").ValueKind);
        }

        // (c) nach DELETE ist es wieder null.
        var zurueck = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/leihangebote/{id}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, zurueck.StatusCode);
        var nachZurueck = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}", cookieA));
        Assert.Equal(HttpStatusCode.OK, nachZurueck.StatusCode);
        using (var dok = JsonDocument.Parse(await nachZurueck.Content.ReadAsStringAsync()))
        {
            Assert.Equal(JsonValueKind.Null,
                dok.RootElement.GetProperty("beitrag").GetProperty("leihangebot").ValueKind);
        }
    }

    [Fact]
    public void KeinRwiZugriffInLeihangebotEndpunkten()
    {
        var felder = typeof(LeihangeboteEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
    }
}
