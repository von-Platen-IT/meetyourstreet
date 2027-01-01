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

public class KontaktEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static KontaktEndpunktTests()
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

    private static async Task<Guid> KontaktanfrageStellenAsync(
        TestAnwendung app, string cookie, Guid anKontoId, Guid? bezugBeitragId = null)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookie,
            new { anKontoId, bezugBeitragId }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("kontaktanfrageId").GetGuid();
    }

    private static async Task<Guid> GespraechStartenAsync(
        TestAnwendung app, string cookieA, string cookieB, Guid a, Guid b, Guid? bezugBeitragId = null)
    {
        var anfrageId = await KontaktanfrageStellenAsync(app, cookieA, b, bezugBeitragId);
        var angenommen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, angenommen.StatusCode);
        var json = await angenommen.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("gespraechId").GetGuid();
    }

    private static async Task<Guid> NachrichtSendenAsync(
        TestAnwendung app, string cookie, Guid gespraechId, string text, string schluessel)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookie,
            new { text, idempotenz_schluessel = schluessel }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("nachrichtId").GetGuid();
    }

    [Fact]
    public async Task KontaktanfrageNurMitSitzungUndBestaetigterOrtszugehoerigkeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());

        // Ohne Sitzung: 401.
        var ohneSitzung = await app.Client.PostAsJsonAsync($"{Basis}/kontaktanfragen",
            new { anKontoId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Unauthorized, ohneSitzung.StatusCode);

        // Unbestaetigte Ortszugehoerigkeit: 403.
        var (_, cookieUnbestaetigt) = await RegistriereUndMeldeAnAsync(
            app, ortId, "unbestaetigt@example.de", bestaetigt: false);
        var unbestaetigt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieUnbestaetigt,
            new { anKontoId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.Forbidden, unbestaetigt.StatusCode);

        // Bestaetigt: 201; doppelte Betoetigung erzeugt keine zweite offene Anfrage.
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);

        var erste = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { anKontoId = b, bezugBeitragId = beitrag }));
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        var ersteJson = await erste.Content.ReadAsStringAsync();
        using var ersteDok = JsonDocument.Parse(ersteJson);
        var ersteId = ersteDok.RootElement.GetProperty("kontaktanfrageId").GetGuid();

        var zweite = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { anKontoId = b, bezugBeitragId = beitrag }));
        Assert.Equal(HttpStatusCode.Created, zweite.StatusCode);
        var zweiteJson = await zweite.Content.ReadAsStringAsync();
        using var zweiteDok = JsonDocument.Parse(zweiteJson);
        Assert.Equal(ersteId, zweiteDok.RootElement.GetProperty("kontaktanfrageId").GetGuid());

        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM kontaktanfrage WHERE von_konto_id = @A AND an_konto_id = @B AND zustand = 'offen';",
            new { A = a, B = b });
        Assert.Equal(1, anzahl);

        // Aktive Sperre verhindert die Anfrage.
        var (c, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");
        var sperren = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/sperren", cookieC,
            new { blockiertesKontoId = a }));
        Assert.Equal(HttpStatusCode.Created, sperren.StatusCode);

        var gesperrt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { anKontoId = c }));
        Assert.Equal(HttpStatusCode.Forbidden, gesperrt.StatusCode);
    }

    [Fact]
    public async Task AnnehmenAblehnenZurueckziehenNurBerechtigte()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var anfrageId = await KontaktanfrageStellenAsync(app, cookieA, b);

        // Annehmen nur der Empfaenger.
        var annehmenDurchC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieC));
        Assert.Equal(HttpStatusCode.Forbidden, annehmenDurchC.StatusCode);
        var annehmenDurchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieA));
        Assert.Equal(HttpStatusCode.Forbidden, annehmenDurchA.StatusCode);
        var annehmenDurchB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, annehmenDurchB.StatusCode);

        // Ablehnen nur der Empfaenger; Zurueckziehen nur der Absender.
        var anfrage2 = await KontaktanfrageStellenAsync(app, cookieA, b);
        var ablehnenDurchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrage2}/ablehnen", cookieA));
        Assert.Equal(HttpStatusCode.Forbidden, ablehnenDurchA.StatusCode);
        var zurueckDurchB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrage2}/zurueckziehen", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, zurueckDurchB.StatusCode);
        var zurueckDurchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrage2}/zurueckziehen", cookieA));
        Assert.Equal(HttpStatusCode.OK, zurueckDurchA.StatusCode);

        // Unbekannte Kennung: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{Guid.NewGuid()}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task NachrichtSendenBearbeitenLoeschenNurTeilnehmer()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, a, b);

        // Senden nur als aktiver Teilnehmer.
        var n1 = await NachrichtSendenAsync(app, cookieA, gespraechId, "Erste Nachricht", "s-1");
        var n2 = await NachrichtSendenAsync(app, cookieB, gespraechId, "Zweite Nachricht", "s-2");
        var durchC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieC,
            new { text = "Ich bin dabei!", idempotenz_schluessel = "s-3" }));
        Assert.Equal(HttpStatusCode.Forbidden, durchC.StatusCode);

        // Lesen nur als aktiver Teilnehmer; ein bekannter Verweis oeffnet kein fremdes Gespraech.
        var lesenC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieC));
        Assert.Equal(HttpStatusCode.Forbidden, lesenC.StatusCode);
        var lesenCText = await lesenC.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Erste Nachricht", lesenCText);

        // Bearbeiten nur der Absender.
        var bearbeitenDurchB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/nachrichten/{n1}", cookieB,
            new { text = "Fremd geaendert" }));
        Assert.Equal(HttpStatusCode.Forbidden, bearbeitenDurchB.StatusCode);
        var bearbeitenDurchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Patch, $"{Basis}/nachrichten/{n1}", cookieA,
            new { text = "Erste Nachricht geaendert" }));
        Assert.Equal(HttpStatusCode.OK, bearbeitenDurchA.StatusCode);

        // Loeschen nur der Absender; geloescht bleibt als Platzhalter in der Sequenz.
        var loeschenDurchB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/nachrichten/{n1}", cookieB));
        Assert.Equal(HttpStatusCode.Forbidden, loeschenDurchB.StatusCode);
        var loeschenDurchA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/nachrichten/{n1}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, loeschenDurchA.StatusCode);
        var loeschenWiederholt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Delete, $"{Basis}/nachrichten/{n1}", cookieA));
        Assert.Equal(HttpStatusCode.NoContent, loeschenWiederholt.StatusCode);

        var verlauf = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieB));
        Assert.Equal(HttpStatusCode.OK, verlauf.StatusCode);
        var verlaufJson = await verlauf.Content.ReadAsStringAsync();
        using var verlaufDok = JsonDocument.Parse(verlaufJson);
        var liste = verlaufDok.RootElement;
        Assert.Equal(2, liste.GetArrayLength());
        var geloescht = liste.EnumerateArray().Single(e => e.GetProperty("nachrichtId").GetGuid() == n1);
        Assert.Equal(1, geloescht.GetProperty("sequenz").GetInt32());
        Assert.Equal(PrivatRegeln.NachrichtGeloescht, geloescht.GetProperty("zustand").GetString());
        Assert.Equal(JsonValueKind.Null, geloescht.GetProperty("text").ValueKind);
        var sichtbar = liste.EnumerateArray().Single(e => e.GetProperty("nachrichtId").GetGuid() == n2);
        Assert.Equal(2, sichtbar.GetProperty("sequenz").GetInt32());
        Assert.Equal("Zweite Nachricht", sichtbar.GetProperty("text").GetString());

        // Unbekanntes Gespraech: 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{Guid.NewGuid()}/nachrichten", cookieA));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task EigeneKontaktanfragenUndGespraecheNurEigene()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "c@example.de");

        var anfrageId = await KontaktanfrageStellenAsync(app, cookieA, b);

        // Kontaktanfragen: A und B sehen sie, C nicht.
        var anfragenA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/kontaktanfragen", cookieA));
        Assert.Equal(HttpStatusCode.OK, anfragenA.StatusCode);
        Assert.Contains(anfrageId.ToString(), await anfragenA.Content.ReadAsStringAsync());

        var anfragenB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/kontaktanfragen", cookieB));
        Assert.Equal(HttpStatusCode.OK, anfragenB.StatusCode);
        Assert.Contains(anfrageId.ToString(), await anfragenB.Content.ReadAsStringAsync());

        var anfragenC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/kontaktanfragen", cookieC));
        Assert.Equal(HttpStatusCode.OK, anfragenC.StatusCode);
        Assert.DoesNotContain(anfrageId.ToString(), await anfragenC.Content.ReadAsStringAsync());

        // Gespraech entsteht; A und B sehen es, C nicht.
        var angenommen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, angenommen.StatusCode);
        var angenommenJson = await angenommen.Content.ReadAsStringAsync();
        using var angenommenDok = JsonDocument.Parse(angenommenJson);
        var gespraechId = angenommenDok.RootElement.GetProperty("gespraechId").GetGuid();

        await NachrichtSendenAsync(app, cookieA, gespraechId, "Hallo Bernd!", "s-1");

        var gespraecheA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookieA));
        Assert.Equal(HttpStatusCode.OK, gespraecheA.StatusCode);
        var gespraecheAJson = await gespraecheA.Content.ReadAsStringAsync();
        Assert.Contains(gespraechId.ToString(), gespraecheAJson);
        Assert.Contains("\"letzteSequenz\":1", gespraecheAJson);

        var gespraecheC = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookieC));
        Assert.Equal(HttpStatusCode.OK, gespraecheC.StatusCode);
        Assert.DoesNotContain(gespraechId.ToString(), await gespraecheC.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AusblendenWirktAufPrivateNachrichten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var (moderator, _) = await RegistriereUndMeldeAnAsync(app, ortId, "moderator@example.de");
        await ModeratorRolleAnlegenAsync(moderator);

        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, a, b);
        var gemeldet = await NachrichtSendenAsync(app, cookieA, gespraechId, "Geheimer Text", "s-1");
        var bleibt = await NachrichtSendenAsync(app, cookieB, gespraechId, "Sichtbarer Text", "s-2");

        // Gegenprobe vor der Entscheidung: der Text ist sichtbar.
        var vorher = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieB));
        Assert.Equal(HttpStatusCode.OK, vorher.StatusCode);
        Assert.Contains("Geheimer Text", await vorher.Content.ReadAsStringAsync());

        // Meldung und Entscheidung ausblenden.
        var meldungAblaeufe = new MeldungAblaeufe(new MeldungRepository(Db()));
        var meldung = await meldungAblaeufe.MeldenAsync(
            b, MeldeRegeln.ZielArtNachricht, gemeldet, "Beleidigend");
        Assert.Equal(MeldungAblaufStatus.Erfolg, meldung.Status);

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
            meldung.MeldungId!.Value, moderator, ModerationsRegeln.EntscheidungAusblenden, "Bestaetigt");
        Assert.Equal(ModerationsAblaufStatus.Erfolg, entschieden.Status);

        // Verlauf: Text nicht mehr, Platzhalter, Sequenz bleibt; die andere Nachricht bleibt sichtbar.
        var verlauf = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieB));
        Assert.Equal(HttpStatusCode.OK, verlauf.StatusCode);
        var verlaufJson = await verlauf.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Geheimer Text", verlaufJson);
        using var verlaufDok = JsonDocument.Parse(verlaufJson);
        var liste = verlaufDok.RootElement;
        Assert.Equal(2, liste.GetArrayLength());
        var ausgeblendet = liste.EnumerateArray().Single(e => e.GetProperty("nachrichtId").GetGuid() == gemeldet);
        Assert.Equal(1, ausgeblendet.GetProperty("sequenz").GetInt32());
        Assert.Equal(PrivatRegeln.NachrichtGeloescht, ausgeblendet.GetProperty("zustand").GetString());
        Assert.Equal(JsonValueKind.Null, ausgeblendet.GetProperty("text").ValueKind);
        var sichtbar = liste.EnumerateArray().Single(e => e.GetProperty("nachrichtId").GetGuid() == bleibt);
        Assert.Equal("Sichtbarer Text", sichtbar.GetProperty("text").GetString());

        // Nachholen: ebenfalls ohne Text, Sequenz bleibt.
        var nachholen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten?nachSequenz=0", cookieA));
        Assert.Equal(HttpStatusCode.OK, nachholen.StatusCode);
        var nachholenJson = await nachholen.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Geheimer Text", nachholenJson);
        using var nachholenDok = JsonDocument.Parse(nachholenJson);
        Assert.Equal(2, nachholenDok.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task KontaktanfrageNurMitBezugUndAnzeigeDesGegenuebers()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        await connection.ExecuteAsync(
            "UPDATE konto SET anzeigename = @Name WHERE konto_id = @Id;",
            new { Name = "Bernd", Id = b });

        var beitragB = await VeroeffentlichtenBeitragAnlegenAsync(ortId, b);

        // Anfrage nur mit Bezug, ohne anKontoId -> 201; Empfaenger ist der Verfasser.
        var anfrage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { bezugBeitragId = beitragB }));
        Assert.Equal(HttpStatusCode.Created, anfrage.StatusCode);
        var anfrageJson = await anfrage.Content.ReadAsStringAsync();
        using var anfrageDok = JsonDocument.Parse(anfrageJson);
        var anfrageId = anfrageDok.RootElement.GetProperty("kontaktanfrageId").GetGuid();

        // Empfaenger B sieht die Anfrage mit dem Anzeigenamen des Absenders (Anna).
        var anfragenB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/kontaktanfragen", cookieB));
        Assert.Equal(HttpStatusCode.OK, anfragenB.StatusCode);
        var anfragenBJson = await anfragenB.Content.ReadAsStringAsync();
        using var anfragenBDok = JsonDocument.Parse(anfragenBJson);
        var eintragB = anfragenBDok.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("kontaktanfrageId").GetGuid() == anfrageId);
        Assert.Equal("Anna", eintragB.GetProperty("gegenueberAnzeigename").GetString());

        // Absender A sieht die Anfrage mit dem Anzeigenamen des Empfaengers (Bernd).
        var anfragenA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/kontaktanfragen", cookieA));
        Assert.Equal(HttpStatusCode.OK, anfragenA.StatusCode);
        var anfragenAJson = await anfragenA.Content.ReadAsStringAsync();
        using var anfragenADok = JsonDocument.Parse(anfragenAJson);
        var eintragA = anfragenADok.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("kontaktanfrageId").GetGuid() == anfrageId);
        Assert.Equal("Bernd", eintragA.GetProperty("gegenueberAnzeigename").GetString());

        // Gegenprobe: eigener Aushang -> 400 und keine zweite Anfrage.
        var beitragA = await VeroeffentlichtenBeitragAnlegenAsync(ortId, a);
        var vorher = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM kontaktanfrage;");
        var eigener = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { bezugBeitragId = beitragA }));
        Assert.Equal(HttpStatusCode.BadRequest, eigener.StatusCode);
        var nachher = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM kontaktanfrage;");
        Assert.Equal(vorher, nachher);

        // Gegenprobe: unbekannter bezugBeitragId -> 404.
        var unbekannt = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA,
            new { bezugBeitragId = Guid.NewGuid() }));
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);

        // Nach Annehmen traegt GET /gespraeche ebenfalls gegenueberAnzeigename.
        var angenommen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{anfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, angenommen.StatusCode);
        var angenommenJson = await angenommen.Content.ReadAsStringAsync();
        using var angenommenDok = JsonDocument.Parse(angenommenJson);
        var gespraechId = angenommenDok.RootElement.GetProperty("gespraechId").GetGuid();

        var gespraecheA = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookieA));
        Assert.Equal(HttpStatusCode.OK, gespraecheA.StatusCode);
        var gespraecheAJson = await gespraecheA.Content.ReadAsStringAsync();
        using var gespraecheADok = JsonDocument.Parse(gespraecheAJson);
        var gespraechA = gespraecheADok.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("gespraechId").GetGuid() == gespraechId);
        Assert.Equal("Bernd", gespraechA.GetProperty("gegenueberAnzeigename").GetString());

        var gespraecheB = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche", cookieB));
        Assert.Equal(HttpStatusCode.OK, gespraecheB.StatusCode);
        var gespraecheBJson = await gespraecheB.Content.ReadAsStringAsync();
        using var gespraecheBDok = JsonDocument.Parse(gespraecheBJson);
        var gespraechB = gespraecheBDok.RootElement.EnumerateArray()
            .Single(e => e.GetProperty("gespraechId").GetGuid() == gespraechId);
        Assert.Equal("Anna", gespraechB.GetProperty("gegenueberAnzeigename").GetString());
    }

    [Fact]
    public async Task NachrichtSendenNimmtDieNutzlastDerOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (a, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "a@example.de");
        var (b, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "b@example.de");
        var gespraechId = await GespraechStartenAsync(app, cookieA, cookieB, a, b);

        // Beispiel: genau die Nutzlast der Seite (text, idempotenz_schluessel) -> 201 mit nachrichtId und sequenz.
        var beispiel = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieA,
            new { text = "Hallo Nachbar", idempotenz_schluessel = "s-1" }));
        Assert.Equal(HttpStatusCode.Created, beispiel.StatusCode);
        using (var dokument = JsonDocument.Parse(await beispiel.Content.ReadAsStringAsync()))
        {
            Assert.NotEqual(Guid.Empty, dokument.RootElement.GetProperty("nachrichtId").GetGuid());
            Assert.True(dokument.RootElement.GetProperty("sequenz").GetInt32() > 0);
        }

        // Gegenbeispiel: abweichende Schreibweise ohne Unterstrich -> 400.
        var gegenbeispiel = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieA,
            new { text = "Hallo Nachbar", idempotenzSchluessel = "s-2" }));
        Assert.Equal(HttpStatusCode.BadRequest, gegenbeispiel.StatusCode);
    }

    [Fact]
    public void KeinRwiZugriffInKontaktEndpunkten()
    {
        var felder = typeof(KontaktEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
    }
}
