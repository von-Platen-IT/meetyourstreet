using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// Prüfungen WP-13-07: RWI-Verhältnisse <c>kontakt</c>, <c>blockiert</c>,
/// <c>chat_teilnehmer</c> und <c>chat_zu</c> (datastructure.md § 60, E-MYS-195).
/// </summary>
public class KontaktRwiTests
{
    static KontaktRwiTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiVerhaeltnisse : IRwiVerhaeltnisse
    {
        public bool Erreichbar { get; set; } = true;
        public List<RwiKnoten> Knoten { get; } = new();
        public List<RwiMitglied> Angehaengt { get; } = new();
        public List<RwiMitglied> Ausgetragen { get; } = new();

        public Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
            RwiKnoten knoten,
            CancellationToken cancellationToken = default)
        {
            Knoten.Add(knoten);
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
            RwiVerhaeltnis verhaeltnis,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Angehaengt.Add(mitglied);
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Ausgetragen.Add(mitglied);
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Vorhanden : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiKnotenStand> KnotenLesenAsync(
            Guid kennung,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0));
    }

    private sealed class RwiZugriffDoppel : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task<Guid> BeitragAnlegenAsync(
        Guid ortId, Guid kontoId, string? rwiKennung = null)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            RwiKennung = rwiKennung,
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = DateTimeOffset.UtcNow,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static (KontaktAblaeufe Kontakte, RwiVerhaeltnisAblaeufe Verhaeltnisse) KontaktAblauf(
        IRwiVerhaeltnisse naht)
    {
        var db = new MysDb(ConnectionString());
        var verhaeltnisse = new RwiVerhaeltnisAblaeufe(
            new RwiNachholRepository(db), naht, new RwiKnotenNachholRepository(db));
        var kontakte = new KontaktAblaeufe(
            new KontaktanfrageRepository(db),
            new GespraechRepository(db),
            new SperreRepository(db),
            verhaeltnisse,
            new BeitragRepository(db));
        return (kontakte, verhaeltnisse);
    }

    private static async Task<Guid> OffeneAnfrageAnlegenAsync(
        Guid vonKontoId, Guid anKontoId, Guid? bezugBeitragId = null)
    {
        var repository = new KontaktanfrageRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new KontaktanfrageEintrag
        {
            VonKontoId = vonKontoId,
            AnKontoId = anKontoId,
            BezugBeitragId = bezugBeitragId,
            Zustand = PrivatRegeln.KontaktanfrageOffen,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    [Fact]
    public void Kennungen_sind_symmetrisch_und_fest()
    {
        var a = Guid.Parse("0190f0e0-0000-7000-8000-000000000001");
        var b = Guid.Parse("0190f0e0-0000-7000-8000-000000000002");
        var gespraech = Guid.Parse("0190f0e0-0000-7000-8000-000000000003");

        Assert.Equal(VerhaeltnisKennung.Kontakt(a, b), VerhaeltnisKennung.Kontakt(b, a));
        Assert.NotEqual(VerhaeltnisKennung.Blockiert(a, b), VerhaeltnisKennung.Blockiert(b, a));
        Assert.NotEqual(VerhaeltnisKennung.ChatTeilnehmer(gespraech), VerhaeltnisKennung.ChatZu(gespraech));
        Assert.NotEqual(Guid.Empty, KnotenKennung.Gespraech(gespraech));
    }

    [Fact]
    public async Task Annehmen_erzeugt_kontakt_und_chat_teilnehmer()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var naht = new TestRwiVerhaeltnisse();
        var (kontakte, _) = KontaktAblauf(naht);

        var anfrageId = await OffeneAnfrageAnlegenAsync(a, b);
        var ergebnis = await kontakte.AnnehmenAsync(anfrageId, b);

        Assert.Equal(KontaktAblaufStatus.Erfolg, ergebnis.Status);
        var gespraechId = ergebnis.GespraechId!.Value;

        var kontaktGuid = VerhaeltnisKennung.Kontakt(a, b);
        var kontaktMitglieder = naht.Angehaengt.Where(m => m.VerhaeltnisGuid == kontaktGuid).ToList();
        Assert.Equal(2, kontaktMitglieder.Count);
        Assert.Contains(kontaktMitglieder, m => m.KnotenGuid == KnotenKennung.Konto(a));
        Assert.Contains(kontaktMitglieder, m => m.KnotenGuid == KnotenKennung.Konto(b));
        Assert.All(kontaktMitglieder, m => Assert.Equal("kontakt", m.Rolle));

        var chatGuid = VerhaeltnisKennung.ChatTeilnehmer(gespraechId);
        var chatMitglieder = naht.Angehaengt.Where(m => m.VerhaeltnisGuid == chatGuid).ToList();
        Assert.Equal(2, chatMitglieder.Count);
        Assert.Contains(chatMitglieder, m => m.KnotenGuid == KnotenKennung.Konto(a));
        Assert.Contains(chatMitglieder, m => m.KnotenGuid == KnotenKennung.Konto(b));

        // Ohne Bezug kein chat_zu.
        Assert.DoesNotContain(naht.Angehaengt, m => m.VerhaeltnisGuid == VerhaeltnisKennung.ChatZu(gespraechId));

        var zeilen = (await connection.QueryAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol ORDER BY id;")).AsList();
        Assert.Contains(zeilen, z => z.VerhaeltnisGuid == kontaktGuid && z.Bezug == "kontakt" && z.Richtung == "an");
        Assert.Contains(zeilen, z => z.VerhaeltnisGuid == chatGuid && z.Bezug == "chat_teilnehmer");
        Assert.All(zeilen, z => Assert.NotNull(z.ErledigtAm));
    }

    [Fact]
    public async Task Chat_zu_nur_mit_Bezugsbeitrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var beitragKennung = Guid.NewGuid();
        var beitragId = await BeitragAnlegenAsync(ortId, a, beitragKennung.ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var (kontakte, _) = KontaktAblauf(naht);

        var anfrageId = await OffeneAnfrageAnlegenAsync(a, b, beitragId);
        var ergebnis = await kontakte.AnnehmenAsync(anfrageId, b);
        Assert.Equal(KontaktAblaufStatus.Erfolg, ergebnis.Status);
        var gespraechId = ergebnis.GespraechId!.Value;

        var chatZuGuid = VerhaeltnisKennung.ChatZu(gespraechId);
        var zu = Assert.Single(naht.Angehaengt, m => m.VerhaeltnisGuid == chatZuGuid);
        Assert.Equal(beitragKennung, zu.KnotenGuid);
        Assert.Equal("beitrag", zu.Rolle);
        var zeile = await connection.QuerySingleAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol WHERE verhaeltnis_guid = @Guid;", new { Guid = chatZuGuid });
        Assert.Equal("chat_zu", zeile.Bezug);
        Assert.Equal(KnotenKennung.Gespraech(gespraechId), zeile.TraegerGuid);
    }

    [Fact]
    public async Task Sperren_erzeugt_blockiert_und_Aufheben_widerruft()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var naht = new TestRwiVerhaeltnisse();
        var db = new MysDb(ConnectionString());
        var verhaeltnisse = new RwiVerhaeltnisAblaeufe(
            new RwiNachholRepository(db), naht, new RwiKnotenNachholRepository(db));
        var sperren = new SperreAblaeufe(new SperreRepository(db), null, null, verhaeltnisse);

        var angelegt = await sperren.SperrenAsync(a, b);
        Assert.Equal(SperreAblaufStatus.Erfolg, angelegt.Status);

        var blockiertGuid = VerhaeltnisKennung.Blockiert(a, b);
        var mitglied = Assert.Single(naht.Angehaengt, m => m.VerhaeltnisGuid == blockiertGuid);
        Assert.Equal(KnotenKennung.Konto(b), mitglied.KnotenGuid);
        Assert.Equal("blockiert", mitglied.Rolle);
        var zeile = await connection.QuerySingleAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol WHERE verhaeltnis_guid = @Guid;", new { Guid = blockiertGuid });
        Assert.Equal(KnotenKennung.Konto(a), zeile.TraegerGuid);
        Assert.Equal("blockiert", zeile.Bezug);

        var aufgehoben = await sperren.AufhebenAsync(angelegt.SperreId!.Value, a);
        Assert.Equal(SperreAblaufStatus.Erfolg, aufgehoben.Status);
        var ausgetragen = Assert.Single(naht.Ausgetragen, m => m.VerhaeltnisGuid == blockiertGuid);
        Assert.Equal(KnotenKennung.Konto(b), ausgetragen.KnotenGuid);
        var abZeile = await connection.QuerySingleAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol WHERE verhaeltnis_guid = @Guid AND richtung = 'ab';",
            new { Guid = blockiertGuid });
        Assert.NotNull(abZeile.ErledigtAm);
    }

    [Fact]
    public async Task Gruppenraum_erzeugt_chat_teilnehmer_fuer_Leitung_und_Mitglieder()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var leitung = await KontoAnlegenAsync(ortId, "leitung@example.de");
        var mitglied = await KontoAnlegenAsync(ortId, "mitglied@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, leitung, Guid.NewGuid().ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var db = new MysDb(ConnectionString());
        var verhaeltnisse = new RwiVerhaeltnisAblaeufe(
            new RwiNachholRepository(db), naht, new RwiKnotenNachholRepository(db));
        var gespraeche = new GespraechRepository(db);
        var initiativen = new InitiativeAblaeufe(
            new InitiativeRepository(db, gespraeche),
            new BeitragRepository(db),
            gespraeche,
            verhaeltnisse);

        var gruendung = await initiativen.GruendenAsync(beitragId, leitung);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, gruendung.Status);
        var raum = await new InitiativeRepository(db, gespraeche).GruppenraumAsync(gruendung.InitiativeId!.Value);
        Assert.NotNull(raum);

        var chatGuid = VerhaeltnisKennung.ChatTeilnehmer(raum!.GespraechId);
        Assert.Contains(naht.Angehaengt, m => m.VerhaeltnisGuid == chatGuid
            && m.KnotenGuid == KnotenKennung.Konto(leitung));

        var beitritt = await initiativen.BeitretenAsync(gruendung.InitiativeId.Value, mitglied);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, beitritt.Status);
        Assert.Contains(naht.Angehaengt, m => m.VerhaeltnisGuid == chatGuid
            && m.KnotenGuid == KnotenKennung.Konto(mitglied));

        var austritt = await initiativen.AustretenAsync(gruendung.InitiativeId.Value, mitglied);
        Assert.Equal(InitiativeAblaufStatus.Erfolg, austritt.Status);
        Assert.Contains(naht.Ausgetragen, m => m.VerhaeltnisGuid == chatGuid
            && m.KnotenGuid == KnotenKennung.Konto(mitglied));
    }

    [Fact]
    public async Task Rwi_Ausfall_laesst_Annahme_gueltig_und_reiht_nach()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var a = await KontoAnlegenAsync(ortId, "a@example.de");
        var b = await KontoAnlegenAsync(ortId, "b@example.de");
        var naht = new TestRwiVerhaeltnisse { Erreichbar = false };
        var (kontakte, verhaeltnisse) = KontaktAblauf(naht);

        var anfrageId = await OffeneAnfrageAnlegenAsync(a, b);
        var ergebnis = await kontakte.AnnehmenAsync(anfrageId, b);

        Assert.Equal(KontaktAblaufStatus.Erfolg, ergebnis.Status);
        var anfrage = await new KontaktanfrageRepository(new MysDb(ConnectionString())).LesenAsync(anfrageId);
        Assert.Equal(PrivatRegeln.KontaktanfrageAngenommen, anfrage!.Zustand);
        Assert.NotNull(ergebnis.GespraechId);

        var offeneKnoten = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_knoten_nachhol WHERE erledigt_am IS NULL;");
        Assert.True(offeneKnoten > 0);
        var offeneVerhaeltnisse = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;");
        Assert.True(offeneVerhaeltnisse > 0);

        naht.Erreichbar = true;
        await verhaeltnisse.NachholenAsync();
        var danach = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;");
        Assert.Equal(0L, danach);
    }
}
