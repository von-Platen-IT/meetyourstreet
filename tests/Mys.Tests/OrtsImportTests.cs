using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data.Ortskatalog;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class OrtsImportTests
{
    private static string ConnectionString()
    {
        return Environment.GetEnvironmentVariable("MYS_TEST_CONNECTION")
            ?? throw new InvalidOperationException("MYS_TEST_CONNECTION fehlt.");
    }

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

    private static DumpZeile Dump(
        string id,
        string name,
        double lat,
        double lon,
        string featureClass = "P",
        string featureCode = "PPL",
        string? admin1 = "07",
        string? admin2 = "053")
    {
        return new DumpZeile(
            id,
            name,
            OrtsnameNormalisierer.Normalisiere(name),
            featureClass,
            featureCode,
            admin1,
            admin2,
            null,
            null,
            lat,
            lon,
            Rasterzelle.Berechne(lat, lon));
    }

    private static ZipZeile Zip(
        string plz,
        string name,
        double lat,
        double lon,
        string? admin1 = "NW",
        string? admin2 = "053",
        string land = "DE")
    {
        return new ZipZeile(
            land,
            plz,
            name,
            OrtsnameNormalisierer.Normalisiere(name),
            "Nordrhein-Westfalen",
            admin1,
            "Regierungsbezirk Köln",
            admin2,
            "Kreis Heinsberg",
            "05370",
            lat,
            lon);
    }

    [Fact]
    public void Normalisierung_EntferntDiakritikaUndKleinschreibung()
    {
        Assert.Equal("munchen", OrtsnameNormalisierer.Normalisiere("München"));
        Assert.Equal("grunewald", OrtsnameNormalisierer.Normalisiere("Grünewald"));
        Assert.Equal("suderau", OrtsnameNormalisierer.Normalisiere("Süderau"));
        Assert.Equal("strasse", OrtsnameNormalisierer.Normalisiere("Straße"));
        Assert.Equal("sankt georgen am leithagebirge", OrtsnameNormalisierer.Normalisiere("  Sankt   Georgen am Leithagebirge "));
        Assert.Equal(string.Empty, OrtsnameNormalisierer.Normalisiere(null));
    }

    [Fact]
    public void PlzZuordnung_EntscheidetNurBeiGenauEinemTreffer()
    {
        Assert.Equal("automatisch", PlzZuordnung.Entscheide(1));
        Assert.Equal("offen", PlzZuordnung.Entscheide(0));
        Assert.Equal("offen", PlzZuordnung.Entscheide(2));
        Assert.False(PlzZuordnung.DarfOrtAnlegen("geonames-zip"));
        Assert.True(PlzZuordnung.DarfOrtAnlegen("geonames-dump"));
        Assert.True(PlzZuordnung.IstSiedlung("P", "PPL"));
        Assert.False(PlzZuordnung.IstSiedlung("A", "ADM4"));
        Assert.False(PlzZuordnung.IstSiedlung("S", "FRM"));
    }

    [Fact]
    public void Verwaltungscodes_DeutschlandMappingUndUnbekannt()
    {
        var de = Verwaltungscodes.Lade("DE");
        Assert.NotNull(de);
        Assert.True(de!.VersucheAdmin1("NW", out var ziel));
        Assert.Equal("07", ziel);
        Assert.False(de.VersucheAdmin1("XX", out _));
        Assert.Null(Verwaltungscodes.Lade("AT"));
    }

    [Fact]
    public async Task PlzQuelleLegtKeinenOrtAn()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var import = new OrtsImport(ConnectionString());
        var ergebnis = await import.ImportiereAsync(
            "DE",
            [Dump("2813786", "Wassenberg", 51.10009, 6.15484)],
            [Zip("41849", "Unbekannt", 51.1001, 6.1548)],
            "dump-test",
            "zip-test");

        Assert.Equal(1, ergebnis.NeueOrte);
        Assert.Equal(1, ergebnis.OffeneOrtPlz);
        Assert.Equal(1, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort;"));
        var ortId = await connection.ExecuteScalarAsync<Guid?>("SELECT ort_id FROM ort_plz WHERE plz = '41849';");
        Assert.Null(ortId);
        var status = await connection.ExecuteScalarAsync<string>("SELECT zuordnung_status FROM ort_plz WHERE plz = '41849';");
        Assert.Equal("offen", status);
    }

    [Fact]
    public async Task MehrdeutigePlzBleibtOffen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var import = new OrtsImport(ConnectionString());
        var ergebnis = await import.ImportiereAsync(
            "DE",
            [
                Dump("1", "Wassenberg", 51.10009, 6.15484),
                Dump("2", "Wassenberg", 51.10100, 6.15500)
            ],
            [Zip("41849", "Wassenberg", 51.1001, 6.1548)],
            "dump-test",
            "zip-test");

        Assert.Equal(2, ergebnis.NeueOrte);
        Assert.Equal(1, ergebnis.OffeneOrtPlz);
        var ortId = await connection.ExecuteScalarAsync<Guid?>("SELECT ort_id FROM ort_plz WHERE plz = '41849';");
        Assert.Null(ortId);
        var hinweis = await connection.ExecuteScalarAsync<string?>("SELECT zuordnung_hinweis FROM ort_plz WHERE plz = '41849';");
        Assert.Contains("Mehrdeutig", hinweis);
    }

    [Fact]
    public async Task ZweiterLaufIstWiederholbarUndOrsbeckBleibtEigenerOrt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var import = new OrtsImport(ConnectionString());
        var dump = new[]
        {
            Dump("2813786", "Wassenberg", 51.10009, 6.15484),
            Dump("2857049", "Orsbeck", 51.08692, 6.15196)
        };
        var zip = new[] { Zip("41849", "Wassenberg", 51.1001, 6.1548) };

        var erster = await import.ImportiereAsync("DE", dump, zip, "dump-test", "zip-test");
        Assert.Equal(2, erster.NeueOrte);
        Assert.Equal(1, erster.AutomatischeOrtPlz);

        var wassenbergId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT ort_id FROM ort WHERE geonames_id = '2813786';");
        var orsbeckId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT ort_id FROM ort WHERE geonames_id = '2857049';");
        var plzOrtId = await connection.ExecuteScalarAsync<Guid?>(
            "SELECT ort_id FROM ort_plz WHERE plz = '41849' AND zuordnung_status = 'automatisch';");
        Assert.Equal(wassenbergId, plzOrtId);
        Assert.NotEqual(orsbeckId, plzOrtId);

        var orteVorher = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort;");
        var plzVorher = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort_plz;");
        var nachbarnVorher = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort_nachbar;");

        var zweiter = await import.ImportiereAsync("DE", dump, zip, "dump-test", "zip-test");
        Assert.Equal(0, zweiter.NeueOrte);
        Assert.Equal(0, zweiter.NeueOrtQuellen);
        Assert.Equal(0, zweiter.NeueOrtPlz);
        Assert.Equal(orteVorher, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort;"));
        Assert.Equal(plzVorher, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort_plz;"));
        Assert.Equal(nachbarnVorher, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort_nachbar;"));
        Assert.Equal(wassenbergId, await connection.ExecuteScalarAsync<Guid>("SELECT ort_id FROM ort WHERE geonames_id = '2813786';"));
    }

    [Fact]
    public async Task NachbarnWerdenBerechnetUndStabilSortiert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var import = new OrtsImport(ConnectionString());
        var ergebnis = await import.ImportiereAsync(
            "DE",
            [
                Dump("2813786", "Wassenberg", 51.10009, 6.15484),
                Dump("2857049", "Orsbeck", 51.08692, 6.15196)
            ],
            [],
            "dump-test",
            "zip-test");

        Assert.Equal(2, ergebnis.NachbarZeilen);
        var zeilen = (await connection.QueryAsync<(Guid OrtId, Guid NachbarId, int Entfernung, int Rang)>(
            "SELECT ort_id, nachbar_ort_id, entfernung_m, rang FROM ort_nachbar ORDER BY ort_id, rang;")).AsList();
        Assert.Equal(2, zeilen.Count);
        Assert.All(zeilen, z =>
        {
            Assert.Equal(1, z.Rang);
            Assert.InRange(z.Entfernung, 1, 8000);
        });
    }

    [Fact]
    public async Task DeaktivierungNurFuerImportiertesLand()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var import = new OrtsImport(ConnectionString());
        await import.ImportiereAsync(
            "DE",
            [Dump("2813786", "Wassenberg", 51.10009, 6.15484)],
            [],
            "dump-test",
            "zip-test");

        await import.ImportiereAsync(
            "AT",
            [new DumpZeile("2598245", "Sandgatterl", "sandgatterl", "T", "PASS", "04", "415", null, null, 47.75, 14.56667, Rasterzelle.Berechne(47.75, 14.56667))],
            [],
            "dump-at",
            "zip-at");

        var deGueltigBis = await connection.ExecuteScalarAsync<bool>(
            "SELECT gueltig_bis IS NULL FROM ort WHERE geonames_id = '2813786';");
        Assert.True(deGueltigBis);

        await import.ImportiereAsync(
            "DE",
            [Dump("2857049", "Orsbeck", 51.08692, 6.15196)],
            [],
            "dump-test",
            "zip-test");

        var deGueltigBisNachher = await connection.ExecuteScalarAsync<bool>(
            "SELECT gueltig_bis IS NULL FROM ort WHERE geonames_id = '2813786';");
        Assert.False(deGueltigBisNachher);
        var atGueltigBis = await connection.ExecuteScalarAsync<bool>(
            "SELECT gueltig_bis IS NULL FROM ort WHERE geonames_id = '2598245';");
        Assert.True(atGueltigBis);
    }
}
