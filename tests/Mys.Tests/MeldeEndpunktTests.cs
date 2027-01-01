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

public class MeldeEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static MeldeEndpunktTests()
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

    private static async Task<Guid> KontoAnlegenAsync(Guid ortId, string email, bool bestaetigt = true)
    {
        var repository = new KontoRepository(Db());
        return await repository.AnlegenAsync(new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = email,
            Anzeigename = "Anna",
            PasswortHash = PasswortHasher.Hashe(GueltigesPasswort),
            SicherheitsStempel = "stempel-1",
            OrtId = ortId,
            OrtszugehoerigkeitStatus = bestaetigt
                ? KontoRegeln.OrtszugehoerigkeitBestaetigt
                : KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(
        Guid ortId, Guid kontoId, DateTimeOffset? am = null)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = am ?? DateTimeOffset.UtcNow
        });
    }

    private static async Task ModeratorRolleAnlegenAsync(Guid kontoId)
    {
        var repository = new RolleRepository(Db());
        Guid rolleId;
        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var vorhanden = await connection.ExecuteScalarAsync<Guid?>(
                "SELECT rolle_id FROM rolle WHERE name = @Name;",
                new { Name = ModerationsRegeln.RolleModerator });
            rolleId = vorhanden ?? await repository.AnlegenAsync(ModerationsRegeln.RolleModerator, "Moderation");
        }

        await repository.ZuordnenAsync(kontoId, rolleId);
    }

    private static SichtbarkeitsAblaeufe Sichtbarkeit()
    {
        var db = Db();
        return new SichtbarkeitsAblaeufe(new BeitragRepository(db), new SperreRepository(db));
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

    [Fact]
    public async Task BlockierenBlendetNurFuerBlockierendePersonAus()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var nachbar = await KontoAnlegenAsync(ortId, "c@example.de");
        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortId, b);

        var sperren = new SperreAblaeufe(new SperreRepository(Db()));
        var gesperrt = await sperren.SperrenAsync(a, b);
        Assert.Equal(SperreAblaufStatus.Erfolg, gesperrt.Status);

        var sicht = Sichtbarkeit();
        var fuerA = await sicht.PinnwandAsync(ortId, a, null, null, 10);
        Assert.DoesNotContain(fuerA, x => x.BeitragId == beitragB);

        var fuerNachbar = await sicht.PinnwandAsync(ortId, nachbar, null, null, 10);
        Assert.Contains(fuerNachbar, x => x.BeitragId == beitragB);

        var fuerGast = await sicht.PinnwandAsync(ortId, null, null, null, 10);
        Assert.Contains(fuerGast, x => x.BeitragId == beitragB);
    }

    [Fact]
    public async Task ModerativAusblendenWirktFuerAlle()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        var melder = await KontoAnlegenAsync(ortId, "melder@example.de");
        var verfasser = await KontoAnlegenAsync(ortId, "verfasser@example.de");
        var moderator = await KontoAnlegenAsync(ortId, "moderator@example.de");
        await ModeratorRolleAnlegenAsync(moderator);
        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);

        var meldungAblaeufe = new MeldungAblaeufe(new MeldungRepository(Db()));
        var gemeldet = await meldungAblaeufe.MeldenAsync(
            melder, MeldeRegeln.ZielArtBeitrag, beitrag, "Beleidigend");
        Assert.Equal(MeldungAblaufStatus.Erfolg, gemeldet.Status);

        var db = Db();
        var moderationsAblaeufe = new ModerationsAblaeufe(
            new MeldungRepository(db),
            new ModerationsRepository(db),
            new RolleRepository(db),
            new KontoAblaeufe(
                new KontoRepository(db),
                new SitzungRepository(db),
                new BestaetigungRepository(db),
                new KeinVersandNaht()));
        var entschieden = await moderationsAblaeufe.EntscheidenAsync(
            gemeldet.MeldungId!.Value, moderator, ModerationsRegeln.EntscheidungAusblenden, "Bestaetigt");
        Assert.Equal(ModerationsAblaufStatus.Erfolg, entschieden.Status);

        var sicht = Sichtbarkeit();
        Assert.Empty(await sicht.PinnwandAsync(ortId, melder, null, null, 10));
        Assert.Empty(await sicht.PinnwandAsync(ortId, verfasser, null, null, 10));
        Assert.Empty(await sicht.PinnwandAsync(ortId, null, null, null, 10));
    }

    [Fact]
    public async Task UnbelegteUndNichtBlockierteBleibenSichtbar()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var c = await KontoAnlegenAsync(ortId, "c@example.de");
        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortId, b);
        var beitragC = await VeroeffentlichtenBeitragAnlegenAsync(ortId, c);

        var sperren = new SperreAblaeufe(new SperreRepository(Db()));
        await sperren.SperrenAsync(a, b);

        var sicht = Sichtbarkeit();
        var fuerA = await sicht.PinnwandAsync(ortId, a, null, null, 10);
        Assert.DoesNotContain(fuerA, x => x.BeitragId == beitragB);
        Assert.Contains(fuerA, x => x.BeitragId == beitragC);

        var fuerGast = await sicht.PinnwandAsync(ortId, null, null, null, 10);
        Assert.Contains(fuerGast, x => x.BeitragId == beitragB);
        Assert.Contains(fuerGast, x => x.BeitragId == beitragC);
    }

    [Fact]
    public async Task MeldenUndSperrenNurMitSitzungUndBestaetigterOrtszugehoerigkeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        // Ohne Sitzung: 401.
        var ohneSitzungMelden = await app.Client.PostAsJsonAsync($"{Basis}/meldungen",
            new { zielArt = "beitrag", zielId = Guid.NewGuid(), grund = "Test" });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzungMelden.StatusCode);
        var ohneSitzungSperren = await app.Client.PostAsJsonAsync($"{Basis}/sperren",
            new { blockiertesKontoId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzungSperren.StatusCode);

        // Unbestaetigte Ortszugehoerigkeit: 403.
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);
        var unbestaetigtMelden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/meldungen", cookieUnbestaetigt,
            new { zielArt = "beitrag", zielId = Guid.NewGuid(), grund = "Test" }));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigtMelden.StatusCode);
        var unbestaetigtSperren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieUnbestaetigt,
            new { blockiertesKontoId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigtSperren.StatusCode);

        // Bestaetigt: 201.
        var (kontoId, cookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bestaetigt@example.de");
        var ziel = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoId);
        var melden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/meldungen", cookie,
            new { zielArt = "beitrag", zielId = ziel, grund = "Test" }));
        Assert.Equal(HttpStatusCode.Created, melden.StatusCode);

        var anderer = await KontoAnlegenAsync(ortId, "anderer@example.de");
        var sperren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookie,
            new { blockiertesKontoId = anderer }));
        Assert.Equal(HttpStatusCode.Created, sperren.StatusCode);
    }

    [Fact]
    public async Task AufhebenNurDurchSperrendePerson()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var sperren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieA,
            new { blockiertesKontoId = b }));
        Assert.Equal(HttpStatusCode.Created, sperren.StatusCode);
        var json = await sperren.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var sperreId = dokument.RootElement.GetProperty("sperreId").GetGuid();

        // B darf die Sperre nicht aufheben.
        var durchB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sperren/{sperreId}", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, durchB.StatusCode);

        // A darf aufheben.
        var durchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sperren/{sperreId}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, durchA.StatusCode);
    }

    [Fact]
    public async Task MeldeeingangAnsehenEntscheidenNurFuerModerator()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (melder, cookieMelder) = await RegistriereUndMeldeAnAsync(app, ortId, "melder@example.de");
        var (moderator, cookieModerator) = await RegistriereUndMeldeAnAsync(app, ortId, "moderator@example.de");
        await ModeratorRolleAnlegenAsync(moderator);

        var verfasser = await KontoAnlegenAsync(ortId, "verfasser@example.de");
        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, verfasser);
        var meldungAblaeufe = new MeldungAblaeufe(new MeldungRepository(Db()));
        var gemeldet = await meldungAblaeufe.MeldenAsync(
            melder, MeldeRegeln.ZielArtBeitrag, beitrag, "Geheimer Grund");
        var meldungId = gemeldet.MeldungId!.Value;

        // Nicht-Moderator: 403, ohne Meldung oder meldende Person preiszugeben.
        var listeVerboten = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen", cookieMelder));
        Assert.Equal(HttpStatusCode.Forbidden, listeVerboten.StatusCode);
        var listeText = await listeVerboten.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Geheimer Grund", listeText);
        Assert.DoesNotContain(melder.ToString(), listeText);

        var ansehenVerboten = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen/{meldungId}", cookieMelder));
        Assert.Equal(HttpStatusCode.Forbidden, ansehenVerboten.StatusCode);
        var ansehenText = await ansehenVerboten.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Geheimer Grund", ansehenText);
        Assert.DoesNotContain(melder.ToString(), ansehenText);

        var entscheidenVerboten = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/meldungen/{meldungId}/entscheidung", cookieMelder,
            new { entscheidung = "keine_massnahme", begruendung = "Nichts" }));
        Assert.Equal(HttpStatusCode.Forbidden, entscheidenVerboten.StatusCode);

        // Moderator: 200.
        var liste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen", cookieModerator));
        Assert.Equal(HttpStatusCode.OK, liste.StatusCode);
        var listeJson = await liste.Content.ReadAsStringAsync();
        Assert.Contains("Geheimer Grund", listeJson);

        var ansehen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen/{meldungId}", cookieModerator));
        Assert.Equal(HttpStatusCode.OK, ansehen.StatusCode);

        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/meldungen/{Guid.NewGuid()}", cookieModerator));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        var entscheiden = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/meldungen/{meldungId}/entscheidung", cookieModerator,
            new { entscheidung = "keine_massnahme", begruendung = "Kein Verstoss" }));
        Assert.Equal(HttpStatusCode.OK, entscheiden.StatusCode);
    }

    [Fact]
    public async Task EigeneSperrenListetNurEigeneUndLaesstSichAufheben()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de");
        var (c, _) = await RegistriereUndMeldeAnAsync(app, ortId, "carla@example.de");

        // Ohne Sitzung: 401.
        var ohne = await app.Client.GetAsync($"{Basis}/sperren");
        Assert.Equal(HttpStatusCode.Unauthorized, ohne.StatusCode);

        // A sperrt B und C, B sperrt C.
        var sperreAB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieA, new { blockiertesKontoId = b }));
        Assert.Equal(HttpStatusCode.Created, sperreAB.StatusCode);
        var sperreAC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieA, new { blockiertesKontoId = c }));
        Assert.Equal(HttpStatusCode.Created, sperreAC.StatusCode);
        var sperreBC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieB, new { blockiertesKontoId = c }));
        Assert.Equal(HttpStatusCode.Created, sperreBC.StatusCode);

        var liste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/sperren", cookieA));
        Assert.Equal(HttpStatusCode.OK, liste.StatusCode);
        var json = await liste.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        Assert.Equal(2, dokument.RootElement.GetArrayLength());
        Assert.DoesNotContain("kontoId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(b.ToString(), json);
        Assert.DoesNotContain(c.ToString(), json);
        var ersteId = dokument.RootElement[0].GetProperty("sperreId").GetGuid();
        Assert.True(dokument.RootElement[0].TryGetProperty("anzeigename", out _));
        Assert.True(dokument.RootElement[0].TryGetProperty("erstelltAm", out _));

        // Aufheben der gelisteten Sperre: 204, danach ist die Liste leer.
        var aufgehoben = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/sperren/{ersteId}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, aufgehoben.StatusCode);
        var danach = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/sperren", cookieA));
        var danachJson = await danach.Content.ReadAsStringAsync();
        using var danachDokument = JsonDocument.Parse(danachJson);
        Assert.Equal(1, danachDokument.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task EigeneSperrenOhneBestaetigteOrtszugehoerigkeitBleibt200()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookie) = await RegistriereUndMeldeAnAsync(
            app, ortId, "neu@example.de", bestaetigt: false);

        var liste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/sperren", cookie));
        Assert.Equal(HttpStatusCode.OK, liste.StatusCode);
    }

    [Fact]
    public void KeinRwiZugriffInMeldeEndpunktenUndSichtbarkeit()
    {
        foreach (var typ in new[] { typeof(MeldeEndpunkte), typeof(SichtbarkeitsAblaeufe) })
        {
            var felder = typ.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
        }
    }
}
