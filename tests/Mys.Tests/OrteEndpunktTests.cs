using System.Net;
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

public class OrteEndpunktTests
{
    private const string Basis = "/api/mys/v1";

    static OrteEndpunktTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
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

    private static async Task<Guid> OrtAnlegenAsync(string geonamesId, string name, double lat, double lon)
    {
        var repository = new OrtRepository(Db());
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = "DE",
            Name = name,
            NameNormalisiert = OrtsnameNormalisierer.Normalisiere(name),
            FeatureClass = "P",
            FeatureCode = "PPL",
            AnkerLat = lat,
            AnkerLon = lon,
            RasterZelle = Rasterzelle.Berechne(lat, lon),
            UmkreisM = 8000,
            GueltigVon = DateTimeOffset.UtcNow,
            ZuletztGesehenAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task<Guid> OrtAnlegenMitAsync(
        string geonamesId, string name, string land, string featureClass, string featureCode,
        string? admin1Name, string? admin2Name, string? admin3Name = null)
    {
        var repository = new OrtRepository(Db());
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = land,
            Name = name,
            NameNormalisiert = OrtsnameNormalisierer.Normalisiere(name),
            FeatureClass = featureClass,
            FeatureCode = featureCode,
            Admin1Name = admin1Name,
            Admin2Name = admin2Name,
            Admin3Name = admin3Name,
            AnkerLat = 51.09,
            AnkerLon = 6.15,
            RasterZelle = Rasterzelle.Berechne(51.09, 6.15),
            UmkreisM = 8000,
            GueltigVon = DateTimeOffset.UtcNow,
            ZuletztGesehenAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task PlzAnlegenAsync(Guid ortId, string plz)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO ort_plz (ort_id, land, plz, zuordnung_status, quell_schluessel, quell_fassung,
                                 gueltig_von, zuletzt_gesehen_am)
            VALUES (@OrtId, 'DE', @Plz, 'automatisch', 'test', '1', @Jetzt, @Jetzt);
            """, new { OrtId = ortId, Plz = plz, Jetzt = DateTimeOffset.UtcNow });
    }

    private static async Task NachbarAnlegenAsync(Guid ortId, Guid nachbarId, int entfernungM, int rang)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO ort_nachbar (ort_id, nachbar_ort_id, entfernung_m, rang, berechnet_am, quell_fassung)
            VALUES (@OrtId, @NachbarId, @EntfernungM, @Rang, @Jetzt, '1');
            """, new
            {
                OrtId = ortId,
                NachbarId = nachbarId,
                EntfernungM = entfernungM,
                Rang = rang,
                Jetzt = DateTimeOffset.UtcNow
            });
    }

    private static async Task<JsonElement> GetAsync(
        TestAnwendung app, string pfad, HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.GetAsync(pfad);
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public async Task OrteSuchenUndNachbarnBeispielUndGegenbeispiele()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        // Drei Katalogorte: Anker, Rasterzelle, Umkreis 8000.
        var ankerId = await OrtAnlegenAsync("2813786", "Wassenberg", 51.09, 6.15);
        var rasterId = await OrtAnlegenAsync("2813787", "Rasterzelle", 51.10, 6.16);
        var umkreisId = await OrtAnlegenAsync("2867714", "München", 48.14, 11.58);
        var nachbarAId = await OrtAnlegenAsync("2813788", "NachbarA", 51.11, 6.17);

        // ort_plz: mehrere Orte je PLZ (Anker und Rasterzelle teilen 41844).
        await PlzAnlegenAsync(ankerId, "41844");
        await PlzAnlegenAsync(rasterId, "41844");
        await PlzAnlegenAsync(umkreisId, "80331");

        // ort_nachbar: entfernung_m absichtlich nicht in Rang-Reihenfolge. Die Anzeigengrenze
        // ist 20; deshalb 20 Nachbarn mit rang 1..20 plus ein weiterer mit rang 21, der fehlen muss.
        await NachbarAnlegenAsync(ankerId, rasterId, 5000, 1);
        await NachbarAnlegenAsync(ankerId, umkreisId, 1000, 2);
        await NachbarAnlegenAsync(ankerId, nachbarAId, 3000, 3);
        for (var rang = 4; rang <= 20; rang++)
        {
            var id = await OrtAnlegenAsync($"nb-{rang}", $"Nachbar{rang:00}", 51.0 + rang * 0.01, 6.0 + rang * 0.01);
            await NachbarAnlegenAsync(ankerId, id, 2000, rang);
        }

        var rang21Id = await OrtAnlegenAsync("nb-21", "Nachbar21", 51.5, 6.5);
        await NachbarAnlegenAsync(ankerId, rang21Id, 100, 21);

        await using var app = new TestAnwendung(ConnectionString());

        // Nachbarn: Liste nach rang 1,2,3 mit steigendem entfernung_m (M11); rang 21 fehlt.
        var nachbarn = await GetAsync(app, $"{Basis}/orte/{ankerId}/nachbarn");
        var liste = nachbarn.GetProperty("nachbarn").EnumerateArray().ToList();
        Assert.Equal(20, liste.Count);
        Assert.Equal(rasterId, liste[0].GetProperty("ort_id").GetGuid());
        Assert.Equal(1, liste[0].GetProperty("rang").GetInt32());
        Assert.Equal(5000, liste[0].GetProperty("entfernung_m").GetInt32());
        Assert.Equal("DE", liste[0].GetProperty("land").GetString());
        Assert.Equal("Rasterzelle", liste[0].GetProperty("name").GetString());
        Assert.Equal(umkreisId, liste[1].GetProperty("ort_id").GetGuid());
        Assert.Equal(2, liste[1].GetProperty("rang").GetInt32());
        Assert.Equal(1000, liste[1].GetProperty("entfernung_m").GetInt32());
        Assert.Equal(nachbarAId, liste[2].GetProperty("ort_id").GetGuid());
        Assert.Equal(3, liste[2].GetProperty("rang").GetInt32());
        Assert.Equal(3000, liste[2].GetProperty("entfernung_m").GetInt32());
        Assert.Equal(Enumerable.Range(1, 20), liste.Select(e => e.GetProperty("rang").GetInt32()));
        Assert.DoesNotContain(rang21Id, liste.Select(e => e.GetProperty("ort_id").GetGuid()));

        // Unbekannte ort_id -> 404.
        await GetAsync(app, $"{Basis}/orte/{Guid.NewGuid()}/nachbarn", HttpStatusCode.NotFound);

        // Ortssuche ueber PLZ: mehrere Orte je PLZ -> alle (M10).
        var plzTreffer = await GetAsync(app, $"{Basis}/orte?land=DE&plz=41844");
        var plzOrte = plzTreffer.GetProperty("orte").EnumerateArray().ToList();
        Assert.Equal(2, plzOrte.Count);
        Assert.Contains(ankerId, plzOrte.Select(e => e.GetProperty("ort_id").GetGuid()));
        Assert.Contains(rasterId, plzOrte.Select(e => e.GetProperty("ort_id").GetGuid()));
        Assert.All(plzOrte, e => Assert.Equal("DE", e.GetProperty("land").GetString()));

        // Ortssuche ueber Name: normalisiert (Gross-/Kleinschreibung, Umlautschreibweise).
        var nameTreffer = await GetAsync(
            app, $"{Basis}/orte?land=DE&name={Uri.EscapeDataString("MÜNCHEN")}");
        var nameOrte = nameTreffer.GetProperty("orte").EnumerateArray().ToList();
        Assert.Single(nameOrte);
        Assert.Equal(umkreisId, nameOrte[0].GetProperty("ort_id").GetGuid());
        Assert.Equal("München", nameOrte[0].GetProperty("name").GetString());

        var kleinTreffer = await GetAsync(app, $"{Basis}/orte?land=de&name=wassenberg");
        Assert.Single(kleinTreffer.GetProperty("orte").EnumerateArray());
        Assert.Equal(ankerId, kleinTreffer.GetProperty("orte")[0].GetProperty("ort_id").GetGuid());

        // Unbekannter Name -> 200 mit leerer Liste.
        var leer = await GetAsync(app, $"{Basis}/orte?land=DE&name=Nirgendwo");
        Assert.Empty(leer.GetProperty("orte").EnumerateArray());

        // Grenzen: land genau zwei Buchstaben, auch klein geschrieben -> Treffer.
        var kleinLand = await GetAsync(app, $"{Basis}/orte?land=de&plz=41844");
        Assert.Equal(2, kleinLand.GetProperty("orte").GetArrayLength());

        // Gegenbeispiele: land leer, zu lang oder mit Ziffern -> 400.
        await GetAsync(app, $"{Basis}/orte?land=&plz=41844", HttpStatusCode.BadRequest);
        await GetAsync(app, $"{Basis}/orte?land=DEU&plz=41844", HttpStatusCode.BadRequest);
        await GetAsync(app, $"{Basis}/orte?land=D1&plz=41844", HttpStatusCode.BadRequest);
        await GetAsync(app, $"{Basis}/orte?plz=41844", HttpStatusCode.BadRequest);

        // Weder plz noch name -> 400; beide zugleich -> 400.
        await GetAsync(app, $"{Basis}/orte?land=DE", HttpStatusCode.BadRequest);
        await GetAsync(app, $"{Basis}/orte?land=DE&plz=41844&name=Wassenberg", HttpStatusCode.BadRequest);

        // Laengengrenzen: plz > 16, name > 100 -> 400.
        await GetAsync(app, $"{Basis}/orte?land=DE&plz={new string('1', 17)}", HttpStatusCode.BadRequest);
        await GetAsync(app, $"{Basis}/orte?land=DE&name={new string('a', 101)}", HttpStatusCode.BadRequest);

        // ort_id ohne UUID -> 400.
        await GetAsync(app, $"{Basis}/orte/keine-uuid/nachbarn", HttpStatusCode.BadRequest);

        // Oeffentlichkeit: Gast liest Orte und Nachbarn ohne Sitzung; kein RWI-Aufruf.
        Assert.Equal(0, app.Rwi.Aufrufe);
    }

    [Fact]
    public async Task NamenssucheNurBewohnteOrteMitUnterscheidendenAngaben()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        // (a) Siedlung Wassenberg im Kreis Heinsberg, Nordrhein-Westfalen.
        // Im deutschen GeoNames ist der Kreis admin3_name, admin2_name ist der Regierungsbezirk.
        var siedlungId = await OrtAnlegenMitAsync(
            "2813786", "Wassenberg", "DE", "P", "PPL", "Nordrhein-Westfalen", "Regierungsbezirk Köln", "Kreis Heinsberg");
        await PlzAnlegenAsync(siedlungId, "41849");

        // (b) Verwaltungsgebiet und sonstiges Objekt mit gleichem Namen.
        await OrtAnlegenMitAsync(
            "6557548", "Wassenberg", "DE", "A", "ADM4", "Nordrhein-Westfalen", "Kreis Heinsberg");
        await OrtAnlegenMitAsync(
            "13657485", "Wassenberg", "DE", "S", "FRM", "Niedersachsen", "Landkreis Vechta");

        // (c) Gleichnamige bewohnte Orte in zwei Regionen.
        var neustadtA = await OrtAnlegenMitAsync(
            "2867542", "Neustadt", "DE", "P", "PPL", "Rheinland-Pfalz", "Kreisfreie Stadt Neustadt");
        var neustadtB = await OrtAnlegenMitAsync(
            "2867543", "Neustadt", "DE", "P", "PPL", "Sachsen", "Landkreis Sächsische Schweiz");
        await PlzAnlegenAsync(neustadtA, "67433");
        await PlzAnlegenAsync(neustadtB, "01844");

        await using var app = new TestAnwendung(ConnectionString());

        // (a) Genau ein Treffer der Klasse P mit PLZ, Landkreis und Region.
        var wassenberg = await GetAsync(app, $"{Basis}/orte?land=DE&name=Wassenberg");
        var wassenbergOrte = wassenberg.GetProperty("orte").EnumerateArray().ToList();
        Assert.Single(wassenbergOrte);
        Assert.Equal(siedlungId, wassenbergOrte[0].GetProperty("ort_id").GetGuid());
        Assert.Equal("41849", wassenbergOrte[0].GetProperty("plz")[0].GetString());
        Assert.Equal("Kreis Heinsberg", wassenbergOrte[0].GetProperty("landkreis").GetString());
        Assert.Equal("Nordrhein-Westfalen", wassenbergOrte[0].GetProperty("region").GetString());

        // (b) A/ADM4 und S/FRM erscheinen nicht.
        Assert.DoesNotContain(wassenbergOrte, e => e.GetProperty("name").GetString() == "Wassenberg"
            && e.GetProperty("ort_id").GetGuid() != siedlungId);

        // (c) Gleichnamige bewohnte Orte sind über Landkreis/Region unterscheidbar.
        var neustadt = await GetAsync(app, $"{Basis}/orte?land=DE&name=Neustadt");
        var neustadtOrte = neustadt.GetProperty("orte").EnumerateArray().ToList();
        Assert.Equal(2, neustadtOrte.Count);
        Assert.Contains(neustadtOrte, e => e.GetProperty("landkreis").GetString() == "Kreisfreie Stadt Neustadt"
            && e.GetProperty("region").GetString() == "Rheinland-Pfalz");
        Assert.Contains(neustadtOrte, e => e.GetProperty("landkreis").GetString() == "Landkreis Sächsische Schweiz"
            && e.GetProperty("region").GetString() == "Sachsen");

        // (d) PLZ-Suche liefert weiter die Zuordnung mit den neuen Feldern.
        var plzTreffer = await GetAsync(app, $"{Basis}/orte?land=DE&plz=41849");
        var plzOrte = plzTreffer.GetProperty("orte").EnumerateArray().ToList();
        Assert.Single(plzOrte);
        Assert.Equal(siedlungId, plzOrte[0].GetProperty("ort_id").GetGuid());
        Assert.Equal("41849", plzOrte[0].GetProperty("plz")[0].GetString());
        Assert.Equal("Kreis Heinsberg", plzOrte[0].GetProperty("landkreis").GetString());
        Assert.Equal("Nordrhein-Westfalen", plzOrte[0].GetProperty("region").GetString());

        // (e) Nachbarorte liefern dasselbe Feld: admin3 vor admin2, sonst admin2.
        await NachbarAnlegenAsync(neustadtA, siedlungId, 1000, 1);
        await NachbarAnlegenAsync(siedlungId, neustadtA, 1000, 1);
        var nachbarnVonNeustadt = await GetAsync(app, $"{Basis}/orte/{neustadtA}/nachbarn");
        var nachbarListe = nachbarnVonNeustadt.GetProperty("nachbarn").EnumerateArray().ToList();
        Assert.Single(nachbarListe);
        Assert.Equal("Kreis Heinsberg", nachbarListe[0].GetProperty("landkreis").GetString());
        Assert.Equal("Nordrhein-Westfalen", nachbarListe[0].GetProperty("region").GetString());
        var nachbarnVonWassenberg = await GetAsync(app, $"{Basis}/orte/{siedlungId}/nachbarn");
        var nachbarListe2 = nachbarnVonWassenberg.GetProperty("nachbarn").EnumerateArray().ToList();
        Assert.Single(nachbarListe2);
        Assert.Equal("Kreisfreie Stadt Neustadt", nachbarListe2[0].GetProperty("landkreis").GetString());
        Assert.Equal("Rheinland-Pfalz", nachbarListe2[0].GetProperty("region").GetString());
    }

    [Fact]
    public async Task AbgrenzungKeinSignalRKeinRwiAufruf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ankerId = await OrtAnlegenAsync("2813786", "Wassenberg", 51.09, 6.15);
        await PlzAnlegenAsync(ankerId, "41844");

        await using var app = new TestAnwendung(ConnectionString());

        var orte = await GetAsync(app, $"{Basis}/orte?land=DE&plz=41844");
        Assert.Single(orte.GetProperty("orte").EnumerateArray());
        var nachbarn = await GetAsync(app, $"{Basis}/orte/{ankerId}/nachbarn");
        Assert.Empty(nachbarn.GetProperty("nachbarn").EnumerateArray());

        // Abgrenzung: kein RWI-Aufruf und der Endpunkt OrteEndpunkte loest selbst keinen
        // Echtzeithinweis aus: kein Hub/SignalR in seinen Typen.
        Assert.Equal(0, app.Rwi.Aufrufe);
        var felder = typeof(OrteEndpunkte).GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(felder, f =>
            f.FieldType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
            || f.FieldType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase));
        var methoden = typeof(OrteEndpunkte).GetMethods(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(methoden, m =>
            m.GetParameters().Any(p =>
                p.ParameterType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || p.ParameterType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase))
            || (m.ReturnType.Name.Contains("Hub", StringComparison.OrdinalIgnoreCase)
                || m.ReturnType.Name.Contains("SignalR", StringComparison.OrdinalIgnoreCase)));
    }
}
