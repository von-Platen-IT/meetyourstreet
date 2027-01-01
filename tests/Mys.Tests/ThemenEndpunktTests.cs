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
/// Prüfungen WP-13-03: Thementreffpunkt <c>GET /api/mys/v1/themen/{tag}</c> und
/// <c>HashtagRegeln.Normiere</c> (uistructure.md A15, datastructure.md § 59.2, E-MYS-184).
/// </summary>
public class ThemenEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static ThemenEndpunktTests()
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
        string zustand = BeitragRegeln.ZustandVeroeffentlicht,
        string? kreis = null)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            Kreis = kreis,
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

    private static async Task<JsonElement> ThemenLesenAsync(
        TestAnwendung app, string? cookie, string tag, string query,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var pfad = $"{Basis}/themen/{Uri.EscapeDataString(tag)}";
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

    [Fact]
    public async Task NormiereEntferntSonderzeichenUndKlein()
    {
        Assert.Equal("hilfe", HashtagRegeln.Normiere("#Hilfe"));
        Assert.Equal("hilfe", HashtagRegeln.Normiere("HILFE"));
        Assert.Equal("hilfe", HashtagRegeln.Normiere("Hil-fe"));
        Assert.Null(HashtagRegeln.Normiere("###"));
        Assert.Null(HashtagRegeln.Normiere(""));
        Assert.Null(HashtagRegeln.Normiere(null));
        Assert.Null(HashtagRegeln.Normiere(new string('a', 51)));
        Assert.Equal(new string('a', 50), HashtagRegeln.Normiere(new string('a', 50)));
    }

    [Fact]
    public async Task ThemenBeispielNormierungSichtbarkeitKeysetUndHatMehr()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");
        var (berndId, _) = await RegistriereUndMeldeAnAsync(app, ortId, "bernd@example.de", "Bernd");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 7, 3, 10, 0, 0, TimeSpan.Zero);
        var t4 = new DateTimeOffset(2026, 7, 4, 10, 0, 0, TimeSpan.Zero);

        var b1 = await BeitragAnlegenAsync(ortId, annaId, "Erster Beitrag mit #Hilfe im Text.", t1);
        var b2 = await BeitragAnlegenAsync(ortId, berndId, "Zweiter Beitrag mit #hilfe im Text.", t2);
        var b3 = await BeitragAnlegenAsync(ortId, annaId, "Dritter Beitrag mit #HILFE im Text.", t3);
        await BeitragAnlegenAsync(ortId, annaId, "Beitrag ohne Hashtag im Text.", t4);
        await BeitragAnlegenAsync(ortId, annaId, "Entwurf mit #Hilfe im Text.", null,
            BeitragRegeln.ZustandUnveroeffentlicht);
        await BeitragAnlegenAsync(ortId, annaId, "Widerrufen mit #Hilfe im Text.", t1,
            BeitragRegeln.ZustandWiderrufen);

        // Gast ohne Sitzung liest; #Hilfe und #hilfe liefern dieselbe Liste.
        var seite1 = await ThemenLesenAsync(app, null, "Hilfe", $"ort_id={ortId}&limit=2");
        Assert.Equal("hilfe", seite1.GetProperty("tag").GetString());
        Assert.True(seite1.GetProperty("hatMehr").GetBoolean());
        var beitraege1 = seite1.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Equal(2, beitraege1.Count);
        Assert.Equal(b3, beitraege1[0].GetProperty("beitrag_id").GetGuid());
        Assert.Equal(b2, beitraege1[1].GetProperty("beitrag_id").GetGuid());
        Assert.Equal("Anna", beitraege1[0].GetProperty("anzeigename").GetString());
        Assert.False(beitraege1[0].TryGetProperty("verfasser_konto_id", out _));

        var seiteKlein = await ThemenLesenAsync(app, null, "hilfe", $"ort_id={ortId}&limit=2");
        Assert.Equal(
            beitraege1.Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList(),
            seiteKlein.GetProperty("beitraege").EnumerateArray()
                .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList());

        // Aeltere laden ueber das Keyset: keine Dublette, keine Luecke, hatMehr stimmt.
        var vor = seite1.GetProperty("vor");
        var vorAm = Uri.EscapeDataString(vor.GetProperty("veroeffentlicht_am").GetDateTimeOffset().ToString("O"));
        var seite2 = await ThemenLesenAsync(app, null, "hilfe",
            $"ort_id={ortId}&limit=2&vor_veroeffentlicht_am={vorAm}&vor_beitrag_id={b2}");
        var beitraege2 = seite2.GetProperty("beitraege").EnumerateArray().ToList();
        Assert.Single(beitraege2);
        Assert.Equal(b1, beitraege2[0].GetProperty("beitrag_id").GetGuid());
        Assert.False(seite2.GetProperty("hatMehr").GetBoolean());

        // Unbekannter Tag: 200 mit leerer Liste, kein 404.
        var unbekannt = await ThemenLesenAsync(app, null, "gibtesnicht", $"ort_id={ortId}");
        Assert.Empty(unbekannt.GetProperty("beitraege").EnumerateArray());
        Assert.False(unbekannt.GetProperty("hatMehr").GetBoolean());
        Assert.Equal(JsonValueKind.Null, unbekannt.GetProperty("vor").ValueKind);
        Assert.Equal("gibtesnicht", unbekannt.GetProperty("tag").GetString());

        // Unbrauchbarer Tag und fehlende/ungueltige Eingaben -> 400.
        await ThemenLesenAsync(app, null, "###", $"ort_id={ortId}", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe", "", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe", "ort_id=keine-guid", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe", $"ort_id={ortId}&limit=0", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe", $"ort_id={ortId}&limit=51", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe",
            $"ort_id={ortId}&vor_veroeffentlicht_am={vorAm}", HttpStatusCode.BadRequest);
        await ThemenLesenAsync(app, null, "hilfe",
            $"ort_id={ortId}&vor_beitrag_id={b2}", HttpStatusCode.BadRequest);

        // Moderation: ausgeblendeter Beitrag fehlt fuer alle.
        await ModerativAusblendenAsync(b1, annaId, annaId);
        var nachModeration = await ThemenLesenAsync(app, null, "hilfe", $"ort_id={ortId}&limit=50");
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
        var fuerAnna = await ThemenLesenAsync(app, annaCookie, "hilfe", $"ort_id={ortId}&limit=50");
        var fuerAnnaIds = fuerAnna.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.DoesNotContain(b2, fuerAnnaIds);
        Assert.Contains(b3, fuerAnnaIds);

        var fuerGast = await ThemenLesenAsync(app, null, "hilfe", $"ort_id={ortId}&limit=50");
        var fuerGastIds = fuerGast.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(b2, fuerGastIds);

        // Abgrenzung: kein RWI-Aufruf.
        Assert.Equal(0, app.Rwi.Aufrufe);
    }

    [Fact]
    public async Task ThemenUeberallUndReichweite()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await PinnwandEndpunktTests.SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();
        var fremderOrtId = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (annaId, annaCookie) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "Anna");

        var t1 = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero);

        var eigener = await BeitragAnlegenAsync(ortId, annaId, "Beitrag im eigenen Ort #hilfe.", t1);
        var fremdHeimat = await BeitragAnlegenAsync(fremderOrtId, annaId,
            "Fremder Ort, nur Heimatort #hilfe.", t2, kreis: "heimatort");
        var fremdNachbar = await BeitragAnlegenAsync(fremderOrtId, annaId,
            "Fremder Ort, Nachbarschaft #hilfe.", t2, kreis: "nachbarschaft");

        // Reichweite (E-MYS-158): angemeldetes Konto sieht im fremden Ort nur nachbarschaft.
        var imFremdenOrt = await ThemenLesenAsync(app, annaCookie, "hilfe", $"ort_id={fremderOrtId}&limit=50");
        var imFremdenIds = imFremdenOrt.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(fremdNachbar, imFremdenIds);
        Assert.DoesNotContain(fremdHeimat, imFremdenIds);

        // Gast bleibt ungefiltert.
        var gastFremd = await ThemenLesenAsync(app, null, "hilfe", $"ort_id={fremderOrtId}&limit=50");
        var gastFremdIds = gastFremd.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(fremdHeimat, gastFremdIds);
        Assert.Contains(fremdNachbar, gastFremdIds);

        // ueberall=true: kein Ortsfilter, ort_id wird nicht ausgewertet; Ausblendung und Sperre gelten.
        var ueberall = await ThemenLesenAsync(app, annaCookie, "hilfe",
            $"ueberall=true&ort_id={fremderOrtId}&limit=50");
        var ueberallIds = ueberall.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.Contains(eigener, ueberallIds);
        Assert.Contains(fremdHeimat, ueberallIds);
        Assert.Contains(fremdNachbar, ueberallIds);

        // Ausblendung gilt auch bei ueberall=true.
        await ModerativAusblendenAsync(eigener, annaId, annaId);
        var ueberallNachModeration = await ThemenLesenAsync(app, annaCookie, "hilfe",
            "ueberall=true&limit=50");
        var ueberallNachModerationIds = ueberallNachModeration.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();
        Assert.DoesNotContain(eigener, ueberallNachModerationIds);
    }
}
