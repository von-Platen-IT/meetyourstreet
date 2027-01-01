using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class TerminwahlDatenhaltungTests
{
    static TerminwahlDatenhaltungTests()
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

    private static TerminwahlRepository Repository() => new(new MysDb(ConnectionString()));

    private static async Task<(Guid InitiativeId, Guid Leitung, Guid Mitglied)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var leitung = await KontoAnlegenAsync(ortId, "anna@example.de");
        var mitglied = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, leitung);
        await BeitragVeroeffentlichenAsync(beitragId);

        var db = new MysDb(ConnectionString());
        var ablauf = new InitiativeAblaeufe(
            new InitiativeRepository(db, new GespraechRepository(db)),
            new BeitragRepository(db),
            new GespraechRepository(db));
        var gegruendet = await ablauf.GruendenAsync(beitragId, leitung);
        var initiativeId = gegruendet.InitiativeId!.Value;
        await ablauf.BeitretenAsync(initiativeId, mitglied);
        return (initiativeId, leitung, mitglied);
    }

    private static TerminwahlVorschlagEintrag NeuerVorschlag(
        Guid terminwahlId,
        DateTimeOffset beginn,
        DateTimeOffset ende)
    {
        return new TerminwahlVorschlagEintrag
        {
            TerminwahlId = terminwahlId,
            BeginnAm = beginn,
            EndeAm = ende,
            Zeitzone = "Europe/Berlin",
            ErstelltAm = DateTimeOffset.UtcNow
        };
    }

    [Fact]
    public async Task SchemaEnthaeltTerminwahlTabellenMitSpalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var erwartet = new Dictionary<string, string[]>
        {
            ["terminwahl"] = new[]
            {
                "terminwahl_id", "initiative_id", "zustand", "erstellt_am", "bestaetigt_am",
                "gewaehlter_vorschlag_id"
            },
            ["terminwahl_vorschlag"] = new[]
            {
                "vorschlag_id", "terminwahl_id", "beginn_am", "ende_am", "zeitzone", "erstellt_am"
            },
            ["terminwahl_stimme"] = new[]
            {
                "vorschlag_id", "konto_id", "stimme", "gestimmt_am", "geaendert_am"
            },
            ["termin_freigabe"] = new[]
            {
                "freigabe_id", "terminwahl_id", "termin_id", "freigegeben_am",
                "freigegeben_von_konto_id", "vorschau_bestaetigt_am"
            }
        };

        foreach (var (tabelle, spalten) in erwartet)
        {
            var gefunden = await connection.ExecuteScalarAsync<string?>(
                "SELECT to_regclass(@Name)::text;", new { Name = "public." + tabelle });
            Assert.Equal(tabelle, gefunden);

            var vorhanden = (await connection.QueryAsync<string>(
                "SELECT column_name FROM information_schema.columns WHERE table_name = @Tabelle;",
                new { Tabelle = tabelle })).ToHashSet();
            Assert.Equal(spalten.OrderBy(x => x), vorhanden.OrderBy(x => x));
        }
    }

    [Fact]
    public async Task WahlAnlegenUndLesenLiefertGleicheWahl()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        var repository = Repository();
        var erstellt = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);

        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = erstellt
        });
        var gelesen = await repository.WahlLesenAsync(terminwahlId);

        Assert.NotNull(gelesen);
        Assert.Equal(terminwahlId, gelesen!.TerminwahlId);
        Assert.Equal(initiativeId, gelesen.InitiativeId);
        Assert.Equal(TerminwahlRegeln.ZustandOffen, gelesen.Zustand);
        Assert.Equal(erstellt, gelesen.ErstelltAm);
        Assert.Null(gelesen.BestaetigtAm);
        Assert.Null(gelesen.GewaehlterVorschlagId);
        Assert.Null(await repository.WahlLesenAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task WahlZurInitiativeLiefertJuengsteWahl()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        var repository = Repository();

        var aelter = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandVerworfen,
            ErstelltAm = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero)
        });
        var juenger = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero)
        });

        var gelesen = await repository.WahlZurInitiativeAsync(initiativeId);
        Assert.NotNull(gelesen);
        Assert.Equal(juenger, gelesen!.TerminwahlId);
        Assert.NotEqual(aelter, gelesen.TerminwahlId);
        Assert.Null(await repository.WahlZurInitiativeAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task VorschlaegeWerdenNachBeginnDannIdSortiertGelesen()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        var repository = Repository();
        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });

        var spaet = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 3, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 3, 18, 0, 0, TimeSpan.Zero)));
        var frueh = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero)));

        var liste = await repository.VorschlaegeAsync(terminwahlId);
        Assert.Equal(2, liste.Count);
        Assert.Equal(frueh, liste[0].VorschlagId);
        Assert.Equal(spaet, liste[1].VorschlagId);

        var gelesen = await repository.VorschlagLesenAsync(frueh);
        Assert.NotNull(gelesen);
        Assert.Equal(terminwahlId, gelesen!.TerminwahlId);
        Assert.Equal("Europe/Berlin", gelesen.Zeitzone);
        Assert.Null(await repository.VorschlagLesenAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ZweiteStimmeUeberschreibtUndBehaeltGestimmtAm()
    {
        var (initiativeId, _, mitglied) = await VorbereitenAsync();
        var repository = Repository();
        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
        var vorschlagId = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero)));

        var erste = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var zweite = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero);
        Assert.True(await repository.StimmeSetzenAsync(vorschlagId, mitglied, TerminwahlRegeln.StimmeJa, erste));
        Assert.True(await repository.StimmeSetzenAsync(vorschlagId, mitglied, TerminwahlRegeln.StimmeNein, zweite));

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeilen = (await connection.QueryAsync<TerminwahlStimmeEintrag>(
            "SELECT * FROM terminwahl_stimme WHERE vorschlag_id = @VorschlagId AND konto_id = @KontoId;",
            new { VorschlagId = vorschlagId, KontoId = mitglied })).ToList();

        Assert.Single(zeilen);
        Assert.Equal(TerminwahlRegeln.StimmeNein, zeilen[0].Stimme);
        Assert.Equal(erste, zeilen[0].GestimmtAm);
        Assert.Equal(zweite, zeilen[0].GeaendertAm);
    }

    [Fact]
    public async Task SummenZaehlenJaUndNeinJeVorschlag()
    {
        var (initiativeId, leitung, mitglied) = await VorbereitenAsync();
        var repository = Repository();
        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
        var vorschlagA = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero)));
        var vorschlagB = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 2, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 2, 18, 0, 0, TimeSpan.Zero)));

        var jetzt = DateTimeOffset.UtcNow;
        await repository.StimmeSetzenAsync(vorschlagA, leitung, TerminwahlRegeln.StimmeJa, jetzt);
        await repository.StimmeSetzenAsync(vorschlagA, mitglied, TerminwahlRegeln.StimmeNein, jetzt);
        await repository.StimmeSetzenAsync(vorschlagB, mitglied, TerminwahlRegeln.StimmeJa, jetzt);

        var summen = await repository.SummenAsync(terminwahlId);
        Assert.Equal(2, summen.Count);
        var a = summen.Single(x => x.VorschlagId == vorschlagA);
        var b = summen.Single(x => x.VorschlagId == vorschlagB);
        Assert.Equal(1, a.Ja);
        Assert.Equal(1, a.Nein);
        Assert.Equal(1, b.Ja);
        Assert.Equal(0, b.Nein);
    }

    [Fact]
    public async Task BestaetigenUndVerwerfenSetzenZustand()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        var repository = Repository();
        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
        var vorschlagId = await repository.VorschlagAnlegenAsync(NeuerVorschlag(
            terminwahlId,
            new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero)));

        var bestaetigtAm = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        Assert.True(await repository.BestaetigenAsync(terminwahlId, vorschlagId, bestaetigtAm));
        var gelesen = await repository.WahlLesenAsync(terminwahlId);
        Assert.NotNull(gelesen);
        Assert.Equal(TerminwahlRegeln.ZustandBestaetigt, gelesen!.Zustand);
        Assert.Equal(bestaetigtAm, gelesen.BestaetigtAm);
        Assert.Equal(vorschlagId, gelesen.GewaehlterVorschlagId);

        var zweite = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
        Assert.True(await repository.VerwerfenAsync(zweite, DateTimeOffset.UtcNow));
        var verworfen = await repository.WahlLesenAsync(zweite);
        Assert.Equal(TerminwahlRegeln.ZustandVerworfen, verworfen!.Zustand);
    }

    [Fact]
    public async Task TabellenregelBestaetigtBrauchtVorschlag()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();

        var fehler = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO terminwahl (initiative_id, zustand, erstellt_am, bestaetigt_am, gewaehlter_vorschlag_id)
            VALUES (@InitiativeId, 'bestaetigt', @Jetzt, @Jetzt, NULL);
            """, new { InitiativeId = initiativeId, Jetzt = DateTimeOffset.UtcNow }));
        Assert.Equal(PostgresErrorCodes.CheckViolation, fehler.SqlState);
    }

    [Fact]
    public async Task TabellenregelEndeNachBeginn()
    {
        var (initiativeId, _, _) = await VorbereitenAsync();
        var repository = Repository();
        var terminwahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var fehler = await Assert.ThrowsAsync<PostgresException>(() => connection.ExecuteAsync(
            """
            INSERT INTO terminwahl_vorschlag (terminwahl_id, beginn_am, ende_am, zeitzone, erstellt_am)
            VALUES (@TerminwahlId, @Beginn, @Beginn, 'Europe/Berlin', @Jetzt);
            """, new { TerminwahlId = terminwahlId, Beginn = beginn, Jetzt = DateTimeOffset.UtcNow }));
        Assert.Equal(PostgresErrorCodes.CheckViolation, fehler.SqlState);
    }

    [Fact]
    public void RegelnPruefenStimmeVorschlagUndZustaende()
    {
        Assert.True(TerminwahlRegeln.IstStimmeGueltig("ja"));
        Assert.True(TerminwahlRegeln.IstStimmeGueltig("nein"));
        Assert.False(TerminwahlRegeln.IstStimmeGueltig("vielleicht"));
        Assert.False(TerminwahlRegeln.IstStimmeGueltig(null));

        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        Assert.True(TerminwahlRegeln.IstVorschlagGueltig("Europe/Berlin", beginn, beginn.AddHours(1)));
        Assert.False(TerminwahlRegeln.IstVorschlagGueltig("Europe/Berlin", beginn, beginn));
        Assert.False(TerminwahlRegeln.IstVorschlagGueltig("Mars/Base", beginn, beginn.AddHours(1)));

        Assert.True(TerminwahlRegeln.NimmtStimmenAn(TerminwahlRegeln.ZustandOffen));
        Assert.False(TerminwahlRegeln.NimmtStimmenAn(TerminwahlRegeln.ZustandBestaetigt));
        Assert.False(TerminwahlRegeln.NimmtStimmenAn(TerminwahlRegeln.ZustandVerworfen));
        Assert.True(TerminwahlRegeln.KannBestaetigen(TerminwahlRegeln.ZustandOffen));
        Assert.False(TerminwahlRegeln.KannBestaetigen(TerminwahlRegeln.ZustandBestaetigt));
        Assert.False(TerminwahlRegeln.KannBestaetigen(TerminwahlRegeln.ZustandVerworfen));
        Assert.Equal(2, TerminwahlRegeln.MinVorschlaege);
    }
}
