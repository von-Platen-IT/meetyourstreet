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

public class PinnwandEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static PinnwandEndpunktTests()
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

    internal static async Task SchemaAnwendenAsync(NpgsqlConnection connection)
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
        string zustand = BeitragRegeln.ZustandVeroeffentlicht)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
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

    private static async Task<JsonElement> PinnwandLesenAsync(
        TestAnwendung app, string? cookie, string query, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/beitraege?{query}", cookie));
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

    [Fact]
    public async Task PinnwandBeispielAeltereLadenModerationSperreUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 3, 10, 0, 0, TimeSpan.Zero);

        var b1 = await BeitragAnlegenAsync(ortId, annaId, "Aeltester Beitrag von Anna.", t1);
        var b2 = await BeitragAnlegenAsync(ortId, berndId, "Mittlerer Beitrag von Bernd.", t2);
        var b3 = await BeitragAnlegenAsync(ortId, annaId, "Neuester Beitrag von Anna.", t3);
        await BeitragAnlegenAsync(ortId, annaId, "Unveroeffentlichter Entwurf.", null,
            BeitragRegeln.ZustandUnveroeffentlicht);
        await BeitragAnlegenAsync(ortId, annaId, "Widerrufener Beitrag.", t1,
            BeitragRegeln.ZustandWiderrufen);

        // Beispiel: Gast ohne Cookie, limit=2 -> 200, neueste zuerst, Anzeigename je Zeile.
        var seite1 = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=2");
        var beitraege1 = seite1.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Equal(2, beitraege1.Count);
        Assert.Equal(b3, beitraege1[0].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(b2, beitraege1[1].GetProperty("beitrag_id").GetGuid());
        Assert.Equal("Nachricht", beitraege1[0].GetProperty("art").GetString());
        Assert.Equal("Neuester Beitrag von Anna.", beitraege1[0].GetProperty("text").GetString());
        Assert.Equal("Anna", beitraege1[0].GetProperty("anzeigename").GetString());
        Assert.Equal("Bernd", beitraege1[1].GetProperty("anzeigename").GetString());
        Assert.False(beitraege1[0].TryGetProperty("verfasser_konto_id", out _));

        // vor ist das Keyset des letzten Eintrags (b2, t2).
        var vor = seite1.GetProperty("vor");
        Assert.Equal(t2, vor.GetProperty("veroeffentlicht_am").GetDateTimeOffset());
        Assert.Equal(b2, vor.GetProperty("beitrag_id").GetGuid());

        // Aeltere laden: zweiter Aufruf mit dem gelieferten vor -> keine Dublette, keine Luecke.
        var vorAm = Uri.EscapeDataString(vor.GetProperty("veroeffentlicht_am").GetDateTimeOffset().ToString("O"));
        var seite2 = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=2&vor_veroeffentlicht_am={vorAm}&vor_beitrag_id={b2}");
        var beitraege2 = seite2.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Single(beitraege2);
        Assert.Equal(b1, beitraege2[0].GetProperty("beitrag_id").GetGuid());
        var alleIds = beitraege1.Concat(beitraege2)
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Equal(3, alleIds.Distinct().Count());
        Assert.DoesNotContain(b1, beitraege1.Select(e => e.GetProperty("beitrag_id").GetGuid()));
        Assert.DoesNotContain(b2, beitraege2.Select(e => e.GetProperty("beitrag_id").GetGuid()));

        // Keine Vorschau: unveroeffentlichter und widerrufener Beitrag erscheinen nicht.
        var alle = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50");
        var alleIdsVoll = alle.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Equal(3, alleIdsVoll.Count);
        Assert.DoesNotContain("Unveroeffentlichter Entwurf.",
            alle.GetProperty("beitraege").EnumerateArray().Select(e => e.GetProperty("text").GetString()));
        Assert.DoesNotContain("Widerrufener Beitrag.",
            alle.GetProperty("beitraege").EnumerateArray().Select(e => e.GetProperty("text").GetString()));

        // Moderation: ausgeblendeter Beitrag fehlt fuer alle.
        await ModerativAusblendenAsync(b1, annaId, annaId);
        var nachModeration = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50");
        var nachModerationIds = nachModeration.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.DoesNotContain(b1, nachModerationIds);
        Assert.Equal(2, nachModerationIds.Count);

        // Sperre: Anna blockiert Bernd -> fuer Anna fehlt Bernds Beitrag, fuer den Gast bleibt er sichtbar.
        await new SperreRepository(Db()).AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = annaId,
            GesperrtesKontoId = berndId
        });
        var fuerAnna = await PinnwandLesenAsync(app, annaCookie, $"ort_id={ortId}&limit=50");
        var fuerAnnaIds = fuerAnna.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.DoesNotContain(b2, fuerAnnaIds);
        Assert.Contains(b3, fuerAnnaIds);

        var fuerGast = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50");
        var fuerGastIds = fuerGast.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(b2, fuerGastIds);

        // Gegenbeispiele: fehlende/ungueltige Eingaben -> 400.
        await PinnwandLesenAsync(app, null, "limit=20", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null, "ort_id=keine-guid", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=0", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=51", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&vor_veroeffentlicht_am={vorAm}", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&vor_beitrag_id={b2}", HttpStatusCode.BadRequest);

        // Fremder Ort ohne Beitraege -> 200 mit leerer Liste und vor = null.
        var leer = await PinnwandLesenAsync(app, null, $"ort_id={Guid.NewGuid()}&limit=20");
        Assert.Empty(leer.GetProperty("beitraege").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, leer.GetProperty("vor").ValueKind);
    }

    [Fact]
    public async Task AbgrenzungKeinSignalRKeinRwiAufruf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        await BeitragAnlegenAsync(ortId, annaId, "Ein oeffentlicher Beitrag.", DateTimeOffset.UtcNow);

        var antwort = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=20");
        Assert.Equal(1, antwort.GetProperty("beitraege").GetArrayLength());

        // Abgrenzung: kein RWI-Aufruf und der Endpunkt BeitragEndpunkte loest selbst keinen
        // Echtzeithinweis aus: kein Hub/SignalR in seinen Typen.
        Assert.Equal(0, app.Rwi.Aufrufe);
        var felder = typeof(BeitragEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(felder, f =>
            f.FieldType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
            || f.FieldType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase));
        var methoden = typeof(BeitragEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));
    }
}
