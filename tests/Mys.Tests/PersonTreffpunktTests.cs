using System.Net;
using System.Net.Http.Json;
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
/// Prüfungen WP-13-04: Persönlicher Treffpunkt <c>GET /api/mys/v1/personen/{kontoId}/beitraege</c>,
/// Konto-Kopf <c>GET /api/mys/v1/personen/{kontoId}</c> und <c>verfasser_konto_id</c> am
/// Einzelbeitrag (uistructure.md A13, datastructure.md § 59.1, E-MYS-182/183/191).
/// </summary>
public class PersonTreffpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static PersonTreffpunktTests()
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
        string treffpunktart = BeitragRegeln.TreffpunktartPersoenlichUndOrt,
        string zustand = BeitragRegeln.ZustandVeroeffentlicht)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            Treffpunktart = treffpunktart,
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

    private static async Task<JsonElement> PersonenBeitraegeLesenAsync(
        TestAnwendung app, string? cookie, Guid kontoId, string query,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var pfad = $"{Basis}/personen/{kontoId}/beitraege";
        if (!string.IsNullOrEmpty(query))
        {
            pfad += "?" + query;
        }

        var antwort = await app.Client.SendAsync(MitCookie(HttpMethod.Get, pfad, cookie));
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

    private static async Task SperrenAsync(Guid sperrerKontoId, Guid gesperrtesKontoId)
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
    public async Task PersoenlicherTreffpunktZeigtNurPersoenlicheBeitraegeUndKeyset()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 3, 10, 0, 0, TimeSpan.Zero);

        var b1 = await BeitragAnlegenAsync(ortId, annaId, "Erster persönlicher Beitrag von Anna.", t1);
        var b2 = await BeitragAnlegenAsync(ortId, annaId, "Zweiter persönlicher Beitrag von Anna.", t2);
        var b3 = await BeitragAnlegenAsync(ortId, annaId, "Dritter persönlicher Beitrag von Anna.", t3);
        var verlautbarung = await BeitragAnlegenAsync(
            ortId, annaId, "Verlautbarung nur auf dem Ortstreffpunkt.", t3,
            BeitragRegeln.TreffpunktartNurOrt);
        var berndBeitrag = await BeitragAnlegenAsync(ortId, berndId, "Beitrag von Bernd.", t3);

        // Gast ohne Sitzung liest; Verlautbarung fehlt, fremder Beitrag fehlt.
        var seite1 = await PersonenBeitraegeLesenAsync(app, null, annaId, "limit=2");
        Assert.True(seite1.GetProperty("hatMehr").GetBoolean());
        var liste1 = seite1.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Equal(2, liste1.Count);
        Assert.Equal(b3, liste1[0].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(b2, liste1[1].GetProperty("beitrag_id").GetGuid());
        Assert.DoesNotContain(liste1, z => z.GetProperty("beitrag_id").GetGuid() == verlautbarung);
        Assert.DoesNotContain(liste1, z => z.GetProperty("beitrag_id").GetGuid() == berndBeitrag);

        // Keyset ohne Doppeleinträge.
        var vor = seite1.GetProperty("vor");
        var query = "limit=2&vor_veroeffentlicht_am=" + Uri.EscapeDataString(vor.GetProperty("veroeffentlicht_am").GetString()!)
            + "&vor_beitrag_id=" + vor.GetProperty("beitrag_id").GetGuid();
        var seite2 = await PersonenBeitraegeLesenAsync(app, null, annaId, query);
        var liste2 = seite2.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Single(liste2);
        Assert.Equal(b1, liste2[0].GetProperty("beitrag_id").GetGuid());
        Assert.False(seite2.GetProperty("hatMehr").GetBoolean());

        // Verlautbarung steht im Ortstreffpunkt.
        var ortAntwort = await app.Client.GetAsync($"{Basis}/beitraege?ort_id={ortId}&limit=50");
        Assert.Equal(HttpStatusCode.OK, ortAntwort.StatusCode);
        var ortJson = await ortAntwort.Content.ReadAsStringAsync();
        using var ortDokument = JsonDocument.Parse(ortJson);
        var ortIds = ortDokument.RootElement.GetProperty("beitraege").EnumerateArray()
            .Select(z => z.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(verlautbarung, ortIds);
        Assert.Contains(berndBeitrag, ortIds);

        // Unbekannte Kennung → 200 mit leerer Liste.
        var leer = await PersonenBeitraegeLesenAsync(app, null, Guid.NewGuid(), "");
        Assert.Empty(leer.GetProperty("beitraege").EnumerateArray());
        Assert.False(leer.GetProperty("hatMehr").GetBoolean());

        // limit 0 und 51 → 400.
        await PersonenBeitraegeLesenAsync(app, null, annaId, "limit=0", HttpStatusCode.BadRequest);
        await PersonenBeitraegeLesenAsync(app, null, annaId, "limit=51", HttpStatusCode.BadRequest);

        // Angemeldetes fremdes Konto sieht nur Annas Beiträge (keine Reichweitenprüfung).
        var alsBernd = await PersonenBeitraegeLesenAsync(app, berndCookie, annaId, "limit=50");
        Assert.Equal(3, alsBernd.GetProperty("beitraege").EnumerateArray().Count());
    }

    [Fact]
    public async Task AusblendungUndSperreWirkenAufDemPersoenlichenTreffpunkt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, berndCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");
        var (claraId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "clara@example.de", "Clara");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var ausgeblendet = await BeitragAnlegenAsync(ortId, annaId, "Ausgeblendeter Beitrag von Anna.", t1);
        var sichtbar = await BeitragAnlegenAsync(ortId, annaId, "Sichtbarer Beitrag von Anna.", t2);

        await ModerativAusblendenAsync(ausgeblendet, claraId, claraId);

        // Ausblendung wirkt für alle.
        var gast = await PersonenBeitraegeLesenAsync(app, null, annaId, "limit=50");
        var gastIds = gast.GetProperty("beitraege").EnumerateArray()
            .Select(z => z.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.DoesNotContain(ausgeblendet, gastIds);
        Assert.Contains(sichtbar, gastIds);

        // Sperre: Bernd blockiert Anna → Anna fehlt für Bernd.
        await SperrenAsync(berndId, annaId);
        var gesperrt = await PersonenBeitraegeLesenAsync(app, berndCookie, annaId, "limit=50");
        Assert.Empty(gesperrt.GetProperty("beitraege").EnumerateArray());
    }

    [Fact]
    public async Task KontoKopfLiefertGenauDreiFelderUnd404BeiUnbekannt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var antwort = await app.Client.GetAsync($"{Basis}/personen/{annaId}");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var felder = dokument.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToList();
        Assert.Equal(new[] { "anzeigename", "konto_id", "ort_name" }, felder);
        Assert.Equal(annaId, dokument.RootElement.GetProperty("konto_id").GetGuid());
        Assert.Equal("Anna", dokument.RootElement.GetProperty("anzeigename").GetString());
        Assert.Equal("Wassenberg", dokument.RootElement.GetProperty("ort_name").GetString());
        Assert.False(dokument.RootElement.TryGetProperty("email", out _));

        var unbekannt = await app.Client.GetAsync($"{Basis}/personen/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task EinzelbeitragTraegtVerfasserKontoId()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var beitragId = await BeitragAnlegenAsync(
            ortId, annaId, "Beitrag mit Verfasserkennung.", new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero));

        var antwort = await app.Client.GetAsync($"{Basis}/beitraege/{beitragId}");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kopf = dokument.RootElement.GetProperty("beitrag");
        Assert.Equal(annaId, kopf.GetProperty("verfasser_konto_id").GetGuid());
    }
}
