using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class KontoTests
{
    static KontoTests()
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

    private static KontoEintrag LokalesKonto(Guid ortId, string email = "anna@example.de", string anzeigename = "Anna")
    {
        return new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = email,
            Anzeigename = anzeigename,
            PasswortHash = PasswortHasher.Hashe("Geheim123!"),
            SicherheitsStempel = "stempel-1",
            OrtId = ortId,
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        };
    }

    private static KontoEintrag WirtKonto(Guid ortId, string? email = "wirt@example.de")
    {
        return new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartWirt,
            Email = email,
            Anzeigename = "Wirt",
            SicherheitsStempel = "stempel-wirt",
            OrtId = ortId,
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        };
    }

    [Fact]
    public void EmailNormalisierung_GrossKleinschreibungUndDiakritika()
    {
        Assert.Equal("muller@example.com", EmailNormalisierer.Normalisiere("  Müller@Example.COM "));
        Assert.Equal("aou@beispiel.de", EmailNormalisierer.Normalisiere("ÄÖÜ@Beispiel.de"));
        Assert.Equal(
            EmailNormalisierer.Normalisiere("MÜLLER@example.com"),
            EmailNormalisierer.Normalisiere("müller@example.com"));
        Assert.Equal(string.Empty, EmailNormalisierer.Normalisiere(null));
    }

    [Fact]
    public void PasswortHasher_HashtUndPrueft()
    {
        var hash = PasswortHasher.Hashe("Geheim123!");
        Assert.NotEqual("Geheim123!", hash);
        Assert.True(PasswortHasher.Pruefe(hash, "Geheim123!"));
        Assert.False(PasswortHasher.Pruefe(hash, "falsch"));
        Assert.False(PasswortHasher.Pruefe(null, "Geheim123!"));
    }

    [Fact]
    public void TokenHasher_HashtNieImKlartext()
    {
        var token = TokenHasher.ErzeugeToken();
        Assert.NotEqual(token, TokenHasher.Hashe(token));
        Assert.Equal(TokenHasher.Hashe(token), TokenHasher.Hashe(token));
        Assert.NotEqual(TokenHasher.ErzeugeToken(), TokenHasher.ErzeugeToken());
    }

    [Fact]
    public async Task SchemaEnthaeltAlleKontotabellen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        foreach (var tabelle in new[] { "konto", "konto_bestaetigung", "sitzung", "rolle", "konto_rolle", "konto_extern" })
        {
            var gefunden = await connection.ExecuteScalarAsync<string?>($"SELECT to_regclass('public.{tabelle}')::text;");
            Assert.Equal(tabelle, gefunden);
        }
    }

    [Fact]
    public async Task DoppelteEmailWirdAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var repository = new KontoRepository(new MysDb(ConnectionString()));
        await repository.AnlegenAsync(LokalesKonto(ortId, "Müller@Example.COM"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.AnlegenAsync(LokalesKonto(ortId, "muller@example.com")));
        Assert.Contains("Doppelte E-Mail", exception.Message);
    }

    [Fact]
    public async Task OhneOrtswahlKeinAbschluss()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var repository = new KontoRepository(new MysDb(ConnectionString()));
        var konto = LokalesKonto(ortId);
        konto.OrtId = null;

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.AnlegenAsync(konto));

        // Auch das Schema weist ein Konto ohne ort_id ab.
        var exception = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO konto (betriebsart, email, email_normalisiert, anzeigename, passwort_hash,
                               passwort_geaendert_am, sicherheits_stempel, ort_id, ortszugehoerigkeit_status,
                               zustand, erstellt_am)
            VALUES ('eigenstaendig', 'x@example.de', 'x@example.de', 'X', 'hash', now(), 'stempel',
                    NULL, 'unbestaetigt', 'aktiv', now());
            """));
        Assert.Equal("23514", exception.SqlState);
    }

    [Fact]
    public async Task SchreibenErstNachBestaetigterOrtszugehoerigkeit()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var repository = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await repository.AnlegenAsync(LokalesKonto(ortId));

        var konto = await repository.LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.False(KontoRegeln.DarfSchreiben(konto!.Zustand, konto.OrtszugehoerigkeitStatus));
        Assert.False(KontoRegeln.IstNachbar(konto.Zustand, konto.OrtszugehoerigkeitStatus));

        await connection.ExecuteAsync(
            "UPDATE konto SET ortszugehoerigkeit_status = 'bestaetigt' WHERE konto_id = @KontoId;",
            new { KontoId = kontoId });
        konto = await repository.LadenAsync(kontoId);
        Assert.True(KontoRegeln.DarfSchreiben(konto!.Zustand, konto.OrtszugehoerigkeitStatus));
        Assert.True(KontoRegeln.IstNachbar(konto.Zustand, konto.OrtszugehoerigkeitStatus));

        await connection.ExecuteAsync(
            "UPDATE konto SET ortszugehoerigkeit_status = 'abgelehnt' WHERE konto_id = @KontoId;",
            new { KontoId = kontoId });
        konto = await repository.LadenAsync(kontoId);
        Assert.False(KontoRegeln.DarfSchreiben(konto!.Zustand, konto.OrtszugehoerigkeitStatus));
    }

    [Fact]
    public async Task SitzungNachWiderrufUngueltigAndereBleibenGueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await konten.AnlegenAsync(LokalesKonto(ortId));

        var sitzungen = new SitzungRepository(new MysDb(ConnectionString()));
        var schluessel1 = TokenHasher.ErzeugeToken();
        var schluessel2 = TokenHasher.ErzeugeToken();
        var basis = DateTimeOffset.UtcNow;
        var s1 = await sitzungen.AnlegenAsync(kontoId, schluessel1, "geraet-1", basis.AddDays(1), basis);
        var s2 = await sitzungen.AnlegenAsync(kontoId, schluessel2, "geraet-2", basis.AddDays(1), basis.AddSeconds(1));

        Assert.NotEqual(schluessel1, s1.SchluesselHash);
        Assert.NotEqual(schluessel2, s2.SchluesselHash);

        var geladen1 = await sitzungen.LadenNachSchluesselAsync(schluessel1);
        Assert.NotNull(geladen1);
        Assert.True(SitzungRegeln.IstGueltig(geladen1!.GueltigBis, geladen1.WiderrufenAm, basis.AddMinutes(1)));

        Assert.True(await sitzungen.WiderrufenAsync(s1.SitzungId, "abgemeldet", basis.AddMinutes(2)));

        var nachher1 = await sitzungen.LadenNachSchluesselAsync(schluessel1);
        Assert.NotNull(nachher1);
        Assert.False(SitzungRegeln.IstGueltig(nachher1!.GueltigBis, nachher1.WiderrufenAm, basis.AddMinutes(3)));
        Assert.Equal("abgemeldet", nachher1.WiderrufenGrund);

        var nachher2 = await sitzungen.LadenNachSchluesselAsync(schluessel2);
        Assert.NotNull(nachher2);
        Assert.True(SitzungRegeln.IstGueltig(nachher2!.GueltigBis, nachher2.WiderrufenAm, basis.AddMinutes(3)));

        var liste = await sitzungen.ListeJeKontoAsync(kontoId);
        Assert.Equal(2, liste.Count);
        Assert.Equal(s2.SitzungId, liste[0].SitzungId);
        Assert.Equal(s1.SitzungId, liste[1].SitzungId);
    }

    [Fact]
    public async Task AlterBestaetigungsTokenNachNeuanlageUngueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await konten.AnlegenAsync(LokalesKonto(ortId));

        var bestaetigungen = new BestaetigungRepository(new MysDb(ConnectionString()));
        var basis = DateTimeOffset.UtcNow;
        var token1 = TokenHasher.ErzeugeToken();
        var token2 = TokenHasher.ErzeugeToken();

        var b1 = await bestaetigungen.AnlegenAsync(
            kontoId, null, KontoRegeln.ZweckEmailBestaetigung, KontoRegeln.WegEmail,
            token1, null, basis.AddHours(1), erstelltAm: basis);
        Assert.NotEqual(token1, b1.TokenHash);

        var b2 = await bestaetigungen.AnlegenAsync(
            kontoId, null, KontoRegeln.ZweckEmailBestaetigung, KontoRegeln.WegEmail,
            token2, null, basis.AddHours(1), erstelltAm: basis.AddSeconds(1));

        Assert.Null(await bestaetigungen.VerbrauchenAsync(token1, basis.AddSeconds(2)));

        var verbraucht = await bestaetigungen.VerbrauchenAsync(token2, basis.AddSeconds(2));
        Assert.NotNull(verbraucht);
        Assert.Equal(b2.BestaetigungId, verbraucht!.BestaetigungId);
        Assert.NotNull(verbraucht.VerbrauchtAm);

        // Einmalig verwendbar.
        Assert.Null(await bestaetigungen.VerbrauchenAsync(token2, basis.AddSeconds(3)));
    }

    [Fact]
    public async Task AbgelaufeneBestaetigungIstUngueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await konten.AnlegenAsync(LokalesKonto(ortId));

        var bestaetigungen = new BestaetigungRepository(new MysDb(ConnectionString()));
        var token = TokenHasher.ErzeugeToken();
        await bestaetigungen.AnlegenAsync(
            kontoId, null, KontoRegeln.ZweckPasswortReset, KontoRegeln.WegEmail,
            token, null, DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Null(await bestaetigungen.VerbrauchenAsync(token));
    }

    [Fact]
    public async Task OrtsbestaetigungBrauchtOrtId()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await konten.AnlegenAsync(LokalesKonto(ortId));

        var bestaetigungen = new BestaetigungRepository(new MysDb(ConnectionString()));
        await Assert.ThrowsAsync<ArgumentException>(() => bestaetigungen.AnlegenAsync(
            kontoId, null, KontoRegeln.ZweckOrtszugehoerigkeit, KontoRegeln.WegPostkarte,
            null, "kennzeichen", DateTimeOffset.UtcNow.AddDays(7)));

        var angelegt = await bestaetigungen.AnlegenAsync(
            kontoId, ortId, KontoRegeln.ZweckOrtszugehoerigkeit, KontoRegeln.WegPostkarte,
            null, "kennzeichen", DateTimeOffset.UtcNow.AddDays(7));
        Assert.Equal(ortId, angelegt.OrtId);
        Assert.Null(angelegt.TokenHash);
    }

    [Fact]
    public async Task WirtKontoOhnePasswort()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var repository = new KontoRepository(new MysDb(ConnectionString()));

        var kontoId = await repository.AnlegenAsync(WirtKonto(ortId));
        var geladen = await repository.LadenAsync(kontoId);
        Assert.NotNull(geladen);
        Assert.Equal(KontoRegeln.BetriebsartWirt, geladen!.Betriebsart);
        Assert.Null(geladen.PasswortHash);

        var mitPasswort = WirtKonto(ortId, "wirt2@example.de");
        mitPasswort.PasswortHash = PasswortHasher.Hashe("Geheim123!");
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.AnlegenAsync(mitPasswort));
    }

    [Fact]
    public async Task KeineZusammenfuehrungUeberGleicheEmail()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var lokalId = await konten.AnlegenAsync(LokalesKonto(ortId, "gleich@example.de"));
        var wirtId = await konten.AnlegenAsync(WirtKonto(ortId, "gleich@example.de"));

        Assert.NotEqual(lokalId, wirtId);
        var nachEmail = await konten.LadenNachEmailAsync("gleich@example.de");
        Assert.NotNull(nachEmail);
        Assert.Equal(lokalId, nachEmail!.KontoId);

        var externRepository = new KontoExternRepository(new MysDb(ConnectionString()));
        await externRepository.VerknuepfenAsync(wirtId, "buergerlobby", "ext-42");
        var verknuepft = await externRepository.LadenNachQuelleUndKennungAsync("buergerlobby", "ext-42");
        Assert.NotNull(verknuepft);
        Assert.Equal(wirtId, verknuepft!.KontoId);

        // Doppelte aktive Zuordnung derselben externen Kennung wird abgewiesen.
        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => externRepository.VerknuepfenAsync(lokalId, "buergerlobby", "ext-42"));
        Assert.Equal("23505", exception.SqlState);
    }

    [Fact]
    public async Task RollenWerdenVergebenUndGelesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(new MysDb(ConnectionString()));
        var kontoId = await konten.AnlegenAsync(LokalesKonto(ortId));

        var rollen = new RolleRepository(new MysDb(ConnectionString()));
        var moderatorId = await rollen.AnlegenAsync("moderator", "Moderation");
        var hueterId = await rollen.AnlegenAsync("hueter", "Hueter");
        await rollen.ZuordnenAsync(kontoId, moderatorId);
        await rollen.ZuordnenAsync(kontoId, hueterId);

        var liste = await rollen.RollenJeKontoAsync(kontoId);
        Assert.Equal(2, liste.Count);
        Assert.Equal("hueter", liste[0].Name);
        Assert.Equal("moderator", liste[1].Name);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => rollen.AnlegenAsync("moderator"));
        Assert.Equal("23505", exception.SqlState);
    }
}
