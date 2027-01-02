using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// Prüfungen WP-13-08 Teil B: Bestandsnachzug als Werkzeug (E-MYS-197,
/// datastructure.md § 61).
/// </summary>
public class NachzugTests
{
    static NachzugTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiVerhaeltnisse : IRwiVerhaeltnisse
    {
        public bool Erreichbar { get; set; } = true;
        public List<RwiKnoten> Knoten { get; } = new();
        public List<RwiMitglied> Angehaengt { get; } = new();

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
            => Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Vorhanden : RwiVerhaeltnisErgebnis.Ausfall);

        public Task<RwiKnotenStand> KnotenLesenAsync(
            Guid kennung,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKnotenStand(RwiKnotenStandArt.Ausfall, 0));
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
        Guid ortId,
        Guid kontoId,
        string text,
        string rwiKennung,
        Guid? elternbeitragId = null)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            RwiKennung = rwiKennung,
            ElternbeitragId = elternbeitragId,
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = DateTimeOffset.UtcNow,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static async Task BestandAnlegenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoA = await KontoAnlegenAsync(ortId, "anna@example.de");
        var kontoB = await KontoAnlegenAsync(ortId, "bernd@example.de");

        var elternId = await BeitragAnlegenAsync(ortId, kontoA, "Ein Aushang fuer den Ort.", Guid.NewGuid().ToString("D"));
        await BeitragAnlegenAsync(
            ortId, kontoB, "Eine Antwort auf den Aushang.", Guid.NewGuid().ToString("D"), elternId);

        var jetzt = DateTimeOffset.UtcNow;
        await connection.ExecuteAsync(
            """
            INSERT INTO kontaktanfrage (von_konto_id, an_konto_id, zustand, erstellt_am, beantwortet_am)
            VALUES (@Von, @An, 'angenommen', @Jetzt, @Jetzt);
            """, new { Von = kontoA, An = kontoB, Jetzt = jetzt });

        var gruppeId = Guid.NewGuid();
        await connection.ExecuteAsync(
            """
            INSERT INTO gruppe (gruppe_id, name, name_norm, sichtbarkeit, ersteller_konto_id, ort_id, angelegt_am)
            VALUES (@GruppeId, 'Testgruppe', 'testgruppe', 'privat', @Ersteller, @OrtId, @Jetzt);
            INSERT INTO gruppe_mitglied (gruppe_id, konto_id, rolle, beitritt_am)
            VALUES (@GruppeId, @KontoId, 'ersteller', @Jetzt);
            """, new { GruppeId = gruppeId, Ersteller = kontoA, OrtId = ortId, KontoId = kontoA, Jetzt = jetzt });

        await connection.ExecuteAsync(
            """
            INSERT INTO sperre (sperrer_konto_id, gesperrtes_konto_id, erstellt_am)
            VALUES (@Sperrer, @Gesperrt, @Jetzt);
            """, new { Sperrer = kontoA, Gesperrt = kontoB, Jetzt = jetzt });
    }

    private static NachzugAblauf Ablauf(TestRwiVerhaeltnisse naht)
    {
        var db = new MysDb(ConnectionString());
        var verhaeltnisse = new RwiVerhaeltnisAblaeufe(
            new RwiNachholRepository(db),
            naht,
            new RwiKnotenNachholRepository(db));
        return new NachzugAblauf(db, verhaeltnisse);
    }

    private static async Task<int> ZeilenAsync(string tabelle)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        return await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {tabelle};");
    }

    [Fact]
    public async Task Leerer_Bestand_zaehlt_ueberall_null()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var naht = new TestRwiVerhaeltnisse();
        var ergebnis = await Ablauf(naht).AusfuehrenAsync();

        Assert.Equal(0, ergebnis.Offen);
        Assert.Equal(0, ergebnis.Eingereiht);
        Assert.Equal(0, ergebnis.Fehler);
        Assert.All(ergebnis.Arten, a => Assert.Equal(0, a.Offen));
        Assert.Equal(0, await ZeilenAsync("rwi_nachhol"));
        Assert.Equal(0, await ZeilenAsync("rwi_knoten_nachhol"));
    }

    [Fact]
    public async Task Probelauf_zaehlt_reiht_nichts_ein_echter_Lauf_reiht_ein_und_ist_idempotent()
    {
        await BestandAnlegenAsync();
        var naht = new TestRwiVerhaeltnisse();
        var ablauf = Ablauf(naht);

        // Probelauf: zaehlt, schreibt nichts.
        var probelauf = await ablauf.AusfuehrenAsync(probelauf: true);
        Assert.Equal(1, probelauf.Arten.Single(a => a.Art == "kontakt").Offen);
        Assert.Equal(1, probelauf.Arten.Single(a => a.Art == "mitglied_von").Offen);
        Assert.Equal(1, probelauf.Arten.Single(a => a.Art == "blockiert").Offen);
        Assert.Equal(1, probelauf.Arten.Single(a => a.Art == "kommentar").Offen);
        Assert.Equal(1, probelauf.Arten.Single(a => a.Art == "standort_von").Offen);
        Assert.Equal(0, probelauf.Eingereiht);
        Assert.Equal(0, probelauf.Fehler);
        Assert.Equal(0, await ZeilenAsync("rwi_nachhol"));
        Assert.Equal(0, await ZeilenAsync("rwi_knoten_nachhol"));

        // Echter Lauf: reiht ein.
        var lauf = await ablauf.AusfuehrenAsync();
        Assert.Equal(0, lauf.Fehler);
        Assert.Equal(1, lauf.Arten.Single(a => a.Art == "kontakt").Eingereiht);
        Assert.Equal(1, lauf.Arten.Single(a => a.Art == "mitglied_von").Eingereiht);
        Assert.Equal(1, lauf.Arten.Single(a => a.Art == "blockiert").Eingereiht);
        Assert.Equal(1, lauf.Arten.Single(a => a.Art == "kommentar").Eingereiht);
        Assert.Equal(1, lauf.Arten.Single(a => a.Art == "standort_von").Eingereiht);
        var nachholNachErstem = await ZeilenAsync("rwi_nachhol");
        Assert.True(nachholNachErstem > 0);

        // Zweiter Lauf: idempotent, reiht nichts Neues ein.
        var zweiter = await ablauf.AusfuehrenAsync();
        Assert.Equal(0, zweiter.Offen);
        Assert.Equal(0, zweiter.Eingereiht);
        Assert.Equal(0, zweiter.Fehler);
        Assert.Equal(nachholNachErstem, await ZeilenAsync("rwi_nachhol"));
    }

    [Fact]
    public async Task Rwi_Ausfall_ist_kein_Fehler_Eintraege_bleiben_in_der_Nachhol_Liste()
    {
        await BestandAnlegenAsync();
        var naht = new TestRwiVerhaeltnisse { Erreichbar = false };
        var ablauf = Ablauf(naht);

        var ergebnis = await ablauf.AusfuehrenAsync();

        Assert.Equal(0, ergebnis.Fehler);
        Assert.True(ergebnis.Eingereiht > 0);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var offeneVerhaeltnisse = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;");
        var offeneKnoten = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM rwi_knoten_nachhol WHERE erledigt_am IS NULL;");
        Assert.True(offeneVerhaeltnisse > 0);
        Assert.True(offeneKnoten > 0);
    }
}
