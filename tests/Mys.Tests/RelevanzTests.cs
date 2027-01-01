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
/// Prüfungen WP-13-05: Relevanzsortierung, Seiten, Spiegel <c>konto_verbundenheit</c>,
/// Filter und Ausfall der RWI-Naht (E-MYS-181, uistructure.md A14).
/// </summary>
public class RelevanzTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static RelevanzTests()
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
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
    }

    private sealed class TestRwiVerhaeltnisse : IRwiVerhaeltnisse
    {
        public Func<Guid, RwiKnotenStand> Antwort { get; set; } =
            _ => new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);

        public List<Guid> Abrufe { get; } = new();

        public Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
            RwiKnoten knoten, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
            RwiVerhaeltnis verhaeltnis, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
            RwiMitglied mitglied, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
            RwiMitglied mitglied, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiKnotenStand> KnotenLesenAsync(
            Guid kennung, CancellationToken cancellationToken = default)
        {
            Abrufe.Add(kennung);
            return Task.FromResult(Antwort(kennung));
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public TestRwiVerhaeltnisse Verhaeltnisse { get; } = new();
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
                    services.RemoveAll<IRwiVerhaeltnisse>();
                    services.AddSingleton<IRwiVerhaeltnisse>(Verhaeltnisse);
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
            "DROP TABLE IF EXISTS konto_verbundenheit CASCADE; DROP TABLE IF EXISTS konto_voreinstellung CASCADE; DROP TABLE IF EXISTS ort_lesestand CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, leihangebot, beitrag_hashtag, beitrag_lesung, hashtag, beitrag, konto_extern, konto_rolle, rolle, rwi_knoten_nachhol, rwi_nachhol, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort, gruppe_mitglied, gruppe CASCADE;");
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
        string art = "Nachricht")
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = art,
            Text = text,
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

    private static async Task<JsonElement> RelevanzLesenAsync(
        TestAnwendung app, string? cookie, string query, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege?{query}", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static List<Guid> Ids(JsonElement antwort)
        => antwort.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();

    private static async Task VerbundenheitSetzenAsync(Guid kontoId, int verbindungen)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO konto_verbundenheit (konto_id, verbindungen, stand_am)
            VALUES (@KontoId, @Verbindungen, @Jetzt)
            ON CONFLICT (konto_id) DO UPDATE
            SET verbindungen = EXCLUDED.verbindungen, stand_am = EXCLUDED.stand_am;
            """, new { KontoId = kontoId, Verbindungen = verbindungen, Jetzt = DateTimeOffset.UtcNow });
    }

    private static async Task LesungSetzenAsync(Guid beitragId, Guid kontoId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO beitrag_lesung (beitrag_id, konto_id, gelesen_am)
            VALUES (@BeitragId, @KontoId, @Jetzt)
            ON CONFLICT (beitrag_id, konto_id) DO NOTHING;
            """, new { BeitragId = beitragId, KontoId = kontoId, Jetzt = DateTimeOffset.UtcNow });
    }

    [Fact]
    public async Task Relevanz_vier_Stufen_in_fester_Reihenfolge()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");
        var (claraId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "clara@example.de", "Clara");

        var jetzt = DateTimeOffset.UtcNow;
        var frisch = await BeitragAnlegenAsync(ortId, claraId, "Frisch aus den letzten 24 Stunden.", jetzt.AddHours(-1));
        var gelesen = await BeitragAnlegenAsync(ortId, annaId, "Aelter, aber viel gelesen.", jetzt.AddHours(-48));
        var vernetzt = await BeitragAnlegenAsync(ortId, berndId, "Aelter, Verfasser gut vernetzt.", jetzt.AddHours(-48));
        var neuer = await BeitragAnlegenAsync(ortId, claraId, "Aelter, gleiche Stufe, neuer.", jetzt.AddHours(-48));
        var aelter = await BeitragAnlegenAsync(ortId, claraId, "Aelter, gleiche Stufe, aelter.", jetzt.AddHours(-72));

        // Lesungen: der aeltere Beitrag hat drei, der frische null.
        await LesungSetzenAsync(gelesen, annaId);
        await LesungSetzenAsync(gelesen, berndId);
        await LesungSetzenAsync(gelesen, claraId);

        // Verbundenheit: Bernd 5, Anna und Clara 0. Die RWI-Naht faellt aus, der Spiegel bleibt.
        await VerbundenheitSetzenAsync(berndId, 5);
        await VerbundenheitSetzenAsync(annaId, 0);
        await VerbundenheitSetzenAsync(claraId, 0);

        var antwort = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=20");
        var ids = Ids(antwort);

        Assert.Equal(new[] { frisch, gelesen, vernetzt, neuer, aelter }, ids);
        Assert.Equal(0, antwort.GetProperty("seite").GetInt32());
        Assert.False(antwort.GetProperty("hatMehr").GetBoolean());
        Assert.Equal(JsonValueKind.Null, antwort.GetProperty("vor").ValueKind);
    }

    [Fact]
    public async Task Relevanz_Seiten_ohne_Doppel_und_ohne_Luecke_letzte_Seite_hatMehr_false()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var jetzt = DateTimeOffset.UtcNow;
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            ids.Add(await BeitragAnlegenAsync(ortId, annaId, $"Beitrag Nummer {i} im Ort.", jetzt.AddHours(-48 - i)));
        }

        var seite0 = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=2&seite=0");
        var seite1 = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=2&seite=1");
        var seite2 = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=2&seite=2");

        Assert.Equal(2, Ids(seite0).Count);
        Assert.Equal(2, Ids(seite1).Count);
        Assert.Single(Ids(seite2));
        Assert.True(seite0.GetProperty("hatMehr").GetBoolean());
        Assert.True(seite1.GetProperty("hatMehr").GetBoolean());
        Assert.False(seite2.GetProperty("hatMehr").GetBoolean());
        Assert.Equal(0, seite0.GetProperty("seite").GetInt32());
        Assert.Equal(1, seite1.GetProperty("seite").GetInt32());
        Assert.Equal(2, seite2.GetProperty("seite").GetInt32());

        var alle = Ids(seite0).Concat(Ids(seite1)).Concat(Ids(seite2)).ToList();
        Assert.Equal(5, alle.Distinct().Count());
        Assert.Equal(ids.OrderBy(id => id).ToList(), alle.OrderBy(id => id).ToList());
    }

    [Fact]
    public async Task Relevanz_ungueltige_Parameter_ergeben_400()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var beitragId = await BeitragAnlegenAsync(ortId, annaId, "Ein Beitrag fuer die Gegenproben.", DateTimeOffset.UtcNow.AddHours(-48));
        var vorAm = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-48).ToString("O"));

        // vor_* zusammen mit ordnung=relevanz -> 400.
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&vor_veroeffentlicht_am={vorAm}&vor_beitrag_id={beitragId}",
            HttpStatusCode.BadRequest);

        // seite zusammen mit ordnung=neu -> 400.
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=neu&seite=0", HttpStatusCode.BadRequest);
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&seite=1", HttpStatusCode.BadRequest);

        // unbekannte ordnung -> 400.
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=zufall", HttpStatusCode.BadRequest);

        // seite ausserhalb 0..200 -> 400.
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&seite=201", HttpStatusCode.BadRequest);
        await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&seite=-1", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Relevanz_Ausfall_der_Rwi_Naht_ergibt_200_mit_gespeichertem_Wert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        var vonAnna = await BeitragAnlegenAsync(ortId, annaId, "Aelterer Beitrag von Anna.", jetzt.AddHours(-48));
        var vonBernd = await BeitragAnlegenAsync(ortId, berndId, "Aelterer Beitrag von Bernd.", jetzt.AddHours(-49));

        // Kein gespeicherter Wert, RWI-Ausfall: Vorgabe 0, Reihenfolge nach Zeit (Anna neuer).
        app.Verhaeltnisse.Antwort = _ => new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);
        var antwort = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=20");
        Assert.Equal(new[] { vonAnna, vonBernd }, Ids(antwort));
        Assert.NotEmpty(app.Verhaeltnisse.Abrufe);

        await using var pruef = new NpgsqlConnection(ConnectionString());
        await pruef.OpenAsync();
        var zeilen = await pruef.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM konto_verbundenheit WHERE konto_id IN (@A, @B);",
            new { A = annaId, B = berndId });
        Assert.Equal(0, zeilen);
    }

    [Fact]
    public async Task Relevanz_Spiegel_wird_geschrieben_und_beim_zweiten_Abruf_ueberschrieben()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        await BeitragAnlegenAsync(ortId, annaId, "Ein Beitrag fuer den Spiegel.", DateTimeOffset.UtcNow.AddHours(-48));

        var kennung = KnotenKennung.Konto(annaId);
        app.Verhaeltnisse.Antwort = k => k == kennung
            ? new RwiKnotenStand(RwiKnotenStandArt.Gefunden, 7)
            : new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);

        await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=20");

        await using var pruef = new NpgsqlConnection(ConnectionString());
        await pruef.OpenAsync();
        var wert = await pruef.ExecuteScalarAsync<int>(
            "SELECT verbindungen FROM konto_verbundenheit WHERE konto_id = @Id;", new { Id = annaId });
        Assert.Equal(7, wert);

        // Zweiter Abruf mit neuem Wert: Upsert, keine zweite Zeile.
        app.Verhaeltnisse.Antwort = k => k == kennung
            ? new RwiKnotenStand(RwiKnotenStandArt.Gefunden, 9)
            : new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0);
        await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=20");

        var wert2 = await pruef.ExecuteScalarAsync<int>(
            "SELECT verbindungen FROM konto_verbundenheit WHERE konto_id = @Id;", new { Id = annaId });
        var anzahl = await pruef.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM konto_verbundenheit WHERE konto_id = @Id;", new { Id = annaId });
        Assert.Equal(9, wert2);
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task Relevanz_Ausblendung_und_Sperre_gelten_auch_hier()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var jetzt = DateTimeOffset.UtcNow;
        var ausgeblendet = await BeitragAnlegenAsync(ortId, annaId, "Wird moderativ ausgeblendet.", jetzt.AddHours(-48));
        var gesperrt = await BeitragAnlegenAsync(ortId, berndId, "Verfasser wird von Anna blockiert.", jetzt.AddHours(-48));
        var sichtbar = await BeitragAnlegenAsync(ortId, annaId, "Bleibt sichtbar.", jetzt.AddHours(-48));

        await using (var conn = new NpgsqlConnection(ConnectionString()))
        {
            await conn.OpenAsync();
            var meldungId = await conn.ExecuteScalarAsync<Guid>(
                """
                INSERT INTO meldung (melder_konto_id, ziel_art, ziel_id, grund, zustand, erstellt_am)
                VALUES (@Melder, 'beitrag', @Ziel, 'Testmeldung', 'offen', @Jetzt)
                RETURNING meldung_id;
                """, new { Melder = annaId, Ziel = ausgeblendet, Jetzt = jetzt });
            await conn.ExecuteAsync(
                """
                INSERT INTO moderationsentscheidung (meldung_id, moderator_konto_id, entscheidung, begruendung, erstellt_am)
                VALUES (@Meldung, @Moderator, 'ausblenden', 'Testentscheidung', @Jetzt);
                """, new { Meldung = meldungId, Moderator = annaId, Jetzt = jetzt });
        }

        await new SperreRepository(Db()).AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = annaId,
            GesperrtesKontoId = berndId
        });

        var fuerAnna = await RelevanzLesenAsync(app, annaCookie, $"ort_id={ortId}&ordnung=relevanz&limit=20");
        var idsAnna = Ids(fuerAnna);
        Assert.DoesNotContain(ausgeblendet, idsAnna);
        Assert.DoesNotContain(gesperrt, idsAnna);
        Assert.Contains(sichtbar, idsAnna);

        var fuerGast = await RelevanzLesenAsync(app, null, $"ort_id={ortId}&ordnung=relevanz&limit=20");
        var idsGast = Ids(fuerGast);
        Assert.DoesNotContain(ausgeblendet, idsGast);
        Assert.Contains(gesperrt, idsGast);
        Assert.Contains(sichtbar, idsGast);
    }

    [Fact]
    public async Task Relevanz_art_und_Zeitraum_Filter_wirken_zusammen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var jetzt = DateTimeOffset.UtcNow;
        var frageAlt = await BeitragAnlegenAsync(ortId, annaId, "Alte Frage im Ort.", jetzt.AddDays(-10), "Frage");
        var frageNeu = await BeitragAnlegenAsync(ortId, annaId, "Neue Frage im Ort.", jetzt.AddHours(-48), "Frage");
        var bieteNeu = await BeitragAnlegenAsync(ortId, annaId, "Neues Biete im Ort.", jetzt.AddHours(-48), "Biete");

        var nurFrage = await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&limit=20&art=Frage");
        Assert.Equal(new[] { frageNeu, frageAlt }, Ids(nurFrage));

        var von = Uri.EscapeDataString(jetzt.AddDays(-2).ToString("O"));
        var bis = Uri.EscapeDataString(jetzt.AddDays(-1).ToString("O"));
        var imZeitraum = await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&limit=20&von={von}&bis={bis}");
        var idsZeitraum = Ids(imZeitraum);
        Assert.Contains(frageNeu, idsZeitraum);
        Assert.Contains(bieteNeu, idsZeitraum);
        Assert.DoesNotContain(frageAlt, idsZeitraum);

        var kombiniert = await RelevanzLesenAsync(app, null,
            $"ort_id={ortId}&ordnung=relevanz&limit=20&art=Frage&von={von}&bis={bis}");
        Assert.Equal(new[] { frageNeu }, Ids(kombiniert));
    }
}
