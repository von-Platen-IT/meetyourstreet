using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class ModerationsTests
{
    static ModerationsTests()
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
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitBestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task<Guid> BeitragAnlegenAsync(Guid ortId, Guid kontoId)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static async Task<Guid> ModeratorRolleAnlegenAsync(Guid kontoId, DateTimeOffset? gueltigBis = null)
    {
        var repository = new RolleRepository(new MysDb(ConnectionString()));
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
        if (gueltigBis is not null)
        {
            await using var connection = new NpgsqlConnection(ConnectionString());
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto_rolle SET gueltig_bis = @Bis WHERE konto_id = @KontoId AND rolle_id = @RolleId;",
                new { Bis = gueltigBis.Value, KontoId = kontoId, RolleId = rolleId });
        }

        return rolleId;
    }

    private static ModerationsAblaeufe ModerationsAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        var kontoAblaeufe = new KontoAblaeufe(
            new KontoRepository(db),
            new SitzungRepository(db),
            new BestaetigungRepository(db),
            new KeinVersandNaht());
        return new ModerationsAblaeufe(
            new MeldungRepository(db),
            new ModerationsRepository(db),
            new RolleRepository(db),
            kontoAblaeufe);
    }

    private static async Task<(Guid OrtId, Guid Melder, Guid Verfasser, Guid Moderator, Guid BeitragId, Guid MeldungId)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var melder = await KontoAnlegenAsync(ortId, "anna@example.de");
        var verfasser = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var moderator = await KontoAnlegenAsync(ortId, "moderator@example.de");
        await ModeratorRolleAnlegenAsync(moderator);
        var beitragId = await BeitragAnlegenAsync(ortId, verfasser);

        var meldungAblaeufe = new MeldungAblaeufe(new MeldungRepository(new MysDb(ConnectionString())));
        var gemeldet = await meldungAblaeufe.MeldenAsync(
            melder, MeldeRegeln.ZielArtBeitrag, beitragId, "Beleidigend");
        return (ortId, melder, verfasser, moderator, beitragId, gemeldet.MeldungId!.Value);
    }

    [Fact]
    public async Task SehenLiefertMeldungNurFuerAktivenModerator()
    {
        var (ortId, melder, _, moderator, beitragId, meldungId) = await VorbereitenAsync();
        var ablauf = ModerationsAblaeufe();

        var sicht = await ablauf.SeenAsync(meldungId, moderator);
        Assert.Equal(ModerationsAblaufStatus.Erfolg, sicht.Status);
        Assert.NotNull(sicht.Meldung);
        Assert.Equal("Beleidigend", sicht.Meldung!.Grund);
        Assert.Equal(melder, sicht.Meldung.MelderKontoId);
        Assert.Equal(MeldeRegeln.ZielArtBeitrag, sicht.Meldung.ZielArt);
        Assert.Equal(beitragId, sicht.Meldung.ZielId);
        Assert.Equal(MeldeRegeln.MeldungOffen, sicht.Meldung.Zustand);
        Assert.NotEqual(default, sicht.Meldung.ErstelltAm);

        // Ein Konto ohne aktive Rolle moderator wird abgewiesen.
        var ohneRolle = await ablauf.SeenAsync(meldungId, melder);
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, ohneRolle.Status);
        Assert.Null(ohneRolle.Meldung);

        // Eine abgelaufene Rollenzuordnung zaehlt nicht.
        var abgelaufen = await KontoAnlegenAsync(ortId, "alt@example.de");
        await ModeratorRolleAnlegenAsync(abgelaufen, DateTimeOffset.UtcNow.AddMinutes(-1));
        var mitAbgelaufenerRolle = await ablauf.SeenAsync(meldungId, abgelaufen);
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, mitAbgelaufenerRolle.Status);
        Assert.Null(mitAbgelaufenerRolle.Meldung);
    }

    [Fact]
    public async Task EntscheidenNurDurchModeratorUndGenauEineZeile()
    {
        var (_, melder, _, moderator, _, meldungId) = await VorbereitenAsync();
        var ablauf = ModerationsAblaeufe();

        // Nicht-Moderator wird abgewiesen.
        var ohneRecht = await ablauf.EntscheidenAsync(meldungId, melder, ModerationsRegeln.EntscheidungAusblenden, "Grund");
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, ohneRecht.Status);

        // Unbekannte Entscheidung und fehlende Begruendung werden abgewiesen.
        var falscheEntscheidung = await ablauf.EntscheidenAsync(meldungId, moderator, "loeschen", "Grund");
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, falscheEntscheidung.Status);

        var ohneBegruendung = await ablauf.EntscheidenAsync(meldungId, moderator, ModerationsRegeln.EntscheidungAusblenden, "   ");
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, ohneBegruendung.Status);

        var entschieden = await ablauf.EntscheidenAsync(
            meldungId, moderator, ModerationsRegeln.EntscheidungAusblenden, "Beleidigung bestaetigt");
        Assert.Equal(ModerationsAblaufStatus.Erfolg, entschieden.Status);
        Assert.NotNull(entschieden.EntscheidungId);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<(string Zustand, string? Entscheidung, Guid? Von, DateTimeOffset? Am)>(
                "SELECT zustand, entscheidung, entschieden_von_konto_id, entschieden_am FROM meldung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(MeldeRegeln.MeldungEntschieden, zeile.Zustand);
            Assert.Equal(ModerationsRegeln.EntscheidungAusblenden, zeile.Entscheidung);
            Assert.Equal(moderator, zeile.Von);
            Assert.NotNull(zeile.Am);

            var anzahl = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM moderationsentscheidung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(1, anzahl);

            var entscheidung = await connection.QuerySingleAsync<(Guid Moderator, string Entscheidung, string Begruendung)>(
                "SELECT moderator_konto_id, entscheidung, begruendung FROM moderationsentscheidung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(moderator, entscheidung.Moderator);
            Assert.Equal(ModerationsRegeln.EntscheidungAusblenden, entscheidung.Entscheidung);
            Assert.Equal("Beleidigung bestaetigt", entscheidung.Begruendung);
        }

        // Ein zweiter Entscheid ist abgewiesen und erzeugt keine zweite Zeile.
        var nochmal = await ablauf.EntscheidenAsync(
            meldungId, moderator, ModerationsRegeln.EntscheidungKeineMassnahme, "Doch nichts");
        Assert.Equal(ModerationsAblaufStatus.Abgewiesen, nochmal.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var anzahl = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM moderationsentscheidung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(1, anzahl);
        }
    }

    [Fact]
    public async Task SperrenSperrtBetroffenesKontoUndWiderruftSitzungen()
    {
        var (_, _, verfasser, moderator, _, meldungId) = await VorbereitenAsync();
        var ablauf = ModerationsAblaeufe();

        var db = new MysDb(ConnectionString());
        var sitzungen = new SitzungRepository(db);
        var sitzung = await sitzungen.AnlegenAsync(
            verfasser, "sitzungsschluessel-1", "geraet-1", DateTimeOffset.UtcNow.AddDays(1));

        var entschieden = await ablauf.EntscheidenAsync(
            meldungId, moderator, ModerationsRegeln.EntscheidungSperren, "Schwere Beleidigung");
        Assert.Equal(ModerationsAblaufStatus.Erfolg, entschieden.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var konto = await connection.QuerySingleAsync<(string Zustand, DateTimeOffset? GesperrtAm, string? Sperrgrund)>(
                "SELECT zustand, gesperrt_am, sperrgrund FROM konto WHERE konto_id = @Id;",
                new { Id = verfasser });
            Assert.Equal(KontoRegeln.ZustandGesperrt, konto.Zustand);
            Assert.NotNull(konto.GesperrtAm);
            Assert.False(string.IsNullOrWhiteSpace(konto.Sperrgrund));

            var sitzungZeile = await connection.QuerySingleAsync<(DateTimeOffset? WiderrufenAm, string? Grund)>(
                "SELECT widerrufen_am, widerrufen_grund FROM sitzung WHERE sitzung_id = @Id;",
                new { Id = sitzung.SitzungId });
            Assert.NotNull(sitzungZeile.WiderrufenAm);
            Assert.Equal(KontoRegeln.WiderrufSperre, sitzungZeile.Grund);
        }
    }

    [Fact]
    public void ModerationsAblaeufeNutzenKeinenRwiZugriff()
    {
        var felder = typeof(ModerationsAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
    }
}
