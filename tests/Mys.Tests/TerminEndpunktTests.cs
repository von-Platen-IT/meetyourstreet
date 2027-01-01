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

public class TerminEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminEndpunktTests()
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

    private static object TerminBody(
        string titel = "Sommerfest",
        string? beschreibung = "Ein Termin im Ortskalender.",
        DateTimeOffset? beginn = null,
        DateTimeOffset? ende = null,
        string zeitzone = "Europe/Berlin",
        bool ganztaegig = false,
        bool? kostenlos = true,
        string? veranstalter = "Heimatverein",
        string sichtbarkeit = "oeffentlich",
        string? idempotenzSchluessel = null)
    {
        var start = beginn ?? new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var end = ende ?? start.AddHours(4);
        return new
        {
            titel,
            beschreibung,
            beginn_am = start,
            ende_am = end,
            zeitzone,
            ganztaegig,
            kostenlos,
            veranstalter,
            sichtbarkeit,
            idempotenz_schluessel = idempotenzSchluessel ?? Guid.NewGuid().ToString()
        };
    }

    private static async Task<(Guid TerminId, Guid BeitragId)> TerminAnlegenAsync(
        TestAnwendung app, string cookie, object body, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookie, body));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return (
            dokument.RootElement.GetProperty("termin_id").GetGuid(),
            dokument.RootElement.GetProperty("beitrag_id").GetGuid());
    }

    [Fact]
    public async Task AnlegenUndGegenbeispielOhneBestaetigung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);

        var (terminId, beitragId) = await TerminAnlegenAsync(app, cookieA, TerminBody());

        var termin = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(termin);
        Assert.Equal(beitragId, termin!.BeitragId);
        Assert.Equal(ortId, termin.OrtId);
        Assert.Equal(TerminRegeln.SichtbarkeitOeffentlich, termin.Sichtbarkeit);
        Assert.Equal(TerminRegeln.ZustandGeplant, termin.Zustand);

        var beitrag = await new BeitragRepository(Db()).LesenAsync(beitragId);
        Assert.NotNull(beitrag);
        Assert.Equal("Termin", beitrag!.Art);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, beitrag.Zustand);

        // Gegenbeispiel: Konto ohne bestaetigte Ortszugehoerigkeit -> 403.
        var ohneBestaetigung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookieUnbestaetigt, TerminBody()));
        Assert.Equal(HttpStatusCode.Forbidden, ohneBestaetigung.StatusCode);
    }

    [Fact]
    public async Task IdempotenzUndKonflikt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var schluessel = Guid.NewGuid().ToString();
        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var body = TerminBody(beginn: beginn, ende: beginn.AddHours(4), idempotenzSchluessel: schluessel);

        var (terminId, beitragId) = await TerminAnlegenAsync(app, cookieA, body, HttpStatusCode.Created);

        // Gleicher Schluessel + gleicher Inhalt -> 200, derselbe Termin, kein zweiter.
        var (terminId2, beitragId2) = await TerminAnlegenAsync(app, cookieA, body, HttpStatusCode.OK);
        Assert.Equal(terminId, terminId2);
        Assert.Equal(beitragId, beitragId2);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin WHERE beitrag_id = @B;", new { B = beitragId });
        Assert.Equal(1, anzahl);

        // Gleicher Schluessel, abweichender Inhalt (andere Zeiten) -> 409.
        var abweichend = TerminBody(
            beginn: beginn.AddHours(1), ende: beginn.AddHours(5), idempotenzSchluessel: schluessel);
        var konflikt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookieA, abweichend));
        Assert.Equal(HttpStatusCode.Conflict, konflikt.StatusCode);
        var anzahlDanach = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin WHERE beitrag_id = @B;", new { B = beitragId });
        Assert.Equal(1, anzahlDanach);
    }

    [Fact]
    public async Task EingabeGrenzen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);

        // Beispiel: ende > beginn, gueltige Zeitzone -> 201.
        await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(1), zeitzone: "Europe/Berlin"));

        // Gegenbeispiel: ende = beginn -> 400.
        var gleich = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookieA,
            TerminBody(beginn: beginn, ende: beginn)));
        Assert.Equal(HttpStatusCode.BadRequest, gleich.StatusCode);

        // Gegenbeispiel: Zeitzone Mars/Base -> 400.
        var zeitzone = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookieA,
            TerminBody(beginn: beginn, ende: beginn.AddHours(1), zeitzone: "Mars/Base")));
        Assert.Equal(HttpStatusCode.BadRequest, zeitzone.StatusCode);
    }

    [Fact]
    public async Task BearbeitenUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(4)));

        var vorher = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(vorher);
        await Task.Delay(20);

        var neuerBeginn = beginn.AddHours(1);
        var neuesEnde = beginn.AddHours(5);
        var bearbeiten = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookieA,
            new
            {
                titel = "Sommerfest neu",
                beschreibung = "Geaenderte Beschreibung.",
                beginn_am = neuerBeginn,
                ende_am = neuesEnde,
                zeitzone = "Europe/Berlin",
                ganztaegig = false,
                kostenlos = false,
                veranstalter = "Heimatverein",
                sichtbarkeit = "oeffentlich"
            }));
        Assert.Equal(HttpStatusCode.OK, bearbeiten.StatusCode);

        var nachher = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(nachher);
        Assert.Equal("Sommerfest neu", nachher!.Titel);
        Assert.Equal(neuerBeginn, nachher.BeginnAm);
        Assert.Equal(neuesEnde, nachher.EndeAm);
        Assert.True(nachher.ZuletztGeaendertAm > vorher!.ZuletztGeaendertAm);

        // Gegenbeispiel: fremdes Konto -> 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookieB,
            new
            {
                titel = "Fremd",
                beschreibung = "Fremd.",
                beginn_am = neuerBeginn,
                ende_am = neuesEnde,
                zeitzone = "Europe/Berlin",
                ganztaegig = false,
                kostenlos = false,
                veranstalter = "Heimatverein",
                sichtbarkeit = "oeffentlich"
            }));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Gegenbeispiel: unbekannte termin_id -> 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{Guid.NewGuid()}", cookieA,
            new
            {
                titel = "Unbekannt",
                beschreibung = "Unbekannt.",
                beginn_am = neuerBeginn,
                ende_am = neuesEnde,
                zeitzone = "Europe/Berlin",
                ganztaegig = false,
                kostenlos = false,
                veranstalter = "Heimatverein",
                sichtbarkeit = "oeffentlich"
            }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task AbsagenSichtbarUndWiederholung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(4)));

        // Gegenbeispiel: fremdes Konto -> 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookieB,
            new { absage_grund = "Fremd" }));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Gegenbeispiel: unbekannte termin_id -> 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{Guid.NewGuid()}/absagen", cookieA,
            new { absage_grund = "Unbekannt" }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Beispiel: Verfasser sagt ab -> 200; Zustand, Zeit und Grund lesbar.
        var absage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookieA,
            new { absage_grund = "Veranstalter krank" }));
        Assert.Equal(HttpStatusCode.OK, absage.StatusCode);

        var repository = new TerminRepository(Db());
        var gelesen = await repository.LesenAsync(terminId);
        Assert.NotNull(gelesen);
        Assert.Equal(TerminRegeln.ZustandAbgesagt, gelesen!.Zustand);
        Assert.NotNull(gelesen.AbgesagtAm);
        Assert.Equal("Veranstalter krank", gelesen.AbsageGrund);

        // Wiederholung: zweite Absage -> 200, keine zweite Wirkung.
        var abgesagtAm = gelesen.AbgesagtAm;
        var wiederholt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookieA,
            new { absage_grund = "Nochmal" }));
        Assert.Equal(HttpStatusCode.OK, wiederholt.StatusCode);

        var nachher = await repository.LesenAsync(terminId);
        Assert.NotNull(nachher);
        Assert.Equal(abgesagtAm, nachher!.AbgesagtAm);
        Assert.Equal("Veranstalter krank", nachher.AbsageGrund);
    }

    private static async Task<HttpResponseMessage> ListeAsync(
        TestAnwendung app,
        string? cookie,
        Guid? ortId,
        string? von = null,
        string? bis = null,
        string? zeitzone = null)
    {
        var teile = new List<string>();
        if (ortId is not null)
        {
            teile.Add($"ort_id={ortId}");
        }

        if (von is not null)
        {
            teile.Add($"von={von}");
        }

        if (bis is not null)
        {
            teile.Add($"bis={bis}");
        }

        if (zeitzone is not null)
        {
            teile.Add($"zeitzone={zeitzone}");
        }

        var pfad = $"{Basis}/termine" + (teile.Count > 0 ? "?" + string.Join("&", teile) : string.Empty);
        return await app.Client.SendAsync(MitCookie(HttpMethod.Get, pfad, cookie));
    }

    private static async Task<List<JsonElement>> TermineAusAsync(HttpResponseMessage antwort)
    {
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("termine").EnumerateArray().Select(e => e.Clone()).ToList();
    }

    [Fact]
    public async Task TageslisteUndAndererOrt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();
        var andererOrtId = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, andererOrtId, "b@example.de");

        // 16:00 Ortszeit Europe/Berlin (Sommerzeit UTC+2) = 14:00 UTC.
        var beginn = new DateTimeOffset(2026, 7, 1, 14, 0, 0, TimeSpan.Zero);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(2)));
        var (andererTerminId, _) = await TerminAnlegenAsync(app, cookieB, TerminBody(
            beginn: beginn, ende: beginn.AddHours(2)));

        // Beispiel: Termin am 01.07. um 16:00 Ortszeit -> 200, enthalten.
        var antwort = await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var termine = await TermineAusAsync(antwort);
        Assert.Contains(termine, t => t.GetProperty("termin_id").GetGuid() == terminId);

        // Gegenbeispiel: Termin eines anderen Ortes -> nicht enthalten.
        Assert.DoesNotContain(termine, t => t.GetProperty("termin_id").GetGuid() == andererTerminId);
    }

    [Fact]
    public async Task UeberMitternachtUndFolgetag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // 23:00-01:00 Ortszeit ueber die Tagesgrenze 01.07. -> 02.07. (21:00-23:00 UTC).
        var beginn = new DateTimeOffset(2026, 7, 1, 21, 0, 0, TimeSpan.Zero);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(2)));

        // Termin am Folgetag 03.07. 10:00 Ortszeit (08:00 UTC).
        var folgeBeginn = new DateTimeOffset(2026, 7, 3, 8, 0, 0, TimeSpan.Zero);
        var (folgeTerminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: folgeBeginn, ende: folgeBeginn.AddHours(1)));

        // Beispiel: an beiden Tagen enthalten.
        var tag1 = await TermineAusAsync(await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01"));
        Assert.Contains(tag1, t => t.GetProperty("termin_id").GetGuid() == terminId);
        var tag2 = await TermineAusAsync(await ListeAsync(app, cookieA, ortId, "2026-07-02", "2026-07-02"));
        Assert.Contains(tag2, t => t.GetProperty("termin_id").GetGuid() == terminId);

        // Gegenbeispiel: Termin am Folgetag -> am Vortag nicht enthalten.
        Assert.DoesNotContain(tag1, t => t.GetProperty("termin_id").GetGuid() == folgeTerminId);
    }

    [Fact]
    public async Task AbendterminMorgensUndStandardHeute()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var heute = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz).Date;
        var abendLokal = new DateTime(heute.Year, heute.Month, heute.Day, 20, 0, 0, DateTimeKind.Unspecified);
        var abendUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(abendLokal, tz), TimeSpan.Zero);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: abendUtc, ende: abendUtc.AddHours(2)));

        // Beispiel: fehlende Zeitangaben -> heutiger Tag (Standard), Abendtermin enthalten.
        var antwort = await ListeAsync(app, cookieA, ortId);
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var termine = await TermineAusAsync(antwort);
        Assert.Contains(termine, t => t.GetProperty("termin_id").GetGuid() == terminId);
    }

    [Fact]
    public async Task SichtbarkeitUndAbsageSichtbar()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var beginn = new DateTimeOffset(2026, 7, 1, 14, 0, 0, TimeSpan.Zero);
        var (oeffentlichId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(1), sichtbarkeit: "oeffentlich"));
        var (internId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(1), sichtbarkeit: "intern"));
        var (abgesagtId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(1), sichtbarkeit: "oeffentlich"));

        var absage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{abgesagtId}/absagen", cookieA,
            new { absage_grund = "Veranstalter krank" }));
        Assert.Equal(HttpStatusCode.OK, absage.StatusCode);

        var termine = await TermineAusAsync(await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01"));

        // Beispiel: oeffentlich enthalten; Gegenbeispiel: intern nicht enthalten.
        Assert.Contains(termine, t => t.GetProperty("termin_id").GetGuid() == oeffentlichId);
        Assert.DoesNotContain(termine, t => t.GetProperty("termin_id").GetGuid() == internId);

        // Beispiel: Absage sichtbar mit Zustand und Grund.
        var abgesagt = termine.Single(t => t.GetProperty("termin_id").GetGuid() == abgesagtId);
        Assert.Equal("abgesagt", abgesagt.GetProperty("zustand").GetString());
        Assert.Equal("Veranstalter krank", abgesagt.GetProperty("absage_grund").GetString());
    }

    [Fact]
    public async Task SortierungNaechsterBeginnUndTerminId()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        var frueh = new DateTimeOffset(2026, 7, 1, 6, 0, 0, TimeSpan.Zero);
        var spaet = new DateTimeOffset(2026, 7, 1, 8, 0, 0, TimeSpan.Zero);
        var (spaetId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: spaet, ende: spaet.AddHours(1)));
        var (fruehId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: frueh, ende: frueh.AddHours(1)));

        // Beispiel: naechster Beginn zuerst.
        var termine = await TermineAusAsync(await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01"));
        Assert.Equal(fruehId, termine[0].GetProperty("termin_id").GetGuid());
        Assert.Equal(spaetId, termine[1].GetProperty("termin_id").GetGuid());

        // Gegenbeispiel: gleicher Beginn -> nach termin_id aufsteigend.
        var gleich = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var (gleichA, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: gleich, ende: gleich.AddHours(1)));
        var (gleichB, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: gleich, ende: gleich.AddHours(1)));
        var gleichTermine = await TermineAusAsync(
            await ListeAsync(app, cookieA, ortId, "2026-07-02", "2026-07-02"));
        var ids = gleichTermine.Select(t => t.GetProperty("termin_id").GetGuid()).ToList();
        Assert.Equal(ids.OrderBy(id => id).ToList(), ids);
        Assert.Contains(gleichA, ids);
        Assert.Contains(gleichB, ids);
    }

    [Fact]
    public async Task EingabeGrenzenLesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // Gegenbeispiel: nur von gesetzt -> 400.
        var nurVon = await ListeAsync(app, cookieA, ortId, von: "2026-07-01");
        Assert.Equal(HttpStatusCode.BadRequest, nurVon.StatusCode);

        // Gegenbeispiel: zeitzone Mars/Base -> 400.
        var zeitzone = await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01", "Mars/Base");
        Assert.Equal(HttpStatusCode.BadRequest, zeitzone.StatusCode);

        // Gegenbeispiel: bis < von -> 400.
        var rueckwaerts = await ListeAsync(app, cookieA, ortId, "2026-07-02", "2026-07-01");
        Assert.Equal(HttpStatusCode.BadRequest, rueckwaerts.StatusCode);

        // Gegenbeispiel: ungueltiges ort_id -> 400.
        var ungueltig = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/termine?ort_id=keine-guid&von=2026-07-01&bis=2026-07-01", cookieA));
        Assert.Equal(HttpStatusCode.BadRequest, ungueltig.StatusCode);

        // Gegenbeispiel: ort_id fehlt -> 400.
        var ohneOrt = await ListeAsync(app, cookieA, null, "2026-07-01", "2026-07-01");
        Assert.Equal(HttpStatusCode.BadRequest, ohneOrt.StatusCode);
    }

    [Fact]
    public async Task ZugriffOhneUndMitSitzung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // Gegenbeispiel: ohne Sitzung -> 401.
        var ohne = await ListeAsync(app, null, ortId, "2026-07-01", "2026-07-01");
        Assert.Equal(HttpStatusCode.Unauthorized, ohne.StatusCode);

        // Beispiel: gueltige Sitzung -> 200.
        var mit = await ListeAsync(app, cookieA, ortId, "2026-07-01", "2026-07-01");
        Assert.Equal(HttpStatusCode.OK, mit.StatusCode);
    }

    [Fact]
    public async Task TerminMitOffsetWirdUtc()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        // Beispiel: POST mit +01:00 -> 201, in UTC gespeichert.
        var offset = TimeSpan.FromHours(1);
        var beginn = new DateTimeOffset(2027, 1, 10, 9, 0, 0, offset);
        var (terminId, _) = await TerminAnlegenAsync(app, cookieA, TerminBody(
            beginn: beginn, ende: beginn.AddHours(2)));
        var gelesen = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(gelesen);
        Assert.Equal(new DateTimeOffset(2027, 1, 10, 8, 0, 0, TimeSpan.Zero), gelesen!.BeginnAm);
        Assert.Equal(new DateTimeOffset(2027, 1, 10, 10, 0, 0, TimeSpan.Zero), gelesen.EndeAm);

        // Gegenbeispiel: PATCH mit Offset -> 200, gleicher Zeitpunkt in UTC.
        var neuerBeginn = new DateTimeOffset(2027, 1, 11, 9, 0, 0, offset);
        var bearbeiten = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/termine/{terminId}", cookieA,
            new
            {
                titel = "Sommerfest neu",
                beschreibung = "Geaenderte Beschreibung.",
                beginn_am = neuerBeginn,
                ende_am = neuerBeginn.AddHours(2),
                zeitzone = "Europe/Berlin",
                ganztaegig = false,
                kostenlos = false,
                veranstalter = "Heimatverein",
                sichtbarkeit = "oeffentlich"
            }));
        Assert.Equal(HttpStatusCode.OK, bearbeiten.StatusCode);
        var nachher = await new TerminRepository(Db()).LesenAsync(terminId);
        Assert.NotNull(nachher);
        Assert.Equal(new DateTimeOffset(2027, 1, 11, 8, 0, 0, TimeSpan.Zero), nachher!.BeginnAm);
        Assert.Equal(new DateTimeOffset(2027, 1, 11, 10, 0, 0, TimeSpan.Zero), nachher.EndeAm);
    }
}
