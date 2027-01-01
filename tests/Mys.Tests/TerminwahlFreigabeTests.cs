using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class TerminwahlFreigabeTests
{
    static TerminwahlFreigabeTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default) =>
            Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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

    private static TerminwahlAblaeufe TerminwahlAblaeufe()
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

    private static TerminwahlFreigabeAblaeufe FreigabeAblaeufe(IRwiZugriff? rwi)
    {
        var db = new MysDb(ConnectionString());
        var beitragAblaeufe = new BeitragAblaeufe(
            new BeitragRepository(db), new OrtRepository(db), rwi, "https://mys.test");
        var termine = new TerminAblaeufe(db, beitragAblaeufe, new TerminRepository(db));
        return new TerminwahlFreigabeAblaeufe(
            new TerminwahlRepository(db),
            new InitiativeRepository(db, new GespraechRepository(db)),
            termine);
    }

    private static async Task<(Guid OrtId, Guid InitiativeId, Guid Leitung, Guid Mitglied, Guid Fremd)> VorbereitenAsync()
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
        return (ortId, initiativeId, leitung, mitglied, fremd);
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
        var ablauf = TerminwahlAblaeufe();
        var ergebnis = await ablauf.VorschlaegeAnlegenAsync(initiativeId, leitung, ZweiVorschlaege());
        Assert.Null(ergebnis.Fehler);
        var terminwahlId = ergebnis.TerminwahlId!.Value;
        var vorschlaege = await new TerminwahlRepository(new MysDb(ConnectionString())).VorschlaegeAsync(terminwahlId);
        return (terminwahlId, vorschlaege[0].VorschlagId, vorschlaege[1].VorschlagId);
    }

    [Fact]
    public async Task LeitungGibtBestaetigteWahlFreiUndTerminEntsteht()
    {
        var (ortId, initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var wahlAblauf = TerminwahlAblaeufe();
        Assert.Null((await wahlAblauf.StimmeSetzenAsync(terminwahlId, mitglied, vorschlagA, TerminwahlRegeln.StimmeJa)).Fehler);
        Assert.Null((await wahlAblauf.BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);

        var vorschau = DateTimeOffset.UtcNow;
        var freigabe = FreigabeAblaeufe(new RwiDoppel());
        var ergebnis = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", vorschau);

        Assert.Null(ergebnis.Fehler);
        Assert.True(ergebnis.Neu);
        Assert.NotNull(ergebnis.TerminId);

        var termin = await new TerminRepository(new MysDb(ConnectionString())).LesenAsync(ergebnis.TerminId!.Value);
        Assert.NotNull(termin);
        Assert.Equal(ortId, termin!.OrtId);
        Assert.Equal("Sommerfest", termin.Titel);
        Assert.Equal("Offenes Treffen", termin.Beschreibung);
        Assert.Equal(new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero), termin.BeginnAm);
        Assert.Equal(new DateTimeOffset(2026, 7, 1, 18, 0, 0, TimeSpan.Zero), termin.EndeAm);
        Assert.Equal("Europe/Berlin", termin.Zeitzone);
        Assert.Equal(TerminRegeln.SichtbarkeitOeffentlich, termin.Sichtbarkeit);
        Assert.False(termin.Ganztaegig);
        Assert.Null(termin.Kostenlos);
        Assert.Null(termin.Veranstalter);
        Assert.DoesNotContain("Anna", termin.Titel + termin.Beschreibung);
        Assert.DoesNotContain("Bernd", termin.Titel + termin.Beschreibung);

        var gespeichert = await new TerminwahlRepository(new MysDb(ConnectionString())).FreigabeZurWahlAsync(terminwahlId);
        Assert.NotNull(gespeichert);
        Assert.Equal(ergebnis.TerminId, gespeichert!.TerminId);
        Assert.Equal(leitung, gespeichert.FreigegebenVonKontoId);
        Assert.Equal(vorschau, gespeichert.VorschauBestaetigtAm, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task OffeneWahlNichtLeitungUnbekannteWahlUndFehlendeVorschauWerdenAbgewiesen()
    {
        var (ortId, initiativeId, leitung, mitglied, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        var freigabe = FreigabeAblaeufe(new RwiDoppel());
        var vorschau = DateTimeOffset.UtcNow;

        var offen = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", vorschau);
        Assert.Equal(TerminwahlAblaufFehler.Konflikt, offen.Fehler);

        Assert.Null((await TerminwahlAblaeufe().BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);

        var nichtLeitung = await freigabe.FreigebenAsync(
            terminwahlId, mitglied, ortId, "Sommerfest", "Offenes Treffen", vorschau);
        Assert.Equal(TerminwahlAblaufFehler.Verboten, nichtLeitung.Fehler);

        var unbekannt = await freigabe.FreigebenAsync(
            Guid.NewGuid(), leitung, ortId, "Sommerfest", "Offenes Treffen", vorschau);
        Assert.Equal(TerminwahlAblaufFehler.NichtGefunden, unbekannt.Fehler);

        var ohneVorschau = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", null);
        Assert.Equal(TerminwahlAblaufFehler.Eingabe, ohneVorschau.Fehler);
    }

    [Fact]
    public async Task ZweiteFreigabeLiefertDenselbenTerminUndKeineZweiteZeile()
    {
        var (ortId, initiativeId, leitung, _, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        Assert.Null((await TerminwahlAblaeufe().BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);
        var freigabe = FreigabeAblaeufe(new RwiDoppel());
        var vorschau = DateTimeOffset.UtcNow;

        var erste = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", vorschau);
        Assert.Null(erste.Fehler);
        Assert.True(erste.Neu);

        var zweite = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", vorschau);
        Assert.Null(zweite.Fehler);
        Assert.False(zweite.Neu);
        Assert.Equal(erste.TerminId, zweite.TerminId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var freigaben = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin_freigabe WHERE terminwahl_id = @Id;", new { Id = terminwahlId });
        Assert.Equal(1, freigaben);
        var termine = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM termin;");
        Assert.Equal(1, termine);
    }

    [Fact]
    public async Task OhneRwiMeldetFreigabeAusfallUndLegtKeineFreigabezeileAn()
    {
        var (ortId, initiativeId, leitung, _, _) = await VorbereitenAsync();
        var (terminwahlId, vorschlagA, _) = await WahlMitVorschlaegenAsync(initiativeId, leitung);
        Assert.Null((await TerminwahlAblaeufe().BestaetigenAsync(terminwahlId, leitung, vorschlagA)).Fehler);

        var freigabe = FreigabeAblaeufe(null);
        var ergebnis = await freigabe.FreigebenAsync(
            terminwahlId, leitung, ortId, "Sommerfest", "Offenes Treffen", DateTimeOffset.UtcNow);

        Assert.Equal(TerminwahlAblaufFehler.Ausfall, ergebnis.Fehler);
        Assert.False(ergebnis.Neu);
        var gespeichert = await new TerminwahlRepository(new MysDb(ConnectionString())).FreigabeZurWahlAsync(terminwahlId);
        Assert.Null(gespeichert);
    }
}
