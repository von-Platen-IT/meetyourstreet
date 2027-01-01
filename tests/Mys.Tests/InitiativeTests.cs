using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class InitiativeTests
{
    static InitiativeTests()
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

    private static async Task BeitragVeroeffentlichenAsync(Guid beitragId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET zustand = 'veroeffentlicht',
                veroeffentlichungs_status = 'veroeffentlicht',
                veroeffentlicht_am = @Jetzt
            WHERE beitrag_id = @Id;
            """, new { Id = beitragId, Jetzt = DateTimeOffset.UtcNow });
    }

    private static InitiativeAblaeufe InitiativeAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new InitiativeAblaeufe(
            new InitiativeRepository(db, new GespraechRepository(db)),
            new BeitragRepository(db),
            new GespraechRepository(db));
    }

    private static ZusageAblaeufe ZusageAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new ZusageAblaeufe(new ZusageRepository(db), new BeitragRepository(db));
    }

    private static async Task<(Guid OrtId, Guid A, Guid B, Guid C, Guid BeitragId)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var a = await KontoAnlegenAsync(ortId, "anna@example.de");
        var b = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var c = await KontoAnlegenAsync(ortId, "carla@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, a);
        await BeitragVeroeffentlichenAsync(beitragId);
        return (ortId, a, b, c, beitragId);
    }

    [Fact]
    public async Task SchemaEnthaeltInitiativeUndMitgliedMitSpalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        foreach (var tabelle in new[] { "initiative", "initiative_mitglied" })
        {
            var gefunden = await connection.ExecuteScalarAsync<string?>(
                "SELECT to_regclass(@Name)::text;", new { Name = "public." + tabelle });
            Assert.Equal(tabelle, gefunden);
        }

        var erwartet = new Dictionary<string, string[]>
        {
            ["initiative"] = new[]
            {
                "initiative_id", "ursprung_beitrag_id", "titel", "ziel", "zustand",
                "leitung_konto_id", "erstellt_am", "abgeschlossen_am", "geschlossen_am",
                "ergebnis_beitrag_id"
            },
            ["initiative_mitglied"] = new[]
            {
                "initiative_id", "konto_id", "rolle", "gueltig_von", "gueltig_bis",
                "ausgetreten_am", "beitritt_am"
            }
        };

        foreach (var (tabelle, spalten) in erwartet)
        {
            var vorhanden = (await connection.QueryAsync<string>(
                "SELECT column_name FROM information_schema.columns WHERE table_name = @Tabelle;",
                new { Tabelle = tabelle })).ToHashSet();
            Assert.Equal(spalten.OrderBy(x => x), vorhanden.OrderBy(x => x));
        }
    }

    [Fact]
    public async Task GespraechInitiativeIdHatFremdschluessel()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var anzahl = await connection.ExecuteScalarAsync<long>(
            """
            SELECT count(*)
            FROM pg_constraint c
            JOIN pg_class t ON t.oid = c.conrelid
            JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY(c.conkey)
            WHERE t.relname = 'gespraech'
              AND c.contype = 'f'
              AND a.attname = 'initiative_id';
            """);
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task DoppelteAktiveMitgliedschaftWirdVonDerDatenbankAbgewiesen()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var gegruendet = await ablauf.GruendenAsync(beitragId, a);
        var initiativeId = gegruendet.InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var jetzt = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO initiative_mitglied (initiative_id, konto_id, rolle, gueltig_von, beitritt_am)
            VALUES (@InitiativeId, @KontoId, 'mitglied', @Jetzt, @Jetzt);
            """, new { InitiativeId = initiativeId, KontoId = b, Jetzt = jetzt }));
    }

    [Fact]
    public async Task GruendenAusEigenemVeroeffentlichtenBeitrag()
    {
        var (_, a, _, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();

        var ergebnis = await ablauf.GruendenAsync(beitragId, a);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, ergebnis.Status);
        Assert.True(ergebnis.Neu);
        Assert.NotNull(ergebnis.InitiativeId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();

        var initiative = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = ergebnis.InitiativeId });
        Assert.Equal(beitragId, initiative.UrsprungBeitragId);
        Assert.Equal(a, initiative.LeitungKontoId);
        Assert.Equal(InitiativeRegeln.ZustandAktiv, initiative.Zustand);
        Assert.True(InitiativeRegeln.TitelZielGueltig(initiative.Titel, initiative.Ziel));

        var mitglieder = await connection.QueryAsync<InitiativeMitgliedEintrag>(
            "SELECT * FROM initiative_mitglied WHERE initiative_id = @Id;", new { Id = ergebnis.InitiativeId });
        var liste = mitglieder.ToList();
        Assert.Single(liste);
        Assert.Equal(a, liste[0].KontoId);
        Assert.Equal(InitiativeRegeln.RolleLeitung, liste[0].Rolle);
        Assert.Null(liste[0].GueltigBis);

        var gespraeche = await connection.QueryAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE initiative_id = @Id;", new { Id = ergebnis.InitiativeId });
        var raeume = gespraeche.ToList();
        Assert.Single(raeume);
        Assert.Equal(PrivatRegeln.GespraechArtGruppe, raeume[0].Art);
        Assert.Equal(PrivatRegeln.GespraechAktiv, raeume[0].Zustand);

        var teilnehmer = await connection.QueryAsync<GespraechTeilnehmerEintrag>(
            "SELECT * FROM gespraech_teilnehmer WHERE gespraech_id = @Id;", new { Id = raeume[0].GespraechId });
        var tn = teilnehmer.ToList();
        Assert.Single(tn);
        Assert.Equal(a, tn[0].KontoId);
        Assert.Equal(PrivatRegeln.RolleLeitung, tn[0].Rolle);
    }

    [Fact]
    public async Task GruendenFremderBeitragAbgewiesen()
    {
        var (_, _, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();

        var ergebnis = await ablauf.GruendenAsync(beitragId, b);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, ergebnis.Status);
        Assert.Null(ergebnis.InitiativeId);
    }

    [Fact]
    public async Task GruendenUnveroeffentlichterBeitragAbgewiesen()
    {
        var (ortId, a, _, _, _) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var entwurfId = await BeitragAnlegenAsync(ortId, a);

        var ergebnis = await ablauf.GruendenAsync(entwurfId, a);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, ergebnis.Status);
        Assert.Null(ergebnis.InitiativeId);
    }

    [Fact]
    public async Task GruendenZweiterAufrufLiefertDieselbeInitiative()
    {
        var (_, a, _, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();

        var erste = await ablauf.GruendenAsync(beitragId, a);
        var zweite = await ablauf.GruendenAsync(beitragId, a);

        Assert.Equal(InitiativeAblaufStatus.Erfolg, zweite.Status);
        Assert.False(zweite.Neu);
        Assert.Equal(erste.InitiativeId, zweite.InitiativeId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative WHERE ursprung_beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task BeitretenErsteMitgliedschaftNeuUndDoppeltKeineZweiteAktiveZeile()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;

        var erste = await ablauf.BeitretenAsync(initiativeId, b);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, erste.Status);
        Assert.True(erste.Neu);

        var zweite = await ablauf.BeitretenAsync(initiativeId, b);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, zweite.Status);
        Assert.False(zweite.Neu);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var aktive = await connection.ExecuteScalarAsync<long>(
            """
            SELECT count(*) FROM initiative_mitglied
            WHERE initiative_id = @Id AND konto_id = @Konto AND gueltig_bis IS NULL;
            """, new { Id = initiativeId, Konto = b });
        Assert.Equal(1, aktive);
    }

    [Fact]
    public async Task BeitretenAbgeschlossenOderGeschlossenAbgewiesen()
    {
        var (_, a, b, c, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;

        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.AbschliessenAsync(initiativeId, a)).Status);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.SchliessenAsync(initiativeId, a)).Status);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, (await ablauf.BeitretenAsync(initiativeId, c)).Status);
    }

    [Fact]
    public async Task AustretenSetztGueltigBisUndBeendetGruppenteilnahme()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        var jetzt = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        var austritt = await ablauf.AustretenAsync(initiativeId, b, jetzt);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, austritt.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var mitglied = await connection.QuerySingleAsync<InitiativeMitgliedEintrag>(
            """
            SELECT * FROM initiative_mitglied
            WHERE initiative_id = @Id AND konto_id = @Konto AND gueltig_bis IS NULL;
            """.Replace("gueltig_bis IS NULL", "gueltig_bis IS NOT NULL"),
            new { Id = initiativeId, Konto = b });
        Assert.Equal(jetzt, mitglied.GueltigBis);
        Assert.Equal(jetzt, mitglied.AusgetretenAm);

        var raum = await connection.QuerySingleAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE initiative_id = @Id;", new { Id = initiativeId });
        var teilnahme = await connection.QuerySingleAsync<GespraechTeilnehmerEintrag>(
            """
            SELECT * FROM gespraech_teilnehmer
            WHERE gespraech_id = @GespraechId AND konto_id = @Konto;
            """, new { GespraechId = raum.GespraechId, Konto = b });
        Assert.Equal(jetzt, teilnahme.GueltigBis);
        Assert.Equal(jetzt, teilnahme.AusgetretenAm);
    }

    [Fact]
    public async Task ErneuterBeitrittNachAustrittNeueZeileAlteBleibt()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;

        var t1 = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b, t1)).Status);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.AustretenAsync(initiativeId, b, t2)).Status);
        var erneut = await ablauf.BeitretenAsync(initiativeId, b, t3);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, erneut.Status);
        Assert.True(erneut.Neu);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeilen = (await connection.QueryAsync<InitiativeMitgliedEintrag>(
            """
            SELECT * FROM initiative_mitglied
            WHERE initiative_id = @Id AND konto_id = @Konto
            ORDER BY gueltig_von ASC;
            """, new { Id = initiativeId, Konto = b })).ToList();
        Assert.Equal(2, zeilen.Count);
        Assert.Equal(t1, zeilen[0].GueltigVon);
        Assert.Equal(t2, zeilen[0].GueltigBis);
        Assert.Equal(t3, zeilen[1].GueltigVon);
        Assert.Null(zeilen[1].GueltigBis);
    }

    [Fact]
    public async Task AbschlussNurLeitungUndBleibtAuffindbar()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        // Ein Mitglied darf nicht abschliessen.
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, (await ablauf.AbschliessenAsync(initiativeId, b)).Status);

        var jetzt = new DateTimeOffset(2026, 12, 26, 13, 0, 0, TimeSpan.Zero);
        var abschluss = await ablauf.AbschliessenAsync(initiativeId, a, jetzt: jetzt);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, abschluss.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal(InitiativeRegeln.ZustandAbgeschlossen, zeile.Zustand);
        Assert.Equal(jetzt, zeile.AbgeschlossenAm);

        var repository = new InitiativeRepository(new MysDb(ConnectionString()), new GespraechRepository(new MysDb(ConnectionString())));
        var liste = await repository.ListeAktiverAsync();
        Assert.Contains(liste, i => i.InitiativeId == initiativeId);
    }

    [Fact]
    public async Task AbschlussMitErgebnisbeitragNurEigenerVeroeffentlichter()
    {
        var (ortId, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;

        var fremderBeitrag = await BeitragAnlegenAsync(ortId, b);
        await BeitragVeroeffentlichenAsync(fremderBeitrag);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen,
            (await ablauf.AbschliessenAsync(initiativeId, a, fremderBeitrag)).Status);

        var entwurf = await BeitragAnlegenAsync(ortId, a);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen,
            (await ablauf.AbschliessenAsync(initiativeId, a, entwurf)).Status);

        var ergebnisBeitrag = await BeitragAnlegenAsync(ortId, a);
        await BeitragVeroeffentlichenAsync(ergebnisBeitrag);
        var abschluss = await ablauf.AbschliessenAsync(initiativeId, a, ergebnisBeitrag);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, abschluss.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal(ergebnisBeitrag, zeile.ErgebnisBeitragId);
    }

    [Fact]
    public async Task WeiterfuehrenNurLeitungAbgeschlossenZuAktiv()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.AbschliessenAsync(initiativeId, a)).Status);

        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, (await ablauf.WeiterfuehrenAsync(initiativeId, b)).Status);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.WeiterfuehrenAsync(initiativeId, a)).Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal(InitiativeRegeln.ZustandAktiv, zeile.Zustand);
        Assert.Null(zeile.AbgeschlossenAm);
    }

    [Fact]
    public async Task SchliessenBeendetAlleMitgliedschaftenUndGruppenraum()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        Assert.Equal(InitiativeAblaufStatus.Abgewiesen, (await ablauf.SchliessenAsync(initiativeId, b)).Status);

        var jetzt = new DateTimeOffset(2026, 12, 26, 14, 0, 0, TimeSpan.Zero);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.SchliessenAsync(initiativeId, a, jetzt)).Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal(InitiativeRegeln.ZustandGeschlossen, zeile.Zustand);
        Assert.Equal(jetzt, zeile.GeschlossenAm);

        var aktiveMitglieder = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative_mitglied WHERE initiative_id = @Id AND gueltig_bis IS NULL;",
            new { Id = initiativeId });
        Assert.Equal(0, aktiveMitglieder);

        var raum = await connection.QuerySingleAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal(PrivatRegeln.GespraechBeendet, raum.Zustand);
        Assert.Equal(jetzt, raum.BeendetAm);

        var aktiveTeilnehmer = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech_teilnehmer WHERE gespraech_id = @Id AND gueltig_bis IS NULL;",
            new { Id = raum.GespraechId });
        Assert.Equal(0, aktiveTeilnehmer);
    }

    [Fact]
    public async Task TitelZielAendernNurLeitungUndNichtLeer()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = InitiativeAblaeufe();
        var initiativeId = (await ablauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;
        Assert.Equal(InitiativeAblaufStatus.Erfolg, (await ablauf.BeitretenAsync(initiativeId, b)).Status);

        Assert.Equal(InitiativeAblaufStatus.Abgewiesen,
            (await ablauf.TitelZielAendernAsync(initiativeId, b, "Neu", "Ziel")).Status);
        Assert.Equal(InitiativeAblaufStatus.Abgewiesen,
            (await ablauf.TitelZielAendernAsync(initiativeId, a, " ", "Ziel")).Status);
        Assert.Equal(InitiativeAblaufStatus.Erfolg,
            (await ablauf.TitelZielAendernAsync(initiativeId, a, "Neuer Titel", "Neues Ziel")).Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
        Assert.Equal("Neuer Titel", zeile.Titel);
        Assert.Equal("Neues Ziel", zeile.Ziel);
    }

    [Fact]
    public async Task ZusageOeffnetWederMitgliedschaftNochGruppenraum()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var initiativeAblauf = InitiativeAblaeufe();
        var zusageAblauf = ZusageAblaeufe();
        var initiativeId = (await initiativeAblauf.GruendenAsync(beitragId, a)).InitiativeId!.Value;

        Assert.Equal(ZusageAblaufStatus.Erfolg, (await zusageAblauf.ZusagenAsync(beitragId, b)).Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var mitgliedschaften = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM initiative_mitglied WHERE initiative_id = @Id AND konto_id = @Konto;",
            new { Id = initiativeId, Konto = b });
        Assert.Equal(0, mitgliedschaften);

        var raum = await connection.QuerySingleAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE initiative_id = @Id;", new { Id = initiativeId });
        var teilnahmen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech_teilnehmer WHERE gespraech_id = @Id AND konto_id = @Konto;",
            new { Id = raum.GespraechId, Konto = b });
        Assert.Equal(0, teilnahmen);

        var repository = new InitiativeRepository(new MysDb(ConnectionString()), new GespraechRepository(new MysDb(ConnectionString())));
        var aktiv = await repository.AktivesMitgliedAsync(initiativeId, b);
        Assert.Null(aktiv);
        Assert.False(InitiativeRegeln.DarfLesenUndSchreiben(InitiativeRegeln.ZustandAktiv, aktiv is not null));
    }

    [Fact]
    public void InitiativeAblaeufeNutzenKeinenRwiZugriff()
    {
        // Das Repository bleibt ohne RWI. Die Ablaeufe geben seit MYS-13-07 nur
        // chat_teilnehmer ueber RwiVerhaeltnisAblaeufe hinaus, nie direkt IRwiZugriff/IRwiVerhaeltnisse.
        var repositoryFelder = typeof(InitiativeRepository)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(repositoryFelder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));

        var ablaufFelder = typeof(InitiativeAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.All(ablaufFelder, f => Assert.Equal(typeof(RwiVerhaeltnisAblaeufe), f.FieldType));
    }
}
