using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class OrtKatalogTests
{
    static OrtKatalogTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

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

    private static OrtEintrag NeuerOrt(string name = "Wassenberg", string geonamesId = "2813786")
    {
        return new OrtEintrag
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
        };
    }

    [Fact]
    public async Task SchemaLaesstSichAufLeererDatenbankAnwenden()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortTabelle = await connection.ExecuteScalarAsync<string?>("SELECT to_regclass('public.ort')::text;");
        Assert.Equal("ort", ortTabelle);
    }

    [Fact]
    public async Task SelbstverweisInOrtNachbarWirdAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var repository = new OrtRepository(new MysDb(ConnectionString()));
        var ortId = await repository.AnlegenAsync(NeuerOrt());

        var exception = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO ort_nachbar (ort_id, nachbar_ort_id, entfernung_m, rang, berechnet_am, quell_fassung)
            VALUES (@OrtId, @OrtId, 0, 1, now(), 'test');
            """, new { OrtId = ortId }));

        Assert.Equal("23514", exception.SqlState);
    }

    [Fact]
    public async Task DoppelteAktiveOrtQuelleWirdAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var repository = new OrtRepository(new MysDb(ConnectionString()));
        var ortId = await repository.AnlegenAsync(NeuerOrt());

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_quelle (ort_id, quelle, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
            VALUES (@OrtId, 'geonames-dump', 'geonames:2813786', 'test', now(), now());
            """, new { OrtId = ortId });

        var exception = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO ort_quelle (ort_id, quelle, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
            VALUES (@OrtId, 'geonames-dump', 'geonames:2813786', 'test', now(), now());
            """, new { OrtId = ortId }));

        Assert.Equal("23505", exception.SqlState);
    }

    [Fact]
    public async Task OffeneOrtPlzOhneOrtIdIstErlaubt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_plz (ort_id, land, plz, zuordnung_status, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
            VALUES (NULL, 'DE', '41849', 'offen', 'geonames-zip:DE:41849:wassenberg:NW:test', 'test', now(), now());
            """);

        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM ort_plz WHERE ort_id IS NULL;");
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task OrtRepository_LesenSuchenUndGueltigkeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var repository = new OrtRepository(new MysDb(ConnectionString()));
        var ortId = await repository.AnlegenAsync(NeuerOrt());

        var gelesen = await repository.LesenAsync(ortId);
        Assert.NotNull(gelesen);
        Assert.Equal("Wassenberg", gelesen!.Name);

        var nachName = await repository.SucheNachLandUndNameAsync("DE", "wassenberg");
        Assert.Single(nachName);

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_plz (ort_id, land, plz, zuordnung_status, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
            VALUES (@OrtId, 'DE', '41849', 'automatisch', 'geonames-zip:DE:41849:wassenberg:NW:test', 'test', now(), now());
            """, new { OrtId = ortId });

        var nachPlz = await repository.SucheNachLandUndPlzAsync("DE", "41849");
        Assert.Single(nachPlz);

        var bis = DateTimeOffset.UtcNow.AddDays(1);
        await repository.GueltigkeitAktualisierenAsync(ortId, bis, DateTimeOffset.UtcNow);
        var aktualisiert = await repository.LesenAsync(ortId);
        Assert.NotNull(aktualisiert);
        Assert.NotNull(aktualisiert!.GueltigBis);
    }

    [Fact]
    public void EntfernungUndRasterzelle_SindReineRegeln()
    {
        Assert.Equal(0, Entfernung.InMetern(51.09, 6.15, 51.09, 6.15));
        Assert.True(Entfernung.InMetern(51.09, 6.15, 51.10, 6.15) > 0);
        Assert.False(string.IsNullOrWhiteSpace(Rasterzelle.Berechne(51.09, 6.15)));
    }
}
