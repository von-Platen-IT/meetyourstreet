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

public class UngelesenOrtEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static UngelesenOrtEndpunktTests()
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
        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            Aufrufe++;
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public TestRwiZugriff Rwi { get; } = new();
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

    private static async Task<Guid> BeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        string text,
        DateTimeOffset? veroeffentlichtAm,
        string kreis = "nachbarschaft",
        string zustand = BeitragRegeln.ZustandVeroeffentlicht)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Kreis = kreis,
            Text = text,
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = zustand,
            VeroeffentlichungsStatus = zustand == BeitragRegeln.ZustandVeroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = veroeffentlichtAm,
            WiderrufenAm = zustand == BeitragRegeln.ZustandWiderrufen
                ? veroeffentlichtAm ?? DateTimeOffset.UtcNow
                : null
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

    private static async Task<(Guid KontoId, string Cookie)> RegistriereUndMeldeAnAsync(
        TestAnwendung app, Guid ortId, string email, string anzeigename)
    {
        var registrierung = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename, ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var json = await registrierung.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();

        var token = app.Naht.Auftraege.Last().Token;
        var bestaetigung = await app.Client.PostAsJsonAsync($"{KontoBasis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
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

    private static async Task<JsonElement> UngelesenLesenAsync(
        TestAnwendung app, string? cookie, Guid ortId, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/orte/{ortId}/ungelesen", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static async Task<HttpStatusCode> GelesenMarkierenAsync(
        TestAnwendung app, string? cookie, Guid ortId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/orte/{ortId}/gelesen", cookie));
        return antwort.StatusCode;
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

    [Fact]
    public async Task UngelesenAmEigenenOrtZaehlenLesenUndNeueBeitraege()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        await BeitragAnlegenAsync(ortA, annaId, "Erster Beitrag.", t1);
        await BeitragAnlegenAsync(ortA, annaId, "Zweiter Beitrag.", t2);

        // (a) zwei veroeffentlichte Beitraege in A -> 2; gelesen -> 204; erneut -> 0.
        var vorher = await UngelesenLesenAsync(app, annaCookie, ortA);
        Assert.Equal(2, vorher.GetProperty("anzahl").GetInt32());
        Assert.Equal(JsonValueKind.Null, vorher.GetProperty("seit").ValueKind);

        Assert.Equal(HttpStatusCode.NoContent, await GelesenMarkierenAsync(app, annaCookie, ortA));

        var nachher = await UngelesenLesenAsync(app, annaCookie, ortA);
        Assert.Equal(0, nachher.GetProperty("anzahl").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, nachher.GetProperty("seit").ValueKind);

        // (b) danach ein neuer Beitrag in A -> 1.
        await BeitragAnlegenAsync(ortA, annaId, "Neuer Beitrag nach dem Lesen.",
            DateTimeOffset.UtcNow.AddSeconds(10));
        var neu = await UngelesenLesenAsync(app, annaCookie, ortA);
        Assert.Equal(1, neu.GetProperty("anzahl").GetInt32());
    }

    [Fact]
    public async Task GastOhneSitzungErhaelt401()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        // (c) Gast (keine Sitzung) -> 401 auf beiden Wegen.
        await UngelesenLesenAsync(app, null, ortA, HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, await GelesenMarkierenAsync(app, null, ortA));
    }

    [Fact]
    public async Task ReichweiteFremderOrtNurNachbarschaft()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortB, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        await BeitragAnlegenAsync(ortB, berndId, "Heimatort-Beitrag in B.", t1, "heimatort");
        await BeitragAnlegenAsync(ortB, berndId, "Nachbarschafts-Beitrag in B.", t2, "nachbarschaft");

        // (d) Konto aus A sieht in B nur den nachbarschaft-Beitrag -> 1; Konto aus B sieht 2.
        var fuerAnna = await UngelesenLesenAsync(app, annaCookie, ortB);
        Assert.Equal(1, fuerAnna.GetProperty("anzahl").GetInt32());

        var fuerBernd = await UngelesenLesenAsync(app, berndCookie, ortB);
        Assert.Equal(2, fuerBernd.GetProperty("anzahl").GetInt32());
    }

    [Fact]
    public async Task AusgeblendeterUndBlockierterBeitragWerdenNichtGezaehlt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortA, "bernd@example.de", "Bernd");
        var (carlaId, _) = await RegistriereUndMeldeAnAsync(app, ortA, "carla@example.de", "Carla");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var ausgeblendet = await BeitragAnlegenAsync(ortA, berndId, "Ausgeblendeter Beitrag.", t1);
        await BeitragAnlegenAsync(ortA, carlaId, "Beitrag der blockierten Verfasserin.", t2);

        await ModerativAusblendenAsync(ausgeblendet, annaId, annaId);
        await new SperreRepository(Db()).AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = annaId,
            GesperrtesKontoId = carlaId
        });

        // (e) ausgeblendeter Beitrag und Beitrag eines blockierten Verfassers zaehlen nicht.
        var antwort = await UngelesenLesenAsync(app, annaCookie, ortA);
        Assert.Equal(0, antwort.GetProperty("anzahl").GetInt32());
    }

    [Fact]
    public async Task GelesenSetztNieZurueckUndUnbekannterOrt404()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortA, "anna@example.de", "Anna");

        // (f) POST zweimal hintereinander -> beide 204; GREATEST haelt den groesseren Wert.
        // PostgreSQL speichert timestamptz in Mikrosekunden; auf Mikrosekunden abschneiden.
        var zukunftRoh = DateTimeOffset.UtcNow.AddHours(1);
        var zukunft = new DateTimeOffset(zukunftRoh.Ticks - (zukunftRoh.Ticks % 10), TimeSpan.Zero);
        var repository = new OrtLesestandRepository(Db());
        Assert.True(await repository.AlsGelesenAsync(annaId, ortA, zukunft));

        Assert.Equal(HttpStatusCode.NoContent, await GelesenMarkierenAsync(app, annaCookie, ortA));
        Assert.Equal(HttpStatusCode.NoContent, await GelesenMarkierenAsync(app, annaCookie, ortA));

        await using (var pruef = new NpgsqlConnection(ConnectionString()))
        {
            await pruef.OpenAsync();
            var gespeichert = await pruef.ExecuteScalarAsync<DateTime>(
                "SELECT zuletzt_gelesen_am FROM ort_lesestand WHERE konto_id = @KontoId AND ort_id = @OrtId;",
                new { KontoId = annaId, OrtId = ortA });
            Assert.Equal(zukunft.UtcDateTime, DateTime.SpecifyKind(gespeichert, DateTimeKind.Utc));
        }

        // (g) GET mit unbekannter ortId -> 404.
        await UngelesenLesenAsync(app, annaCookie, Guid.NewGuid(), HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, await GelesenMarkierenAsync(app, annaCookie, Guid.NewGuid()));
    }
}
