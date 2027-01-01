using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class TerminwahlAblaeufeTests
{
    static TerminwahlAblaeufeTests()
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

    private static TerminwahlAblaeufe Ablaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new TerminwahlAblaeufe(
            new TerminwahlRepository(db),
            new InitiativeRepository(db, new GespraechRepository(db)));
    }

    private static InitiativeAblaeufe InitiativeAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new InitiativeAblaeufe(
            new InitiativeRepository(db, new GespraechRepository(db)),
            new BeitragRepository(db),
            new GespraechRepository(db));
    }

    private static async Task<(Guid InitiativeId, Guid Leitung, Guid Mitglied, Guid Fremd)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var leitung = await KontoAnlegenAsync(ortId, "anna@example.de");
        var mitglied = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var fremd = await KontoAnlegenAsync(ortId, "carla@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, leitung);
        await BeitragVeroeffentlichenAsync(beitragId);

        var initiative = InitiativeAblaeufe();
        var gegruendet = await initiative.GruendenAsync(beitragId, leitung);
        var initiativeId = gegruendet.InitiativeId!.Value;
        await initiative.BeitretenAsync(initiativeId, mitglied);
        return (initiativeId, leitung, mitglied, fremd);
    }

    private static IReadOnlyList<(DateTimeOffset Beginn, DateTimeOffset Ende, string Zeitzone)> ZweiVorschlaege()
    {
        return new[]
        {
            (new DateTimeOffset(2026, 7, 2, 16, 0, 0, TimeSpan.Zero),
             new DateTimeOffset(2026, 7, 2, 18, 0, 0, TimeSpan.Zero), "Europe/Berlin"),
            (new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
             new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero), "Europe/Berlin")
        };
    }

    private static async Task<(Guid TerminwahlId, Guid VorschlagA, Guid VorschlagB)> WahlMitVorschlaegenAsync(
        Guid initiativeId,
        Guid leitung)
    {
        var ablauf = Ablaeufe();
        var ergebnis = await ablauf.VorschlaegeAnlegenAsync(initiativeId, leitung, ZweiVorschlaege());
        Assert.Null(ergebnis.Fehler);
        var terminwahlId = ergebnis.TerminwahlId!.Value;
        var vorschlaege = await new TerminwahlRepository(new MysDb(ConnectionString())).VorschlaegeAsync(terminwahlId);
        return (terminwahlId, vorschlaege[0].VorschlagId, vorschlaege[1].VorschlagId);
    }

    private static async Task<(Guid WahlId, Guid VorschlagId)> FremdeWahlAsync(Guid initiativeId)
    {
        var repository = new TerminwahlRepository(new MysDb(ConnectionString()));
        var wahlId = await repository.WahlAnlegenAsync(new TerminwahlEintrag
        {
            InitiativeId = initiativeId,
            Zustand = TerminwahlRegeln.ZustandOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
        var vorschlagId = await repository.VorschlagAnlegenAsync(new TerminwahlVorschlagEintrag
        {
            TerminwahlId = wahlId,
            BeginnAm = new DateTimeOffset(2026, 8, 1, 16, 0, 0, TimeSpan.Zero),
            EndeAm = new DateTimeOffset(2026, 8, 1, 18, 0, 0, TimeSpan.Zero),
            Zeitzone = "Europe/Berlin",
            ErstelltAm = DateTimeOffset.UtcNow
        });
        return (wahlId, vorschlagId);
    }

    [Fact]
    public async Task LeitungLegtZweiVorschlaegeAnUndWahlIstOffen()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var ablauf = Ablaeufe();

        var ergebnis = await ablauf.VorschlaegeAnlegenAsync(initiativeId, leitung, ZweiVorschlaege());
        Assert.Null(ergebnis.Fehler);
        Assert.NotNull(ergebnis.TerminwahlId);

        var gelesen = await ablauf.LesenAsync(ergebnis.TerminwahlId!.Value, mitglied);
        Assert.Null(gelesen.Fehler);
        Assert.NotNull(gelesen.Wahl);
        Assert.Equal(TerminwahlRegeln.ZustandOffen, gelesen.Wahl!.Zustand);
        Assert.Equal(2, gelesen.Vorschlaege.Count);
        Assert.True(gelesen.Vorschlaege[0].BeginnAm < gelesen.Vorschlaege[1].BeginnAm);
    }

    [Fact]
    public async Task EinVorschlagUndNichtLeitungWerdenAbgewiesen()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var ablauf = Ablaeufe();

        var einer = new[]
        {
            (new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
             new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero), "Europe/Berlin")
        };
        var zuWenig = await ablauf.VorschlaegeAnlegenAsync(initiativeId, leitung, einer);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, zuWenig.Fehler);

        var nichtLeitung = await ablauf.VorschlaegeAnlegenAsync(initiativeId, mitglied, ZweiVorschlaege());
        Assert.Equal(TerminwahlAblaufFehler.Verboten, nichtLeitung.Fehler);
    }

    [Fact]
    public async Task MitgliedStimmtJaUndSummeZaehlt()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        var stimme = await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Null(stimme.Fehler);

        var summen = await ablauf.SummenAsync(terminwahlId, mitglied);
        Assert.Null(summen.Fehler);
        var a = summen.Summen.Single(x => x.VorschlagId == vorschlagA);
        Assert.Equal(1, a.Ja);
        Assert.Equal(0, a.Nein);
    }

    [Fact]
    public async Task NichtMitgliedFremderVorschlagUndUngueltigeStimmeWerdenAbgewiesen()
    {
        var (initiativeId, leitung, mitglied, fremd) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var (andereWahl, _) = await FremdeWahlAsync(initiativeId);
        var ablauf = Ablaeufe();

        var nichtMitglied = await ablauf.StimmeSetzenAsync(terminwahlId, fremd, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, nichtMitglied.Fehler);

        var fremderVorschlag = await ablauf.StimmeSetzenAsync(andereWahl, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, fremderVorschlag.Fehler);

        var ungueltig = await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, "vielleicht");
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, ungueltig.Fehler);
    }

    [Fact]
    public async Task ZweiteStimmeUeberschreibtDieEigene()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        Assert.Null((await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa)).Fehler);
        Assert.Null((await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeNein)).Fehler);

        var summen = await ablauf.SummenAsync(terminwahlId, mitglied);
        var a = summen.Summen.Single(x => x.VorschlagId == vorschlagA);
        Assert.Equal(0, a.Ja);
        Assert.Equal(1, a.Nein);
    }

    [Fact]
    public async Task AusgetretenesKontoIstNichtStimmberechtigtUndSiehtKeineSummen()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        await InitiativeAblaeufe().AustretenAsync(initiativeId, mitglied);
        var ablauf = Ablaeufe();

        var stimme = await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, stimme.Fehler);

        var summen = await ablauf.SummenAsync(terminwahlId, mitglied);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, summen.Fehler);

        var lesen = await ablauf.LesenAsync(terminwahlId, mitglied);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, lesen.Fehler);
    }

    [Fact]
    public async Task LeitungBestaetigtVorschlagOhneVeroeffentlichung()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        var ergebnis = await ablauf.BestaetigenAsync(terminwahlId, leitung, vorschlagA);
        Assert.Null(ergebnis.Fehler);

        var gelesen = await ablauf.LesenAsync(terminwahlId, mitglied);
        Assert.Equal(TerminwahlRegeln.ZustandBestaetigt, gelesen.Wahl!.Zustand);
        Assert.NotNull(gelesen.Wahl.BestaetigtAm);
        Assert.Equal(vorschlagA, gelesen.Wahl.GewaehlterVorschlagId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var termine = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM termin;");
        Assert.Equal(0, termine);
    }

    [Fact]
    public async Task BestaetigenFremderVorschlagIstEingabeUndNichtLeitungVerboten()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var (andereWahl, _) = await FremdeWahlAsync(initiativeId);
        var ablauf = Ablaeufe();

        var fremderVorschlag = await ablauf.BestaetigenAsync(andereWahl, leitung, vorschlagA);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, fremderVorschlag.Fehler);

        var nichtLeitung = await ablauf.BestaetigenAsync(terminwahlId, mitglied, vorschlagA);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, nichtLeitung.Fehler);
    }

    [Fact]
    public async Task WiederholteBestaetigungIstIdempotentAndererVorschlagKonflikt()
    {
        var (initiativeId, leitung, _, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, vorschlagB) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        Assert.Null((await ablauf.BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);
        Assert.Null((await ablauf.BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);

        var anderer = await ablauf.BestaetigenAsync(terminwahlId, leitung, vorschlagB);
        Assert.Equal(TerminwahlAblaufFehler.Konflikt, anderer.Fehler);

        var gelesen = await ablauf.LesenAsync(terminwahlId, leitung);
        Assert.Equal(vorschlagA, gelesen.Wahl!.GewaehlterVorschlagId);
    }

    [Fact]
    public async Task VerwerfenSetztZustandUndStimmeDanachIstEingabe()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        var verworfen = await ablauf.VerwerfenAsync(terminwahlId, leitung);
        Assert.Null(verworfen.Fehler);

        var gelesen = await ablauf.LesenAsync(terminwahlId, mitglied);
        Assert.Equal(TerminwahlRegeln.ZustandVerworfen, gelesen.Wahl!.Zustand);

        var stimme = await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, stimme.Fehler);

        var nichtLeitung = await ablauf.VerwerfenAsync(terminwahlId, mitglied);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, nichtLeitung.Fehler);
    }

    [Fact]
    public async Task StimmeNachBestaetigtIstEingabe()
    {
        var (initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var ablauf = Ablaeufe();

        Assert.Null((await ablauf.BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);
        var stimme = await ablauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, stimme.Fehler);
    }
}
