using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragTests
{
    static BeitragTests()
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
                        "DROP TABLE IF EXISTS konto_voreinstellung CASCADE; DROP TABLE IF EXISTS weiterleitung, terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, beitrag, konto_extern, konto_rolle, rolle, rwi_nachhol, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort CASCADE;");
        await connection.ExecuteAsync("DROP FUNCTION IF EXISTS mys_ort_plz_land_pruefen() CASCADE;");
        await connection.ExecuteAsync(Schema());
    }

    private static async Task<Guid> OrtAnlegenAsync()
    {
        var repository = new OrtRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = "2813786",
            Land = "DE",
            Name = "Wassenberg",
            NameNormalisiert = "wassenberg",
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

    private static async Task<Guid> KontoAnlegenAsync(Guid ortId, string email)
    {
        var repository = new KontoRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = email,
            Anzeigename = "Anna",
            PasswortHash = PasswortHasher.Hashe("Geheim123!"),
            SicherheitsStempel = "stempel-1",
            OrtId = ortId,
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    private static BeitragEintrag NeuerBeitrag(
        Guid ortId,
        Guid kontoId,
        string text = "Ein Aushang fuer den Ort.",
        string? idempotenz = null,
        string? rwiKennung = null)
    {
        return new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            IdempotenzSchluessel = idempotenz ?? Guid.NewGuid().ToString(),
            RwiKennung = rwiKennung
        };
    }

    [Fact]
    public async Task SchemaEnthaeltBeitragstabelle()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var gefunden = await connection.ExecuteScalarAsync<string?>(
            "SELECT to_regclass('public.beitrag')::text;");
        Assert.Equal("beitrag", gefunden);
    }

    [Fact]
    public async Task SchemaEnthaeltAlleSpaltenAusDatastructure()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var erwartet = new[]
        {
            "beitrag_id", "verfasser_konto_id", "ort_id", "art", "kreis", "ort_nennung",
            "geo_lat", "geo_lon", "zeitpunkt_am", "text", "elternbeitrag_id",
            "zustand", "veroeffentlichungs_status", "veroeffentlicht_am",
            "bearbeitet_am", "widerrufen_am", "geloescht_am", "rwi_kennung", "rwi_adresse",
            "rwi_veroeffentlicht_am", "rwi_widerrufen_am", "widerruf_status",
            "idempotenz_schluessel", "erstellt_am", "zuletzt_geaendert_am"
        };

        var vorhanden = (await connection.QueryAsync<string>(
            "SELECT column_name FROM information_schema.columns WHERE table_name = 'beitrag';")).ToHashSet();

        Assert.Equal(erwartet.OrderBy(x => x), vorhanden.OrderBy(x => x));
    }

    [Fact]
    public async Task DoppelterIdempotenzSchluesselGleicherInhaltLiefertDenselbenBeitrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var ersteId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId, idempotenz: "schluessel-1"));
        var zweiteId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId, idempotenz: "schluessel-1"));

        Assert.Equal(ersteId, zweiteId);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE idempotenz_schluessel = 'schluessel-1';");
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task AbweichenderInhaltMitDemselbenSchluesselIstKonflikt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        await repository.SichernAsync(NeuerBeitrag(ortId, kontoId, idempotenz: "schluessel-2"));

        await Assert.ThrowsAsync<BeitragKonfliktException>(() => repository.SichernAsync(
            NeuerBeitrag(ortId, kontoId, text: "Ein ganz anderer Text fuer den Ort.", idempotenz: "schluessel-2")));
    }

    [Fact]
    public async Task DerselbeSchluesselBeiAnderemKontoLiefertKeinenFremdenBeitrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoA = await KontoAnlegenAsync(ortId, "anna@example.de");
        var kontoB = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var beitragA = await repository.SichernAsync(NeuerBeitrag(ortId, kontoA, idempotenz: "schluessel-3"));

        var exception = await Assert.ThrowsAsync<BeitragKonfliktException>(() => repository.SichernAsync(
            NeuerBeitrag(ortId, kontoB, idempotenz: "schluessel-3")));
        Assert.DoesNotContain(beitragA.ToString(), exception.Message);
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE idempotenz_schluessel = 'schluessel-3';");
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task RwiKennungIstEindeutigLeerMehrfachErlaubt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        await repository.SichernAsync(NeuerBeitrag(ortId, kontoId, rwiKennung: "kennung-1"));
        await Assert.ThrowsAsync<PostgresException>(() =>
            repository.SichernAsync(NeuerBeitrag(ortId, kontoId, rwiKennung: "kennung-1")));

        await repository.SichernAsync(NeuerBeitrag(ortId, kontoId));
        await repository.SichernAsync(NeuerBeitrag(ortId, kontoId));
        var ohneKennung = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE rwi_kennung IS NULL;");
        Assert.Equal(2, ohneKennung);
    }

    [Fact]
    public async Task KeysetPaginationLiefertKeineDoppeleintraege()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var basis = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var beitrag = NeuerBeitrag(ortId, kontoId, text: $"Beitrag Nummer {i} im Ort.");
            beitrag.Zustand = BeitragRegeln.ZustandVeroeffentlicht;
            beitrag.VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht;
            beitrag.VeroeffentlichtAm = basis.AddMinutes(i);
            ids.Add(await repository.SichernAsync(beitrag));
        }

        var seite1 = await repository.PinnwandAsync(ortId, null, null, 2);
        Assert.Equal(2, seite1.Count);
        var letzter1 = seite1[^1];
        var seite2 = await repository.PinnwandAsync(ortId, letzter1.VeroeffentlichtAm, letzter1.BeitragId, 2);
        Assert.Equal(2, seite2.Count);
        var letzter2 = seite2[^1];
        var seite3 = await repository.PinnwandAsync(ortId, letzter2.VeroeffentlichtAm, letzter2.BeitragId, 2);
        Assert.Single(seite3);

        var alle = seite1.Concat(seite2).Concat(seite3).Select(b => b.BeitragId).ToList();
        Assert.Equal(5, alle.Count);
        Assert.Equal(5, alle.Distinct().Count());
        Assert.Equal(ids.AsEnumerable().Reverse().ToList(), alle);
    }

    [Fact]
    public async Task UnerlaubterZustandsuebergangWirdAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var beitragId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandGeloescht, DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandVeroeffentlicht, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task WiderrufLeertTextUndVerfasser()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var beitragId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId, idempotenz: "schluessel-4"));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);

        var gelesen = await repository.LesenAsync(beitragId);
        Assert.NotNull(gelesen);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
        Assert.Null(gelesen.Text);
        Assert.Null(gelesen.VerfasserKontoId);
        Assert.Null(gelesen.IdempotenzSchluessel);
        Assert.Equal(BeitragRegeln.WiderrufStatusAusstehend, gelesen.WiderrufStatus);
        Assert.NotNull(gelesen.WiderrufenAm);
    }

    [Fact]
    public async Task Bearbeiten_kreis_null_laesst_Spalte_unveraendert_heimatort_setzt_sie()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var beitragId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId));
        var jetzt = DateTimeOffset.UtcNow;

        // Beispiel: kreis = null laesst die Spalte unveraendert (Standard nachbarschaft).
        var ohneKreis = await repository.BearbeitenAsync(
            beitragId, kontoId, "Ein neuer Text fuer den Ort.", "Nachricht",
            null, null, null, null, jetzt, null);
        Assert.True(ohneKreis);
        Assert.Equal("nachbarschaft", (await repository.LesenAsync(beitragId))!.Kreis);

        // Gegenbeispiel: kreis = heimatort setzt die Spalte.
        var mitKreis = await repository.BearbeitenAsync(
            beitragId, kontoId, "Ein neuer Text fuer den Ort.", "Nachricht",
            null, null, null, null, jetzt, "heimatort");
        Assert.True(mitKreis);
        Assert.Equal("heimatort", (await repository.LesenAsync(beitragId))!.Kreis);
    }

    [Fact]
    public async Task Ablauf_Bearbeiten_reicht_kreis_durch()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var beitragId = await repository.SichernAsync(NeuerBeitrag(ortId, kontoId));
        var ablaeufe = new BeitragAblaeufe(
            repository, new OrtRepository(new MysDb(ConnectionString())), null, null);

        var ergebnis = await ablaeufe.BearbeitenAsync(
            beitragId, kontoId, "Ein neuer Text fuer den Ort.", default, kreis: "heimatort");

        Assert.Equal(BeitragAnlegenFehler.Keiner, ergebnis.Fehler);
        Assert.True(ergebnis.Geaendert);
        Assert.Equal("heimatort", (await repository.LesenAsync(beitragId))!.Kreis);
    }

    [Fact]
    public void TextlaengeWirdGeprueft()
    {
        Assert.False(BeitragRegeln.IstTextGueltig("zu kurz"));
        Assert.False(BeitragRegeln.IstTextGueltig(new string('a', 2001)));
        Assert.True(BeitragRegeln.IstTextGueltig("0123456789"));
        Assert.True(BeitragRegeln.IstTextGueltig(new string('a', 2000)));
    }
}
