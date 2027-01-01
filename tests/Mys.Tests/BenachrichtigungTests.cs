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

/// <summary>
/// Hinweiszeile „Neu seit deinem letzten Besuch" (E-MYS-160, WP-12-16):
/// GET /api/mys/v1/benachrichtigungen und POST /api/mys/v1/benachrichtigungen/gesehen.
/// </summary>
public class BenachrichtigungTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static BenachrichtigungTests()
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
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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

    private static async Task<Guid> BeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        string text,
        DateTimeOffset veroeffentlichtAm,
        Guid? elternbeitragId = null)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Kreis = "nachbarschaft",
            Text = text,
            ElternbeitragId = elternbeitragId,
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = veroeffentlichtAm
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

    private static async Task KontoErstelltAmSetzenAsync(Guid kontoId, DateTimeOffset zeitpunkt)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "UPDATE konto SET erstellt_am = @Zeitpunkt WHERE konto_id = @Id;",
            new { Zeitpunkt = zeitpunkt, Id = kontoId });
    }

    private static async Task UngeleseneNachrichtAnlegenAsync(
        Guid empfaengerKontoId, Guid absenderKontoId, DateTimeOffset gesendetAm)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anfrageId = Guid.NewGuid();
        var gespraechId = Guid.NewGuid();
        await connection.ExecuteAsync(
            """
            INSERT INTO kontaktanfrage (kontaktanfrage_id, von_konto_id, an_konto_id, zustand, erstellt_am, beantwortet_am)
            VALUES (@AnfrageId, @Von, @An, 'angenommen', @Jetzt, @Jetzt);
            INSERT INTO gespraech (gespraech_id, art, kontaktanfrage_id, zustand, erstellt_am)
            VALUES (@GespraechId, 'einzel', @AnfrageId, 'aktiv', @Jetzt);
            INSERT INTO gespraech_teilnehmer (gespraech_id, konto_id, rolle, gueltig_von)
            VALUES (@GespraechId, @Von, 'mitglied', @Jetzt), (@GespraechId, @An, 'mitglied', @Jetzt);
            INSERT INTO nachricht (nachricht_id, gespraech_id, absender_konto_id, text, gesendet_am,
                                   zustand, idempotenz_schluessel, sequenz)
            VALUES (@NachrichtId, @GespraechId, @Von, 'Hallo', @Jetzt, 'gesendet', @Schluessel, 1);
            """,
            new
            {
                AnfrageId = anfrageId,
                GespraechId = gespraechId,
                Von = absenderKontoId,
                An = empfaengerKontoId,
                Jetzt = gesendetAm,
                NachrichtId = Guid.NewGuid(),
                Schluessel = Guid.NewGuid().ToString()
            });
    }

    private static async Task TerminAnlegenAsync(
        Guid beitragId, Guid ortId, string titel,
        DateTimeOffset abgesagtAm, string zustand = "abgesagt")
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO termin (termin_id, beitrag_id, ort_id, titel, beginn_am, ende_am,
                                zeitzone, ganztaegig, sichtbarkeit, zustand, abgesagt_am,
                                erstellt_am, zuletzt_geaendert_am)
            VALUES (@TerminId, @BeitragId, @OrtId, @Titel, @Beginn, @Ende,
                    'Europe/Berlin', false, 'oeffentlich', @Zustand, @AbgesagtAm,
                    @Jetzt, @Jetzt);
            """,
            new
            {
                TerminId = Guid.NewGuid(),
                BeitragId = beitragId,
                OrtId = ortId,
                Titel = titel,
                Beginn = abgesagtAm.AddHours(1),
                Ende = abgesagtAm.AddHours(2),
                Zustand = zustand,
                AbgesagtAm = zustand == "abgesagt" ? abgesagtAm : (DateTimeOffset?)null,
                Jetzt = DateTimeOffset.UtcNow
            });
    }

    private static async Task TerminMitBeginnAnlegenAsync(
        Guid beitragId, Guid ortId, string titel, DateTimeOffset beginnAm,
        string zustand = "geplant", DateTimeOffset? abgesagtAm = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO termin (termin_id, beitrag_id, ort_id, titel, beginn_am, ende_am,
                                zeitzone, ganztaegig, sichtbarkeit, zustand, abgesagt_am,
                                erstellt_am, zuletzt_geaendert_am)
            VALUES (@TerminId, @BeitragId, @OrtId, @Titel, @Beginn, @Ende,
                    'Europe/Berlin', false, 'oeffentlich', @Zustand, @AbgesagtAm,
                    @Jetzt, @Jetzt);
            """,
            new
            {
                TerminId = Guid.NewGuid(),
                BeitragId = beitragId,
                OrtId = ortId,
                Titel = titel,
                Beginn = beginnAm,
                Ende = beginnAm.AddHours(1),
                Zustand = zustand,
                AbgesagtAm = abgesagtAm,
                Jetzt = DateTimeOffset.UtcNow
            });
    }

    private static async Task GesehenAmSetzenAsync(Guid kontoId, DateTimeOffset? zeitpunkt)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "UPDATE konto SET benachrichtigungen_gesehen_am = @Zeitpunkt WHERE konto_id = @Id;",
            new { Zeitpunkt = zeitpunkt, Id = kontoId });
    }

    private static async Task KontaktanfrageAnlegenAsync(
        Guid vonKontoId, Guid anKontoId, DateTimeOffset erstelltAm, string zustand = "offen")
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO kontaktanfrage (von_konto_id, an_konto_id, zustand, erstellt_am, beantwortet_am)
            VALUES (@Von, @An, @Zustand, @ErstelltAm, @BeantwortetAm);
            """,
            new
            {
                Von = vonKontoId,
                An = anKontoId,
                Zustand = zustand,
                ErstelltAm = erstelltAm,
                BeantwortetAm = zustand is "angenommen" or "abgelehnt" ? erstelltAm : (DateTimeOffset?)null
            });
    }

    private static async Task ZusageAnlegenAsync(
        Guid beitragId, Guid kontoId, string zustand = "zugesagt")
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO zusage (zusage_id, beitrag_id, konto_id, zustand, zugesagt_am, zurueckgezogen_am)
            VALUES (@ZusageId, @BeitragId, @KontoId, @Zustand, @Jetzt, @ZurueckgezogenAm);
            """,
            new
            {
                ZusageId = Guid.NewGuid(),
                BeitragId = beitragId,
                KontoId = kontoId,
                Zustand = zustand,
                Jetzt = DateTimeOffset.UtcNow,
                ZurueckgezogenAm = zustand == "zurueckgezogen"
                    ? DateTimeOffset.UtcNow
                    : (DateTimeOffset?)null
            });
    }

    private static async Task BeitragAusblendenAsync(
        Guid beitragId, Guid melderKontoId, Guid moderatorKontoId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var meldungId = Guid.NewGuid();
        await connection.ExecuteAsync(
            """
            INSERT INTO meldung (meldung_id, melder_konto_id, ziel_art, ziel_id, grund, zustand,
                                 erstellt_am, entscheidung, entschieden_von_konto_id, entschieden_am)
            VALUES (@MeldungId, @Melder, 'beitrag', @BeitragId, 'Test', 'entschieden',
                    @Jetzt, 'ausblenden', @Moderator, @Jetzt);
            INSERT INTO moderationsentscheidung (entscheidung_id, meldung_id, moderator_konto_id,
                                                 entscheidung, begruendung, erstellt_am)
            VALUES (@EntscheidungId, @MeldungId, @Moderator, 'ausblenden', 'Test', @Jetzt);
            """,
            new
            {
                MeldungId = meldungId,
                Melder = melderKontoId,
                BeitragId = beitragId,
                Moderator = moderatorKontoId,
                EntscheidungId = Guid.NewGuid(),
                Jetzt = DateTimeOffset.UtcNow
            });
    }

    private static async Task BeitragZustandSetzenAsync(Guid beitragId, string zustand)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            "UPDATE beitrag SET zustand = @Zustand WHERE beitrag_id = @Id;",
            new { Zustand = zustand, Id = beitragId });
    }

    [Fact]
    public async Task OhneSitzungLiefertBenachrichtigungen401()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var lesen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", null));
        Assert.Equal(HttpStatusCode.Unauthorized, lesen.StatusCode);

        var gesehen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/benachrichtigungen/gesehen", null));
        Assert.Equal(HttpStatusCode.Unauthorized, gesehen.StatusCode);
    }

    [Fact]
    public async Task NachrichtUndNeuerBeitragErgebenBeideListenMitSummeUndFesterReihenfolge()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await BeitragAnlegenAsync(ortId, annaId, "Neuer Beitrag seit gestern.", jetzt.AddHours(-1));
        await UngeleseneNachrichtAnlegenAsync(berndId, annaId, jetzt.AddHours(-1));

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var roh = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(roh);
        var wurzel = dokument.RootElement;

        var nachrichten = wurzel.GetProperty("nachrichten").EnumerateArray().ToList();
        var neuigkeiten = wurzel.GetProperty("neuigkeiten").EnumerateArray().ToList();
        Assert.Single(nachrichten);
        Assert.Single(neuigkeiten);
        Assert.Equal("nachricht", nachrichten[0].GetProperty("art").GetString());
        Assert.Equal(1, nachrichten[0].GetProperty("anzahl").GetInt32());
        Assert.Equal("neuigkeit", neuigkeiten[0].GetProperty("art").GetString());
        Assert.Equal(1, neuigkeiten[0].GetProperty("anzahl").GetInt32());
        Assert.Equal(2, wurzel.GetProperty("gesamt").GetInt32());

        var indexNachrichten = roh.IndexOf("\"nachrichten\"", StringComparison.Ordinal);
        var indexNeuigkeiten = roh.IndexOf("\"neuigkeiten\"", StringComparison.Ordinal);
        Assert.True(indexNachrichten >= 0 && indexNeuigkeiten >= 0);
        Assert.True(indexNachrichten < indexNeuigkeiten,
            "nachrichten muss vor neuigkeiten stehen.");
    }

    [Fact]
    public async Task BeitragVorDerSchwelleErscheintNicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-2));
        await using (var conn = new NpgsqlConnection(ConnectionString()))
        {
            await conn.OpenAsync();
            await conn.ExecuteAsync(
                "UPDATE konto SET benachrichtigungen_gesehen_am = @Jetzt WHERE konto_id = @Id;",
                new { Jetzt = jetzt.AddHours(-2), Id = berndId });
        }

        await BeitragAnlegenAsync(ortId, annaId, "Alter Beitrag vor der Schwelle.", jetzt.AddHours(-3));

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        Assert.Empty(wurzel.GetProperty("neuigkeiten").EnumerateArray());
        Assert.Equal(0, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task GesehenMarkierenSetzt204UndLeertDieListe()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await BeitragAnlegenAsync(ortId, annaId, "Neuer Beitrag vor dem Markieren.", jetzt.AddHours(-1));

        var vorher = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, vorher.StatusCode);
        using (var dokument = JsonDocument.Parse(await vorher.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1, dokument.RootElement.GetProperty("gesamt").GetInt32());
        }

        var markieren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/benachrichtigungen/gesehen", berndCookie));
        Assert.Equal(HttpStatusCode.NoContent, markieren.StatusCode);

        var nachher = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, nachher.StatusCode);
        using (var dokument = JsonDocument.Parse(await nachher.Content.ReadAsStringAsync()))
        {
            var wurzel = dokument.RootElement;
            Assert.Equal(0, wurzel.GetProperty("gesamt").GetInt32());
            Assert.NotEqual(JsonValueKind.Null, wurzel.GetProperty("gesehen_am").ValueKind);
        }
    }

    [Fact]
    public async Task ZusageMitAbgesagtemTerminErgibtAbsageZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-1));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var absagen = wurzel.GetProperty("absagen").EnumerateArray().ToList();
        Assert.Single(absagen);
        Assert.Equal("absage", absagen[0].GetProperty("art").GetString());
        Assert.Equal(1, absagen[0].GetProperty("anzahl").GetInt32());
        Assert.Equal("Termin abgesagt", absagen[0].GetProperty("titel").GetString());
        Assert.Equal(1, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task ZusageMitNichtAbgesagtemTerminErgibtKeineAbsage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-1), zustand: "geplant");
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        Assert.Empty(wurzel.GetProperty("absagen").EnumerateArray());
        Assert.Equal(0, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task AbsageVorDerSchwelleErgibtKeineAbsage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddHours(-2));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddHours(-4));
        await TerminAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-3));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("absagen").EnumerateArray());
    }

    [Fact]
    public async Task ZurueckgezogeneZusageErgibtKeineAbsage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-1));
        await ZusageAnlegenAsync(beitragId, berndId, zustand: "zurueckgezogen");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("absagen").EnumerateArray());
    }

    [Fact]
    public async Task ReihenfolgeNachrichtenAbsagenNeuigkeiten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-1));
        await ZusageAnlegenAsync(beitragId, berndId);
        var erinnerungBeitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Ausflug.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(erinnerungBeitragId, ortId, "Ausflug", jetzt.AddHours(2));
        await ZusageAnlegenAsync(erinnerungBeitragId, berndId);
        await BeitragAnlegenAsync(ortId, annaId, "Neuer Beitrag seit gestern.", jetzt.AddHours(-1));
        await UngeleseneNachrichtAnlegenAsync(berndId, annaId, jetzt.AddHours(-1));
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-1));
        var eigenerBeitragId = await BeitragAnlegenAsync(ortId, berndId, "Meine Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Antwort auf deine Frage.", jetzt.AddHours(-1),
            elternbeitragId: eigenerBeitragId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        var roh = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(roh);
        var wurzel = dokument.RootElement;
        Assert.Single(wurzel.GetProperty("nachrichten").EnumerateArray());
        Assert.Single(wurzel.GetProperty("anfragen").EnumerateArray());
        Assert.Single(wurzel.GetProperty("antworten").EnumerateArray());
        Assert.Single(wurzel.GetProperty("erinnerungen").EnumerateArray());
        Assert.Single(wurzel.GetProperty("absagen").EnumerateArray());
        Assert.Single(wurzel.GetProperty("neuigkeiten").EnumerateArray());
        Assert.Equal(7, wurzel.GetProperty("gesamt").GetInt32());

        var indexNachrichten = roh.IndexOf("\"nachrichten\"", StringComparison.Ordinal);
        var indexAnfragen = roh.IndexOf("\"anfragen\"", StringComparison.Ordinal);
        var indexAntworten = roh.IndexOf("\"antworten\"", StringComparison.Ordinal);
        var indexErinnerungen = roh.IndexOf("\"erinnerungen\"", StringComparison.Ordinal);
        var indexAbsagen = roh.IndexOf("\"absagen\"", StringComparison.Ordinal);
        var indexNeuigkeiten = roh.IndexOf("\"neuigkeiten\"", StringComparison.Ordinal);
        Assert.True(indexNachrichten >= 0 && indexAnfragen >= 0 && indexAntworten >= 0
            && indexErinnerungen >= 0 && indexAbsagen >= 0 && indexNeuigkeiten >= 0);
        Assert.True(indexNachrichten < indexAnfragen, "nachrichten muss vor anfragen stehen.");
        Assert.True(indexAnfragen < indexAntworten, "anfragen muss vor antworten stehen.");
        Assert.True(indexAntworten < indexErinnerungen, "antworten muss vor erinnerungen stehen.");
        Assert.True(indexErinnerungen < indexAbsagen, "erinnerungen muss vor absagen stehen.");
        Assert.True(indexAbsagen < indexNeuigkeiten, "absagen muss vor neuigkeiten stehen.");
    }

    [Fact]
    public async Task AntwortAufEigenenBeitragErgibtAntwortZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var eigenerBeitragId = await BeitragAnlegenAsync(ortId, berndId, "Meine Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Antwort auf deine Frage.", jetzt.AddHours(-1),
            elternbeitragId: eigenerBeitragId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var antworten = wurzel.GetProperty("antworten").EnumerateArray().ToList();
        Assert.Single(antworten);
        Assert.Equal("antwort", antworten[0].GetProperty("art").GetString());
        Assert.Equal(1, antworten[0].GetProperty("anzahl").GetInt32());
        Assert.Equal("Neue Antworten auf deine Beiträge", antworten[0].GetProperty("titel").GetString());
        Assert.Equal(2, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task EigeneAntwortAufEigenenBeitragErgibtKeineAntwortZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var eigenerBeitragId = await BeitragAnlegenAsync(ortId, berndId, "Meine Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, berndId, "Nachtrag von mir.", jetzt.AddHours(-1),
            elternbeitragId: eigenerBeitragId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("antworten").EnumerateArray());
    }

    [Fact]
    public async Task AntwortVorDerSchwelleErgibtKeineAntwortZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-2));
        await GesehenAmSetzenAsync(berndId, jetzt.AddHours(-2));
        var eigenerBeitragId = await BeitragAnlegenAsync(ortId, berndId, "Meine Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Alte Antwort.", jetzt.AddHours(-3),
            elternbeitragId: eigenerBeitragId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("antworten").EnumerateArray());
    }

    [Fact]
    public async Task AntwortAufFremdenBeitragErgibtKeineAntwortZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var fremderBeitragId = await BeitragAnlegenAsync(ortId, annaId, "Fremde Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Antwort auf fremde Frage.", jetzt.AddHours(-1),
            elternbeitragId: fremderBeitragId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("antworten").EnumerateArray());
    }

    [Fact]
    public async Task AusgeblendeteOderNichtVeroeffentlichteAntwortErgibtKeineAntwortZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));

        var ausgeblendetElternId = await BeitragAnlegenAsync(ortId, berndId, "Meine Frage.", jetzt.AddDays(-2));
        var ausgeblendetAntwortId = await BeitragAnlegenAsync(ortId, annaId, "Ausgeblendete Antwort.",
            jetzt.AddHours(-1), elternbeitragId: ausgeblendetElternId);
        await BeitragAusblendenAsync(ausgeblendetAntwortId, annaId, annaId);

        var entwurfElternId = await BeitragAnlegenAsync(ortId, berndId, "Meine zweite Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Antwort auf Entwurf.", jetzt.AddHours(-1),
            elternbeitragId: entwurfElternId);
        await BeitragZustandSetzenAsync(entwurfElternId, "entwurf");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("antworten").EnumerateArray());
    }

    [Fact]
    public async Task ZweiAntwortenErgebenEineZeileMitAnzahlZweiUndJuengsterZeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (claraId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "clara@example.de", "Clara");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var ersteFrageId = await BeitragAnlegenAsync(ortId, berndId, "Erste Frage.", jetzt.AddDays(-2));
        var zweiteFrageId = await BeitragAnlegenAsync(ortId, berndId, "Zweite Frage.", jetzt.AddDays(-2));
        await BeitragAnlegenAsync(ortId, annaId, "Erste Antwort.", jetzt.AddHours(-2),
            elternbeitragId: ersteFrageId);
        var juengste = jetzt.AddHours(-1);
        await BeitragAnlegenAsync(ortId, claraId, "Zweite Antwort.", juengste,
            elternbeitragId: zweiteFrageId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var antworten = wurzel.GetProperty("antworten").EnumerateArray().ToList();
        Assert.Single(antworten);
        Assert.Equal(2, antworten[0].GetProperty("anzahl").GetInt32());
        var zeit = antworten[0].GetProperty("zeit").GetDateTimeOffset();
        Assert.Equal(juengste, zeit, TimeSpan.FromSeconds(1));
        Assert.Equal(4, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task AusgeblendeterOderNichtVeroeffentlichterBeitragErgibtKeineAbsage()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));

        var ausgeblendetId = await BeitragAnlegenAsync(ortId, annaId, "Ausgeblendeter Beitrag.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(ausgeblendetId, ortId, "Ausgeblendet", jetzt.AddHours(-1));
        await ZusageAnlegenAsync(ausgeblendetId, berndId);
        await BeitragAusblendenAsync(ausgeblendetId, annaId, annaId);

        var entwurfId = await BeitragAnlegenAsync(ortId, annaId, "Entwurf eines Beitrags.", jetzt.AddDays(-2));
        await TerminAnlegenAsync(entwurfId, ortId, "Entwurf", jetzt.AddHours(-1));
        await ZusageAnlegenAsync(entwurfId, berndId);
        await BeitragZustandSetzenAsync(entwurfId, "entwurf");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("absagen").EnumerateArray());
    }

    [Fact]
    public async Task ZusageMitTerminInZweiStundenErgibtErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(2));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var erinnerungen = wurzel.GetProperty("erinnerungen").EnumerateArray().ToList();
        Assert.Single(erinnerungen);
        Assert.Equal("erinnerung", erinnerungen[0].GetProperty("art").GetString());
        Assert.Equal(1, erinnerungen[0].GetProperty("anzahl").GetInt32());
        Assert.Equal("Termin steht bevor", erinnerungen[0].GetProperty("titel").GetString());
        Assert.Equal(1, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task TerminInDreissigStundenErgibtKeineErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(30));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
    }

    [Fact]
    public async Task TerminInDerVergangenheitErgibtKeineErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(-2));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
    }

    [Fact]
    public async Task AbgesagterTerminInZweiStundenErgibtKeineErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(2),
            zustand: "abgesagt", abgesagtAm: jetzt.AddHours(-1));
        await ZusageAnlegenAsync(beitragId, berndId);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
    }

    [Fact]
    public async Task ZurueckgezogeneZusageErgibtKeineErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(2));
        await ZusageAnlegenAsync(beitragId, berndId, zustand: "zurueckgezogen");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
    }

    [Fact]
    public async Task LesestandNachFensterbeginnUnterdruecktErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-2));
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Termin mit Sommerfest.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(beitragId, ortId, "Sommerfest", jetzt.AddHours(2));
        await ZusageAnlegenAsync(beitragId, berndId);

        await GesehenAmSetzenAsync(berndId, jetzt.AddHours(-1));
        var mitLesestand = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, mitLesestand.StatusCode);
        using (var dokument = JsonDocument.Parse(await mitLesestand.Content.ReadAsStringAsync()))
        {
            Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
        }

        await GesehenAmSetzenAsync(berndId, jetzt.AddDays(-2));
        var ohneLesestand = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, ohneLesestand.StatusCode);
        using (var dokument = JsonDocument.Parse(await ohneLesestand.Content.ReadAsStringAsync()))
        {
            Assert.Single(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
        }
    }

    [Fact]
    public async Task AusgeblendeterOderNichtVeroeffentlichterBeitragErgibtKeineErinnerung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));

        var ausgeblendetId = await BeitragAnlegenAsync(ortId, annaId, "Ausgeblendeter Beitrag.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(ausgeblendetId, ortId, "Ausgeblendet", jetzt.AddHours(2));
        await ZusageAnlegenAsync(ausgeblendetId, berndId);
        await BeitragAusblendenAsync(ausgeblendetId, annaId, annaId);

        var entwurfId = await BeitragAnlegenAsync(ortId, annaId, "Entwurf eines Beitrags.", jetzt.AddDays(-2));
        await TerminMitBeginnAnlegenAsync(entwurfId, ortId, "Entwurf", jetzt.AddHours(2));
        await ZusageAnlegenAsync(entwurfId, berndId);
        await BeitragZustandSetzenAsync(entwurfId, "entwurf");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("erinnerungen").EnumerateArray());
    }

    [Fact]
    public async Task EingehendeOffeneKontaktanfrageErgibtAnfrageZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-1));

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var anfragen = wurzel.GetProperty("anfragen").EnumerateArray().ToList();
        Assert.Single(anfragen);
        Assert.Equal("anfrage", anfragen[0].GetProperty("art").GetString());
        Assert.Equal(1, anfragen[0].GetProperty("anzahl").GetInt32());
        Assert.Equal("Neue Kontaktanfragen", anfragen[0].GetProperty("titel").GetString());
        Assert.Equal(1, wurzel.GetProperty("gesamt").GetInt32());
    }

    [Fact]
    public async Task EigeneAusgehendeKontaktanfrageErgibtKeineAnfrageZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await KontaktanfrageAnlegenAsync(berndId, annaId, jetzt.AddHours(-1));

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("anfragen").EnumerateArray());
    }

    [Fact]
    public async Task KontaktanfrageVorDerSchwelleErgibtKeineAnfrageZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-2));
        await GesehenAmSetzenAsync(berndId, jetzt.AddHours(-2));
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-3));

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("anfragen").EnumerateArray());
    }

    [Fact]
    public async Task KontaktanfrageInAnderemZustandErgibtKeineAnfrageZeile()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-1), zustand: "angenommen");
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-1), zustand: "abgelehnt");
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-1), zustand: "zurueckgezogen");

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Empty(dokument.RootElement.GetProperty("anfragen").EnumerateArray());
    }

    [Fact]
    public async Task ZweiOffeneKontaktanfragenErgebenEineZeileMitAnzahlZweiUndJuengsterZeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (claraId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "clara@example.de", "Clara");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        await KontoErstelltAmSetzenAsync(berndId, jetzt.AddDays(-1));
        await KontaktanfrageAnlegenAsync(annaId, berndId, jetzt.AddHours(-2));
        var juengste = jetzt.AddHours(-1);
        await KontaktanfrageAnlegenAsync(claraId, berndId, juengste);

        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/benachrichtigungen", berndCookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);

        using var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        var wurzel = dokument.RootElement;
        var anfragen = wurzel.GetProperty("anfragen").EnumerateArray().ToList();
        Assert.Single(anfragen);
        Assert.Equal(2, anfragen[0].GetProperty("anzahl").GetInt32());
        var zeit = anfragen[0].GetProperty("zeit").GetDateTimeOffset();
        Assert.Equal(juengste, zeit, TimeSpan.FromSeconds(1));
        Assert.Equal(2, wurzel.GetProperty("gesamt").GetInt32());
    }
}
