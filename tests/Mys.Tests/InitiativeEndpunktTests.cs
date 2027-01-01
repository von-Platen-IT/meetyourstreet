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

public class InitiativeEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static InitiativeEndpunktTests()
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

    private static async Task<Guid> InitiativeGruendenAsync(
        TestAnwendung app, string cookie, Guid beitragId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId }));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("initiativeId").GetGuid();
    }

    [Fact]
    public async Task GruendenNurEigenerVeroeffentlichterBeitragUndIdempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var entwurfA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a, veroeffentlicht: false);

        // Eigener, veroeffentlichter Beitrag: 201 mit initiativeId.
        var id = await InitiativeGruendenAsync(app, cookieA, beitragA, HttpStatusCode.Created);

        // Genau eine Initiative und ein Gruppenraum.
        var initiativen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative WHERE ursprung_beitrag_id = @B;", new { B = beitragA });
        Assert.Equal(1, initiativen);
        var raeume = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech WHERE initiative_id = @I;", new { I = id });
        Assert.Equal(1, raeume);

        // Zweiter Aufruf: 200 mit derselben initiativeId, keine zweite Zeile.
        var zweite = await InitiativeGruendenAsync(app, cookieA, beitragA, HttpStatusCode.OK);
        Assert.Equal(id, zweite);
        var anzahlDanach = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative WHERE ursprung_beitrag_id = @B;", new { B = beitragA });
        Assert.Equal(1, anzahlDanach);

        // Fremder Beitrag: 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieB,
            new { ursprung_beitrag_id = beitragA }));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Unveroeffentlichter eigener Beitrag: 403.
        var entwurf = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { ursprung_beitrag_id = entwurfA }));
        Assert.Equal(HttpStatusCode.Forbidden, entwurf.StatusCode);

        // Unbekannter Beitrag: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { ursprung_beitrag_id = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task BeitretenUndAustreten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var initiativeId = await InitiativeGruendenAsync(app, cookieA, beitragA);

        // Erste Mitgliedschaft: 201.
        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);

        // Zweite: 200, keine zweite aktive Zeile.
        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        var aktive = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative_mitglied WHERE initiative_id = @I AND konto_id = @K AND gueltig_bis IS NULL;",
            new { I = initiativeId, K = b });
        Assert.Equal(1, aktive);

        // Ohne bestaetigte Ortszugehoerigkeit: 403.
        var unbestaetigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieUnbestaetigt));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigt.StatusCode);

        // Unbekannte Initiative: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{Guid.NewGuid()}/mitglieder", cookieB));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Austritt: eigene Mitgliedschaft 204, Gruppenteilnahme endet.
        var austritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/initiativen/{initiativeId}/mitglieder/{b}", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, austritt.StatusCode);
        var ausgetreten = await connection.ExecuteScalarAsync<bool>(
            "SELECT ausgetreten_am IS NOT NULL FROM initiative_mitglied WHERE initiative_id = @I AND konto_id = @K AND gueltig_bis IS NULL;",
            new { I = initiativeId, K = b });
        Assert.False(ausgetreten);
        var teilnahmeAktiv = await connection.ExecuteScalarAsync<long>(
            """
            SELECT count(*) FROM gespraech_teilnehmer t
            JOIN gespraech g ON g.gespraech_id = t.gespraech_id
            WHERE g.initiative_id = @I AND t.konto_id = @K AND t.gueltig_bis IS NULL;
            """, new { I = initiativeId, K = b });
        Assert.Equal(0, teilnahmeAktiv);

        // Wiederholter Austritt: 204.
        var wiederholt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/initiativen/{initiativeId}/mitglieder/{b}", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, wiederholt.StatusCode);

        // Fremdes Konto austreten: 403.
        var fremd = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/initiativen/{initiativeId}/mitglieder/{a}", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, fremd.StatusCode);

        // Abgeschlossene Initiative: Beitritt 403/409.
        var abschliessen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieA));
        Assert.Equal(HttpStatusCode.OK, abschliessen.StatusCode);
        var beitrittAbgeschlossen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.True(
            beitrittAbgeschlossen.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict,
            $"Erwartet 403/409, war {beitrittAbgeschlossen.StatusCode}.");

        // Geschlossene Initiative: Beitritt 403/409.
        await connection.ExecuteAsync(
            "UPDATE initiative SET zustand = 'geschlossen', geschlossen_am = @Jetzt WHERE initiative_id = @I;",
            new { Jetzt = DateTimeOffset.UtcNow, I = initiativeId });
        var beitrittGeschlossen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.True(
            beitrittGeschlossen.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict,
            $"Erwartet 403/409, war {beitrittGeschlossen.StatusCode}.");
    }

    [Fact]
    public async Task AbschliessenUndWeiterfuehren()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortId, b);
        var entwurfA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a, veroeffentlicht: false);
        var initiativeId = await InitiativeGruendenAsync(app, cookieA, beitragA);

        // Nicht-Leitung abschliessen: 403.
        var nichtLeitung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, nichtLeitung.StatusCode);

        // Fremder Ergebnisbeitrag: 403.
        var fremderBeitrag = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieA,
            new { ergebnis_beitrag_id = beitragB }));
        Assert.Equal(HttpStatusCode.Forbidden, fremderBeitrag.StatusCode);

        // Unveroeffentlichter Ergebnisbeitrag: 403.
        var entwurfBeitrag = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieA,
            new { ergebnis_beitrag_id = entwurfA }));
        Assert.Equal(HttpStatusCode.Forbidden, entwurfBeitrag.StatusCode);

        // Unbekannte Initiative: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{Guid.NewGuid()}/abschliessen", cookieA));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Leitung schliesst ab: 200, zustand = abgeschlossen, bleibt in der Liste.
        var abschliessen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieA,
            new { ergebnis_beitrag_id = beitragA }));
        Assert.Equal(HttpStatusCode.OK, abschliessen.StatusCode);
        var abschlussJson = await abschliessen.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(abschlussJson))
        {
            Assert.Equal(InitiativeRegeln.ZustandAbgeschlossen,
                dokument.RootElement.GetProperty("zustand").GetString());
        }

        var zustand = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM initiative WHERE initiative_id = @I;", new { I = initiativeId });
        Assert.Equal(InitiativeRegeln.ZustandAbgeschlossen, zustand);
        var liste = await new InitiativeRepository(Db(), new GespraechRepository(Db())).ListeAktiverAsync();
        Assert.Contains(liste, i => i.InitiativeId == initiativeId);

        // Nicht-Leitung weiterfuehren: 403.
        var weiterNichtLeitung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/weiterfuehren", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, weiterNichtLeitung.StatusCode);

        // Leitung fuehrt weiter: 200, wieder aktiv, abgeschlossen_am geleert.
        var weiter = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/weiterfuehren", cookieA));
        Assert.Equal(HttpStatusCode.OK, weiter.StatusCode);
        var weiterJson = await weiter.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(weiterJson))
        {
            Assert.Equal(InitiativeRegeln.ZustandAktiv,
                dokument.RootElement.GetProperty("zustand").GetString());
        }

        var zustandDanach = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM initiative WHERE initiative_id = @I;", new { I = initiativeId });
        Assert.Equal(InitiativeRegeln.ZustandAktiv, zustandDanach);
        var abgeschlossenAm = await connection.ExecuteScalarAsync<DateTimeOffset?>(
            "SELECT abgeschlossen_am FROM initiative WHERE initiative_id = @I;", new { I = initiativeId });
        Assert.Null(abgeschlossenAm);

        // Aus aktiv weiterfuehren: 409.
        var ausAktiv = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/weiterfuehren", cookieA));
        Assert.Equal(HttpStatusCode.Conflict, ausAktiv.StatusCode);
    }

    [Fact]
    public async Task OhneSitzung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await using var app = new TestAnwendung(ConnectionString());
        var id = Guid.NewGuid();

        var gruenden = await app.Client.PostAsJsonAsync(
            $"{Basis}/initiativen", new { ursprung_beitrag_id = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Unauthorized, gruenden.StatusCode);

        var beitreten = await app.Client.PostAsync(
            $"{Basis}/initiativen/{id}/mitglieder", null);
        Assert.Equal(HttpStatusCode.Unauthorized, beitreten.StatusCode);

        var austreten = await app.Client.DeleteAsync(
            $"{Basis}/initiativen/{id}/mitglieder/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, austreten.StatusCode);

        var abschliessen = await app.Client.PostAsync(
            $"{Basis}/initiativen/{id}/abschliessen", null);
        Assert.Equal(HttpStatusCode.Unauthorized, abschliessen.StatusCode);

        var weiter = await app.Client.PostAsync(
            $"{Basis}/initiativen/{id}/weiterfuehren", null);
        Assert.Equal(HttpStatusCode.Unauthorized, weiter.StatusCode);
    }

    [Fact]
    public async Task BeitragTraegtInitiativeKennungUndMitgliedschaft()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var gewoehnlich = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var initiativeId = await InitiativeGruendenAsync(app, cookieA, beitragA);

        // Ursprungsbeitrag traegt initiative_id und initiative_titel; Gast: initiative_mitglied false.
        var gastAntwort = await app.Client.GetAsync($"{Basis}/beitraege/{beitragA}");
        Assert.Equal(HttpStatusCode.OK, gastAntwort.StatusCode);
        using (var dokument = JsonDocument.Parse(await gastAntwort.Content.ReadAsStringAsync()))
        {
            var kopf = dokument.RootElement.GetProperty("beitrag");
            Assert.Equal(initiativeId, kopf.GetProperty("initiative_id").GetGuid());
            Assert.False(string.IsNullOrWhiteSpace(kopf.GetProperty("initiative_titel").GetString()));
            Assert.False(kopf.GetProperty("initiative_mitglied").GetBoolean());
            Assert.False(kopf.TryGetProperty("konto_id", out _));
        }

        // Gewoehnlicher Aushang: beide Felder leer.
        var gewoehnlichAntwort = await app.Client.GetAsync($"{Basis}/beitraege/{gewoehnlich}");
        Assert.Equal(HttpStatusCode.OK, gewoehnlichAntwort.StatusCode);
        using (var dokument = JsonDocument.Parse(await gewoehnlichAntwort.Content.ReadAsStringAsync()))
        {
            var kopf = dokument.RootElement.GetProperty("beitrag");
            Assert.Equal(JsonValueKind.Null, kopf.GetProperty("initiative_id").ValueKind);
            Assert.Equal(JsonValueKind.Null, kopf.GetProperty("initiative_titel").ValueKind);
            Assert.False(kopf.GetProperty("initiative_mitglied").GetBoolean());
        }

        // Angemeldetes Nicht-Mitglied: false; nach Beitritt neu gelesen: true.
        var vorBeitritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}", cookieB));
        Assert.Equal(HttpStatusCode.OK, vorBeitritt.StatusCode);
        using (var dokument = JsonDocument.Parse(await vorBeitritt.Content.ReadAsStringAsync()))
        {
            Assert.False(dokument.RootElement.GetProperty("beitrag").GetProperty("initiative_mitglied").GetBoolean());
        }

        var beitritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.Equal(HttpStatusCode.Created, beitritt.StatusCode);

        var nachBeitritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}", cookieB));
        Assert.Equal(HttpStatusCode.OK, nachBeitritt.StatusCode);
        using (var dokument = JsonDocument.Parse(await nachBeitritt.Content.ReadAsStringAsync()))
        {
            Assert.True(dokument.RootElement.GetProperty("beitrag").GetProperty("initiative_mitglied").GetBoolean());
        }

        // Nach Austritt: wieder false.
        var austritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/initiativen/{initiativeId}/mitglieder/{b}", cookieB));
        Assert.Equal(HttpStatusCode.NoContent, austritt.StatusCode);

        var nachAustritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege/{beitragA}", cookieB));
        Assert.Equal(HttpStatusCode.OK, nachAustritt.StatusCode);
        using (var dokument = JsonDocument.Parse(await nachAustritt.Content.ReadAsStringAsync()))
        {
            Assert.False(dokument.RootElement.GetProperty("beitrag").GetProperty("initiative_mitglied").GetBoolean());
        }
    }

    [Fact]
    public async Task GruendenMitTitelZielUndVorschlag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");

        async Task<Guid> BeitragAnlegenAsync(string text)
        {
            return await new BeitragRepository(Db()).SichernAsync(new BeitragEintrag
            {
                VerfasserKontoId = a,
                OrtId = ortId,
                Art = "Nachricht",
                Text = text,
                IdempotenzSchluessel = Guid.NewGuid().ToString(),
                Zustand = BeitragRegeln.ZustandVeroeffentlicht,
                VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
                VeroeffentlichtAm = DateTimeOffset.UtcNow
            });
        }

        async Task<(string? Titel, string? Ziel)> FelderAsync(Guid initiativeId)
        {
            var titel = await connection.ExecuteScalarAsync<string?>(
                "SELECT titel FROM initiative WHERE initiative_id = @I;", new { I = initiativeId });
            var ziel = await connection.ExecuteScalarAsync<string?>(
                "SELECT ziel FROM initiative WHERE initiative_id = @I;", new { I = initiativeId });
            return (titel, ziel);
        }

        // Leeres titel und leeres ziel: Dienst setzt fuer beide die erste Zeile (hoechstens 120 Zeichen).
        var beitragId = await BeitragAnlegenAsync("Erste Zeile des Aushangs\nZweite Zeile");
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { ursprung_beitrag_id = beitragId, titel = "", ziel = "" }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        Guid initiativeId;
        using (var dokument = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync()))
        {
            initiativeId = dokument.RootElement.GetProperty("initiativeId").GetGuid();
        }
        var (titel, ziel) = await FelderAsync(initiativeId);
        Assert.Equal("Erste Zeile des Aushangs", titel);
        Assert.Equal("Erste Zeile des Aushangs", ziel);

        // Ein gefuelltes Feld bleibt unveraendert, das leere bekommt den Vorschlag.
        var beitrag2 = await BeitragAnlegenAsync("Zweiter Aushang");
        var antwort2 = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { ursprung_beitrag_id = beitrag2, titel = "Mein Titel", ziel = "" }));
        Assert.Equal(HttpStatusCode.Created, antwort2.StatusCode);
        Guid initiativeId2;
        using (var dokument = JsonDocument.Parse(await antwort2.Content.ReadAsStringAsync()))
        {
            initiativeId2 = dokument.RootElement.GetProperty("initiativeId").GetGuid();
        }
        var (titel2, ziel2) = await FelderAsync(initiativeId2);
        Assert.Equal("Mein Titel", titel2);
        Assert.Equal("Zweiter Aushang", ziel2);

        // Leerer Aushangtext (nur Leerzeichen) und leere Felder: 403 (Titel/Ziel ungueltig).
        var leer = await BeitragAnlegenAsync(new string(' ', 10));
        var antwort3 = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { ursprung_beitrag_id = leer, titel = "", ziel = "" }));
        Assert.Equal(HttpStatusCode.Forbidden, antwort3.StatusCode);

        // Ohne ursprung_beitrag_id: 400.
        var ohne = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookieA,
            new { titel = "Titel", ziel = "Ziel" }));
        Assert.Equal(HttpStatusCode.BadRequest, ohne.StatusCode);
    }

    [Fact]
    public async Task InitiativeLesenOeffentlichMitMitgliedUndLeitung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");

        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var initiativeId = await InitiativeGruendenAsync(app, cookieA, beitragA);

        // Gast liest ohne Sitzung: 200 mit Titel, Ziel, Zustand, Ursprung; mitglied/leitung false.
        var gast = await app.Client.GetAsync($"{Basis}/initiativen/{initiativeId}");
        Assert.Equal(HttpStatusCode.OK, gast.StatusCode);
        using (var dokument = JsonDocument.Parse(await gast.Content.ReadAsStringAsync()))
        {
            var wurzel = dokument.RootElement;
            Assert.Equal(initiativeId, wurzel.GetProperty("initiative_id").GetGuid());
            Assert.False(string.IsNullOrWhiteSpace(wurzel.GetProperty("titel").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(wurzel.GetProperty("ziel").GetString()));
            Assert.Equal(InitiativeRegeln.ZustandAktiv, wurzel.GetProperty("zustand").GetString());
            Assert.Equal(beitragA, wurzel.GetProperty("ursprung_beitrag_id").GetGuid());
            Assert.Equal(JsonValueKind.Null, wurzel.GetProperty("ergebnis_beitrag_id").ValueKind);
            Assert.False(wurzel.GetProperty("mitglied").GetBoolean());
            Assert.False(wurzel.GetProperty("leitung").GetBoolean());
            Assert.False(wurzel.TryGetProperty("konto_id", out _));
            Assert.False(wurzel.TryGetProperty("mitglieder", out _));
            Assert.False(wurzel.TryGetProperty("mitgliederzahl", out _));
        }

        // Unbekannte Kennung: 404.
        var unbekannt = await app.Client.GetAsync($"{Basis}/initiativen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Leitung liest: mitglied true, leitung true.
        var leitung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/initiativen/{initiativeId}", cookieA));
        Assert.Equal(HttpStatusCode.OK, leitung.StatusCode);
        using (var dokument = JsonDocument.Parse(await leitung.Content.ReadAsStringAsync()))
        {
            Assert.True(dokument.RootElement.GetProperty("mitglied").GetBoolean());
            Assert.True(dokument.RootElement.GetProperty("leitung").GetBoolean());
        }

        // Nachbar tritt bei und liest: mitglied true, leitung false.
        var beitritt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.Equal(HttpStatusCode.Created, beitritt.StatusCode);
        var mitglied = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/initiativen/{initiativeId}", cookieB));
        Assert.Equal(HttpStatusCode.OK, mitglied.StatusCode);
        using (var dokument = JsonDocument.Parse(await mitglied.Content.ReadAsStringAsync()))
        {
            Assert.True(dokument.RootElement.GetProperty("mitglied").GetBoolean());
            Assert.False(dokument.RootElement.GetProperty("leitung").GetBoolean());
        }

        // Abgeschlossene Initiative bleibt lesbar (M37).
        var abschliessen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/abschliessen", cookieA));
        Assert.Equal(HttpStatusCode.OK, abschliessen.StatusCode);
        var abgeschlossen = await app.Client.GetAsync($"{Basis}/initiativen/{initiativeId}");
        Assert.Equal(HttpStatusCode.OK, abgeschlossen.StatusCode);
        using (var dokument = JsonDocument.Parse(await abgeschlossen.Content.ReadAsStringAsync()))
        {
            Assert.Equal(InitiativeRegeln.ZustandAbgeschlossen, dokument.RootElement.GetProperty("zustand").GetString());
        }

        // Geschlossene Initiative bleibt lesbar, nimmt aber keinen Beitritt mehr an.
        await connection.ExecuteAsync(
            "UPDATE initiative SET zustand = 'geschlossen', geschlossen_am = @Jetzt WHERE initiative_id = @I;",
            new { Jetzt = DateTimeOffset.UtcNow, I = initiativeId });
        var geschlossen = await app.Client.GetAsync($"{Basis}/initiativen/{initiativeId}");
        Assert.Equal(HttpStatusCode.OK, geschlossen.StatusCode);
        using (var dokument = JsonDocument.Parse(await geschlossen.Content.ReadAsStringAsync()))
        {
            Assert.Equal(InitiativeRegeln.ZustandGeschlossen, dokument.RootElement.GetProperty("zustand").GetString());
        }

        var beitrittGeschlossen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookieB));
        Assert.True(
            beitrittGeschlossen.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict,
            $"Erwartet 403/409, war {beitrittGeschlossen.StatusCode}.");
    }

    [Fact]
    public void KeinRwiZugriffInInitiativeEndpunkten()
    {
        var felder = typeof(InitiativeEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
    }
}
