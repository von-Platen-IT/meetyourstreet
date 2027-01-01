using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragLoeschenTests
{
    private const string Heimatadresse = "https://mys.test";

    static BeitragLoeschenTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly RwiWiderrufErgebnis _widerruf;

        public RwiDoppel(RwiWiderrufErgebnis widerruf = RwiWiderrufErgebnis.Bestaetigt)
        {
            _widerruf = widerruf;
        }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(_widerruf);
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

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        string? idempotenz = null,
        string? rwiKennung = null,
        Guid? elternbeitragId = null)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var jetzt = DateTimeOffset.UtcNow;
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            ElternbeitragId = elternbeitragId,
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = jetzt,
            RwiKennung = rwiKennung,
            IdempotenzSchluessel = idempotenz ?? Guid.NewGuid().ToString(),
            ErstelltAm = jetzt,
            ZuletztGeaendertAm = jetzt
        });
    }

    private static BeitragAblaeufe Ablauf(IRwiZugriff? rwi)
    {
        var db = new MysDb(ConnectionString());
        return new BeitragAblaeufe(
            new BeitragRepository(db),
            new OrtRepository(db),
            rwi,
            Heimatadresse);
    }

    [Fact]
    public async Task SchemaEnthaeltAnlegeSchutzMitSpaltenAusDatastructure()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var vorhanden = (await connection.QueryAsync<string>(
            "SELECT column_name FROM information_schema.columns WHERE table_name = 'anlege_schutz';")).ToHashSet();

        Assert.Equal(new[] { "gueltig_bis", "idempotenz_schluessel" }, vorhanden.OrderBy(x => x));
    }

    [Fact]
    public async Task Loeschen_eigenen_veroeffentlichten_Beitrags_setzt_Widerruf_und_AnlegeSchutz()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(
            ortId, kontoId, idempotenz: "schluessel-loeschen-1", rwiKennung: "rwi-1");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = DateTimeOffset.UtcNow;

        var ergebnis = await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoId);

        Assert.Equal(BeitragAnlegenFehler.Keiner, ergebnis.Fehler);
        Assert.True(ergebnis.Geloescht);
        Assert.False(ergebnis.BereitsGeloescht);

        var gelesen = await repository.LesenAsync(beitragId);
        Assert.NotNull(gelesen);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
        Assert.NotNull(gelesen.WiderrufenAm);
        Assert.Null(gelesen.Text);
        Assert.Null(gelesen.VerfasserKontoId);
        Assert.Null(gelesen.IdempotenzSchluessel);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen.WiderrufStatus);

        var schutz = await connection.QuerySingleOrDefaultAsync<(string Schluessel, DateTimeOffset GueltigBis)>(
            "SELECT idempotenz_schluessel, gueltig_bis FROM anlege_schutz WHERE idempotenz_schluessel = 'schluessel-loeschen-1';");
        Assert.Equal("schluessel-loeschen-1", schutz.Schluessel);
        Assert.True(schutz.GueltigBis >= vorher.AddHours(24).AddSeconds(-5));
        Assert.True(schutz.GueltigBis <= DateTimeOffset.UtcNow.AddHours(24).AddSeconds(5));

        var pinnwand = await repository.PinnwandAsync(ortId, null, null, 10);
        Assert.Empty(pinnwand);
    }

    [Fact]
    public async Task Wiederholtes_Loeschen_ist_idempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var erster = await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoId);
        var nachErstem = await repository.LesenAsync(beitragId);

        var zweiter = await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoId);
        var nachZweitem = await repository.LesenAsync(beitragId);

        Assert.True(erster.Geloescht);
        Assert.Equal(BeitragAnlegenFehler.Keiner, zweiter.Fehler);
        Assert.True(zweiter.BereitsGeloescht);
        Assert.False(zweiter.Geloescht);
        Assert.Equal(nachErstem!.WiderrufenAm, nachZweitem!.WiderrufenAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);
    }

    [Fact]
    public async Task Anderer_Verfasser_erhaelt_NichtErlaubt_ohne_Aenderung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoA = await KontoAnlegenAsync(ortId, "anna@example.de");
        var kontoB = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoA);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var ergebnis = await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoB);

        Assert.Equal(BeitragAnlegenFehler.NichtErlaubt, ergebnis.Fehler);
        Assert.False(ergebnis.Geloescht);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen!.Zustand);
        Assert.NotNull(gelesen.Text);
        Assert.Equal(kontoA, gelesen.VerfasserKontoId);
        var schutzAnzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM anlege_schutz;");
        Assert.Equal(0, schutzAnzahl);
    }

    [Fact]
    public async Task Unbekannter_Beitrag_erhaelt_NichtGefunden_ohne_AnlegeSchutz()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");

        var ergebnis = await Ablauf(new RwiDoppel()).LoeschenAsync(Guid.NewGuid(), kontoId);

        Assert.Equal(BeitragAnlegenFehler.NichtGefunden, ergebnis.Fehler);
        Assert.False(ergebnis.Geloescht);
        var schutzAnzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM anlege_schutz;");
        Assert.Equal(0, schutzAnzahl);
    }

    [Fact]
    public async Task Neuer_Anlegeversuch_mit_gesperrtem_Schluessel_ist_Konflikt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(
            ortId, kontoId, idempotenz: "schluessel-gesperrt");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoId);

        await Assert.ThrowsAsync<BeitragKonfliktException>(() => repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein neuer Aushang mit demselben Schluessel.",
            IdempotenzSchluessel = "schluessel-gesperrt"
        }));

        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM beitrag WHERE idempotenz_schluessel = 'schluessel-gesperrt';");
        Assert.Equal(0, anzahl);
    }

    [Fact]
    public async Task Nach_Ablauf_ist_Schluessel_wieder_frei()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await VeroeffentlichtenBeitragAnlegenAsync(
            ortId, kontoId, idempotenz: "schluessel-ablauf");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        await Ablauf(new RwiDoppel()).LoeschenAsync(beitragId, kontoId);

        var bereinigt = await repository.AnlegeSchutzBereinigenAsync(DateTimeOffset.UtcNow.AddHours(25));
        Assert.Equal(1, bereinigt);

        var neueId = await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein neuer Aushang nach Ablauf der Frist.",
            IdempotenzSchluessel = "schluessel-ablauf"
        });
        Assert.NotEqual(Guid.Empty, neueId);
        Assert.NotEqual(beitragId, neueId);
    }

    [Fact]
    public async Task Antworten_bleiben_erhalten_und_geloeschter_Beitrag_hat_keinen_Text_und_Verfasser()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoA = await KontoAnlegenAsync(ortId, "anna@example.de");
        var kontoB = await KontoAnlegenAsync(ortId, "bernd@example.de");
        var elternId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoA);
        var antwortId = await VeroeffentlichtenBeitragAnlegenAsync(ortId, kontoB, elternbeitragId: elternId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        await Ablauf(new RwiDoppel()).LoeschenAsync(elternId, kontoA);

        var eltern = await repository.LesenAsync(elternId);
        Assert.NotNull(eltern);
        Assert.Null(eltern!.Text);
        Assert.Null(eltern.VerfasserKontoId);

        var antwort = await repository.LesenAsync(antwortId);
        Assert.NotNull(antwort);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, antwort!.Zustand);
        Assert.NotNull(antwort.Text);
        Assert.Equal(elternId, antwort.ElternbeitragId);
    }
}
