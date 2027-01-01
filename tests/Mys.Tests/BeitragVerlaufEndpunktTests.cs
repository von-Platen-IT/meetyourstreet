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

public class BeitragVerlaufEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string GueltigerText = "Ein gueltiger Aushang fuer den Ort.";
    private const string GueltigeAntwort = "Eine gueltige Antwort auf den Aushang.";

    static BeitragVerlaufEndpunktTests()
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
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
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
        TestAnwendung app, Guid ortId, string email, string anzeigename = "Anna")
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

    private static async Task<Guid> BeitragDirektAnlegenAsync(
        Guid ortId,
        Guid? verfasserKontoId,
        string text,
        DateTimeOffset? veroeffentlichtAm,
        Guid? elternbeitragId = null,
        string zustand = BeitragRegeln.ZustandVeroeffentlicht,
        DateTimeOffset? bearbeitetAm = null)
    {
        var repository = new BeitragRepository(Db());
        var jetzt = DateTimeOffset.UtcNow;
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = verfasserKontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            ElternbeitragId = elternbeitragId,
            Zustand = zustand,
            VeroeffentlichungsStatus = zustand == BeitragRegeln.ZustandVeroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = veroeffentlichtAm,
            BearbeitetAm = bearbeitetAm,
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            ErstelltAm = jetzt,
            ZuletztGeaendertAm = jetzt
        });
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

    private static async Task<JsonElement> VerlaufLesenAsync(
        TestAnwendung app, string? cookie, Guid beitragId, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragId}", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public async Task Permalink_lesen_200_mit_chronologischen_antworten_und_gegenbeispielen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 1, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

        var kopfId = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigerText, t1);
        var antwort1 = await BeitragDirektAnlegenAsync(ortId, berndId, GueltigeAntwort, t2, kopfId);
        var antwort2 = await BeitragDirektAnlegenAsync(ortId, annaId, "Eine zweite Antwort auf den Aushang.", t3, kopfId);

        // Gast ohne Sitzung liest den Permalink.
        var json = await VerlaufLesenAsync(app, null, kopfId);
        var beitrag = json.GetProperty("beitrag");
        Assert.Equal(kopfId, beitrag.GetProperty("beitrag_id").GetGuid());
        Assert.Equal("Anna", beitrag.GetProperty("anzeigename").GetString());
        Assert.Equal("Wassenberg", beitrag.GetProperty("ort").GetString());
        Assert.Equal(ortId, beitrag.GetProperty("ort_id").GetGuid());
        Assert.Equal(JsonValueKind.Null, beitrag.GetProperty("bearbeitet_am").ValueKind);
        Assert.Equal(JsonValueKind.Null, beitrag.GetProperty("elternbeitrag_id").ValueKind);

        var antworten = json.GetProperty("antworten");
        Assert.Equal(2, antworten.GetArrayLength());
        Assert.Equal(antwort1, antworten[0].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(kopfId, antworten[0].GetProperty("elternbeitrag_id").GetGuid());
        Assert.Equal("Bernd", antworten[0].GetProperty("anzeigename").GetString());
        Assert.Equal(antwort2, antworten[1].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(kopfId, antworten[1].GetProperty("elternbeitrag_id").GetGuid());

        // Unbekannte Kennung -> 404.
        await VerlaufLesenAsync(app, null, Guid.NewGuid(), HttpStatusCode.NotFound);

        // Entwurf -> 404.
        var entwurfId = await BeitragDirektAnlegenAsync(
            ortId, annaId, "Ein Entwurf, der nicht sichtbar sein darf.", null,
            zustand: BeitragRegeln.ZustandEntwurf);
        await VerlaufLesenAsync(app, null, entwurfId, HttpStatusCode.NotFound);

        // Kein RWI-Aufruf durch das Lesen.
        Assert.Equal(0, app.Rwi.AnzahlKartenAnlage);
    }

    [Fact]
    public async Task Antwort_Permalink_liefert_die_wurzel_und_keinen_fremden_verlauf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 1, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

        var kopfA = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigerText, t1);
        var antwortA = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigeAntwort, t2, kopfA);
        var kopfB = await BeitragDirektAnlegenAsync(ortId, annaId, "Ein zweiter Aushang im selben Ort.", t3);
        var antwortB = await BeitragDirektAnlegenAsync(ortId, annaId, "Antwort auf den zweiten Aushang.", t3, kopfB);

        var json = await VerlaufLesenAsync(app, null, antwortA);
        Assert.Equal(kopfA, json.GetProperty("beitrag").GetProperty("beitrag_id").GetGuid());
        var antworten = json.GetProperty("antworten");
        Assert.Equal(1, antworten.GetArrayLength());
        Assert.Equal(antwortA, antworten[0].GetProperty("beitrag_id").GetGuid());

        // Der zweite Verlauf taucht nicht auf.
        var text = json.GetRawText();
        Assert.DoesNotContain("zweiter Aushang", text, StringComparison.Ordinal);
        Assert.DoesNotContain(antwortB.ToString(), text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Oeffentlichkeit_ausgeblendeter_kopf_404_und_ausgeblendete_antwort_fehlt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 1, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

        var kopfId = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigerText, t1);
        var sichtbar = await BeitragDirektAnlegenAsync(ortId, berndId, GueltigeAntwort, t2, kopfId);
        var ausgeblendet = await BeitragDirektAnlegenAsync(
            ortId, annaId, "Diese Antwort wird moderativ ausgeblendet.", t3, kopfId);
        var entwurf = await BeitragDirektAnlegenAsync(
            ortId, annaId, "Diese Antwort bleibt ein Entwurf.", null, kopfId,
            zustand: BeitragRegeln.ZustandEntwurf);

        await ModerativAusblendenAsync(ausgeblendet, berndId, annaId);

        var json = await VerlaufLesenAsync(app, null, kopfId);
        var antworten = json.GetProperty("antworten");
        Assert.Equal(1, antworten.GetArrayLength());
        Assert.Equal(sichtbar, antworten[0].GetProperty("beitrag_id").GetGuid());

        var text = json.GetRawText();
        Assert.DoesNotContain("moderativ ausgeblendet", text, StringComparison.Ordinal);
        Assert.DoesNotContain("bleibt ein Entwurf", text, StringComparison.Ordinal);
        Assert.DoesNotContain(entwurf.ToString(), text, StringComparison.OrdinalIgnoreCase);

        // Kopf moderativ ausgeblendet -> 404.
        await ModerativAusblendenAsync(kopfId, berndId, annaId);
        await VerlaufLesenAsync(app, null, kopfId, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Abgrenzung_kein_geloeschter_text_und_bearbeitet_am_gesetzt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 1, 11, 0, 0, TimeSpan.Zero);
        var bearbeitetAm = new DateTimeOffset(2026, 7, 1, 13, 0, 0, TimeSpan.Zero);

        var kopfId = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigerText, t1, bearbeitetAm: bearbeitetAm);
        var antwortId = await BeitragDirektAnlegenAsync(ortId, annaId, GueltigeAntwort, t2, kopfId);

        // Antwort widerrufen (Text und Verfasserzuordnung werden geleert).
        var repository = new BeitragRepository(Db());
        await repository.ZustandSetzenAsync(antwortId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);

        var json = await VerlaufLesenAsync(app, null, kopfId);
        Assert.Equal(0, json.GetProperty("antworten").GetArrayLength());
        Assert.DoesNotContain(GueltigeAntwort, json.GetRawText(), StringComparison.Ordinal);
        Assert.NotEqual(JsonValueKind.Null,
            json.GetProperty("beitrag").GetProperty("bearbeitet_am").ValueKind);
    }
}
