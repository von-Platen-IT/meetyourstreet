using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class SucheEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static SucheEndpunktTests()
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
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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

    private static async Task<(Guid KontoId, string Cookie)> KontoAnlegenUndMeldeAnAsync(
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

    private static async Task<Guid> AushangAnlegenAsync(
        TestAnwendung app, string cookie, string text, string art = "Nachricht")
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = Guid.NewGuid().ToString() }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        return dokument.RootElement.GetProperty("beitrag_id").GetGuid();
    }

    private static async Task<JsonDocument> SucheAsync(TestAnwendung app, string query)
    {
        var antwort = await app.Client.GetAsync($"{Basis}/suche?{query}");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        return JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task StichwortsucheFindetNurVeroeffentlichteBeitraegeDesOrtes()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoA, cookieA) = await KontoAnlegenUndMeldeAnAsync(app, ortA, "anna@example.de");
        var (_, cookieB) = await KontoAnlegenUndMeldeAnAsync(app, ortB, "bernd@example.de");

        var leiterId = await AushangAnlegenAsync(app, cookieA, "Leiter ausleihen fuer den Garten", "Biete");
        await AushangAnlegenAsync(app, cookieA, "Spieleabend am Freitag im Gemeindehaus");
        await AushangAnlegenAsync(app, cookieB, "Leiter ausleihen in Heinsberg", "Biete");

        // Entwurf in Ort A: erscheint nicht.
        var entwurfId = await new BeitragRepository(Db()).SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoA,
            OrtId = ortA,
            Art = "Nachricht",
            Text = "Leiter Entwurf, noch nicht veroeffentlicht",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandEntwurf,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert
        });

        // Widerrufener Beitrag in Ort A: erscheint nicht.
        var widerrufenId = await AushangAnlegenAsync(app, cookieA, "Leiter widerrufen, nicht mehr sichtbar", "Biete");
        var loeschen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/beitraege/{widerrufenId}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);

        // Beispiel: q=Leiter in Ort A findet genau den einen veroeffentlichten Beitrag.
        using (var dokument = await SucheAsync(app, $"q=Leiter&ort_id={ortA}"))
        {
            var treffer = dokument.RootElement.GetProperty("treffer");
            Assert.Equal(1, treffer.GetArrayLength());
            var zeile = treffer[0];
            Assert.Equal(leiterId, zeile.GetProperty("beitrag_id").GetGuid());
            Assert.Equal("Biete", zeile.GetProperty("art").GetString());
            Assert.Contains("Leiter ausleihen", zeile.GetProperty("text").GetString());
            Assert.Equal("Anna", zeile.GetProperty("anzeigename").GetString());
            Assert.NotEqual(JsonValueKind.Null, zeile.GetProperty("veroeffentlicht_am").ValueKind);
            Assert.True(zeile.TryGetProperty("elternbeitrag_id", out _));
        }

        // Gegenbeispiel: q=Spieleabend in Ort B -> 200 mit leerer Liste.
        using (var dokument = await SucheAsync(app, $"q=Spieleabend&ort_id={ortB}"))
        {
            Assert.Equal(0, dokument.RootElement.GetProperty("treffer").GetArrayLength());
        }

        // Entwurf und widerrufener Beitrag erscheinen nicht.
        using (var dokument = await SucheAsync(app, $"q=Entwurf&ort_id={ortA}"))
        {
            Assert.Equal(0, dokument.RootElement.GetProperty("treffer").GetArrayLength());
        }

        using (var dokument = await SucheAsync(app, $"q=widerrufen&ort_id={ortA}"))
        {
            Assert.Equal(0, dokument.RootElement.GetProperty("treffer").GetArrayLength());
        }

        // Gegenbeispiele: q fehlt, q zu kurz, ort_id fehlt, von > bis -> 400.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await app.Client.GetAsync($"{Basis}/suche?ort_id={ortA}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await app.Client.GetAsync($"{Basis}/suche?q=L&ort_id={ortA}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await app.Client.GetAsync($"{Basis}/suche?q=Leiter")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await app.Client.GetAsync(
                $"{Basis}/suche?q=Leiter&ort_id={ortA}&von=2026-03-01T00:00:00Z&bis=2026-02-01T00:00:00Z")).StatusCode);

        Assert.NotEqual(Guid.Empty, entwurfId);
    }

    [Fact]
    public async Task StichwortsucheGrenztAufDenZeitraumEin()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortA = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await KontoAnlegenUndMeldeAnAsync(app, ortA, "anna@example.de");

        var januarId = await AushangAnlegenAsync(app, cookieA, "Leiter ausleihen im Januar", "Biete");
        var februarId = await AushangAnlegenAsync(app, cookieA, "Leiter ausleihen im Februar", "Biete");

        await using (var verbindung = new NpgsqlConnection(ConnectionString()))
        {
            await verbindung.OpenAsync();
            await verbindung.ExecuteAsync(
                "UPDATE beitrag SET veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
                new { Am = new DateTimeOffset(2026, 1, 10, 10, 0, 0, TimeSpan.Zero), Id = januarId });
            await verbindung.ExecuteAsync(
                "UPDATE beitrag SET veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
                new { Am = new DateTimeOffset(2026, 2, 10, 10, 0, 0, TimeSpan.Zero), Id = februarId });
        }

        // Beispiel: Zeitraum um den Februar-Beitrag -> nur der passende Treffer.
        using (var dokument = await SucheAsync(app,
            $"q=Leiter&ort_id={ortA}&von=2026-02-01T00:00:00Z&bis=2026-03-01T00:00:00Z"))
        {
            var treffer = dokument.RootElement.GetProperty("treffer");
            Assert.Equal(1, treffer.GetArrayLength());
            Assert.Equal(februarId, treffer[0].GetProperty("beitrag_id").GetGuid());
        }

        // Gegenbeispiel: Zeitraum ohne Treffer -> 200 mit leerer Liste, kein Fehler.
        using (var dokument = await SucheAsync(app,
            $"q=Leiter&ort_id={ortA}&von=2025-01-01T00:00:00Z&bis=2025-02-01T00:00:00Z"))
        {
            Assert.Equal(0, dokument.RootElement.GetProperty("treffer").GetArrayLength());
        }
    }
}
