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

public class PinnwandFilterEndpunktTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static PinnwandFilterEndpunktTests()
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
        DateTimeOffset? veroeffentlichtAm,
        string art = "Nachricht",
        string zustand = BeitragRegeln.ZustandVeroeffentlicht)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = art,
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

    private static List<Guid> Ids(JsonElement antwort) =>
        antwort.GetProperty("beitraege").EnumerateArray()
            .Select(e => e.GetProperty("beitrag_id").GetGuid()).ToList();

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
    public async Task ArtUndZeitraumFilterMitKeysetUndAbgrenzung()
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
        var t4 = new DateTimeOffset(2026, 7, 4, 10, 0, 0, TimeSpan.Zero);

        var b1 = await BeitragAnlegenAsync(ortId, annaId, "Nachricht eins von Anna.", t1, "Nachricht");
        var b2 = await BeitragAnlegenAsync(ortId, berndId, "Hilfe zwei von Bernd.", t2, "Hilfe");
        var b3 = await BeitragAnlegenAsync(ortId, annaId, "Nachricht drei von Anna.", t3, "Nachricht");
        var b4 = await BeitragAnlegenAsync(ortId, berndId, "Hilfe vier von Bernd.", t4, "Hilfe");
        await BeitragAnlegenAsync(ortId, annaId, "Unveroeffentlichter Entwurf.", null, "Nachricht",
            BeitragRegeln.ZustandUnveroeffentlicht);
        await BeitragAnlegenAsync(ortId, annaId, "Widerrufener Beitrag.", t1, "Nachricht",
            BeitragRegeln.ZustandWiderrufen);

        // Art (M13): eine Art filtert.
        var nurNachricht = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50&art=Nachricht");
        Assert.Equal(new[] { b3, b1 }, Ids(nurNachricht));

        // Mehrfachauswahl: zwei Arten zusammen.
        var beideArten = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=50&art=Nachricht&art=Hilfe");
        Assert.Equal(new[] { b4, b3, b2, b1 }, Ids(beideArten));

        // Unbekannte Art -> 200, leer, vor = null.
        var unbekannt = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50&art=Unbekannt");
        Assert.Empty(Ids(unbekannt));
        Assert.Equal(JsonValueKind.Null, unbekannt.GetProperty("vor").ValueKind);

        // Zeitraum (M12): von einschliesslich, bis ausschliesslich.
        var vonAm = Uri.EscapeDataString(t2.ToString("O"));
        var bisAm = Uri.EscapeDataString(t4.ToString("O"));
        var zeitraum = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=50&von={vonAm}&bis={bisAm}");
        Assert.Equal(new[] { b3, b2 }, Ids(zeitraum));

        // Nur von und nur bis sind gueltig.
        var nurVon = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50&von={vonAm}");
        Assert.Equal(new[] { b4, b3, b2 }, Ids(nurVon));
        var nurBis = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50&bis={bisAm}");
        Assert.Equal(new[] { b3, b2, b1 }, Ids(nurBis));

        // Zusammen: Art und Zeitraum wirken als UND.
        var zusammen = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=50&art=Hilfe&von={vonAm}&bis={bisAm}");
        Assert.Equal(new[] { b2 }, Ids(zusammen));

        // Aeltere laden: zweiter Aufruf mit vor und demselben Filter -> keine Dublette, keine Luecke.
        var seite1 = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=1&art=Nachricht&art=Hilfe&von={vonAm}&bis={bisAm}");
        var ids1 = Ids(seite1);
        Assert.Equal(new[] { b3 }, ids1);
        var vor = seite1.GetProperty("vor");
        var vorAm = Uri.EscapeDataString(vor.GetProperty("veroeffentlicht_am").GetDateTimeOffset().ToString("O"));
        var vorId = vor.GetProperty("beitrag_id").GetGuid();
        var seite2 = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=1&art=Nachricht&art=Hilfe&von={vonAm}&bis={bisAm}&vor_veroeffentlicht_am={vorAm}&vor_beitrag_id={vorId}");
        var ids2 = Ids(seite2);
        Assert.Equal(new[] { b2 }, ids2);
        Assert.Empty(ids1.Intersect(ids2));
        Assert.Equal(2, ids1.Concat(ids2).Distinct().Count());

        // Unveraendert: ohne Filter neueste zuerst.
        var ohneFilter = await PinnwandLesenAsync(app, null, $"ort_id={ortId}&limit=50");
        Assert.Equal(new[] { b4, b3, b2, b1 }, Ids(ohneFilter));

        // Moderation: ausgeblendeter Beitrag fehlt auch mit Filter.
        await ModerativAusblendenAsync(b1, annaId, annaId);
        var nachModeration = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=50&art=Nachricht");
        Assert.Equal(new[] { b3 }, Ids(nachModeration));

        // Sperre: wirkt mit Sitzung, fuer den Gast nicht.
        await new SperreRepository(Db()).AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = annaId,
            GesperrtesKontoId = berndId
        });
        var fuerAnna = await PinnwandLesenAsync(app, annaCookie,
            $"ort_id={ortId}&limit=50&art=Hilfe");
        Assert.Empty(Ids(fuerAnna));
        var fuerGast = await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&limit=50&art=Hilfe");
        Assert.Equal(new[] { b4, b2 }, Ids(fuerGast));

        // Gegenbeispiele: ungueltige Eingaben -> 400.
        await PinnwandLesenAsync(app, null, $"ort_id={ortId}&art=", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null, $"ort_id={ortId}&von=keine-zeit", HttpStatusCode.BadRequest);
        await PinnwandLesenAsync(app, null,
            $"ort_id={ortId}&von={bisAm}&bis={vonAm}", HttpStatusCode.BadRequest);
        var vieleArten = string.Join("&", Enumerable.Range(0, 21).Select(i => $"art=Art{i}"));
        await PinnwandLesenAsync(app, null, $"ort_id={ortId}&{vieleArten}", HttpStatusCode.BadRequest);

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
