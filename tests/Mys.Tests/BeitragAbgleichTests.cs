using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragAbgleichTests
{
    private const string Heimatadresse = "https://mys.test";

    static BeitragAbgleichTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly Func<RwiKarte, RwiKartenAnlage> _anlegen;
        private readonly Func<string, RwiWiderrufErgebnis> _widerruf;

        public RwiDoppel(
            Func<RwiKarte, RwiKartenAnlage>? anlegen = null,
            Func<string, RwiWiderrufErgebnis>? widerruf = null)
        {
            _anlegen = anlegen ?? (_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
            _widerruf = widerruf ?? (_ => RwiWiderrufErgebnis.Bestaetigt);
        }

        public int AnlegenAufrufe { get; private set; }
        public int WiderrufAufrufe { get; private set; }
        public string? LetzteKennung { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            AnlegenAufrufe++;
            return Task.FromResult(_anlegen(karte));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            WiderrufAufrufe++;
            LetzteKennung = kennung;
            return Task.FromResult(_widerruf(kennung));
        }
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
        string zustand = BeitragRegeln.ZustandUnveroeffentlicht)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            Zustand = zustand,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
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

    private static BeitragAbgleich Abgleich(IRwiZugriff? rwi)
    {
        var db = new MysDb(ConnectionString());
        return new BeitragAbgleich(
            new BeitragRepository(db),
            new BeitragAblaeufe(new BeitragRepository(db), new OrtRepository(db), rwi, Heimatadresse));
    }

    [Fact]
    public async Task Abgleich_nicht_indexiert_und_unveroeffentlicht_legt_Karte_an_und_veroeffentlicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(1, rwi.AnlegenAufrufe);
        Assert.Equal(0, rwi.WiderrufAufrufe);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht, gelesen.VeroeffentlichungsStatus);
        Assert.NotNull(gelesen.VeroeffentlichtAm);
        Assert.Equal(new AbgleichErgebnis(0, 1, 1, 0), ergebnis);
    }

    [Fact]
    public async Task Abgleich_indexiert_und_unveroeffentlicht_veroeffentlicht_ohne_PUT()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        Assert.True(await Ablauf(new RwiDoppel()).IndexierenAsync(beitragId));
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusIndexiert, vorher!.VeroeffentlichungsStatus);
        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(0, rwi.AnlegenAufrufe);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht, gelesen.VeroeffentlichungsStatus);
        Assert.NotNull(gelesen.VeroeffentlichtAm);
        Assert.Equal(new AbgleichErgebnis(0, 0, 1, 0), ergebnis);
    }

    [Fact]
    public async Task Abgleich_entwurf_wird_nicht_fortgesetzt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId, BeitragRegeln.ZustandEntwurf);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(0, rwi.AnlegenAufrufe);
        Assert.Equal(0, rwi.WiderrufAufrufe);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandEntwurf, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, gelesen.VeroeffentlichungsStatus);
        Assert.Null(gelesen.VeroeffentlichtAm);
        Assert.Equal(new AbgleichErgebnis(0, 0, 0, 0), ergebnis);
    }

    [Fact]
    public async Task Abgleich_widerrufen_und_geloescht_mit_offenem_Status_werden_nicht_indexiert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var widerrufenId = await BeitragAnlegenAsync(ortId, kontoId);
        await repository.ZustandSetzenAsync(widerrufenId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var geloeschtId = await BeitragAnlegenAsync(ortId, kontoId);
        await repository.ZustandSetzenAsync(geloeschtId, BeitragRegeln.ZustandGeloescht, DateTimeOffset.UtcNow);
        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(0, rwi.AnlegenAufrufe);
        Assert.Equal(0, rwi.WiderrufAufrufe);
        var widerrufen = await repository.LesenAsync(widerrufenId);
        var geloescht = await repository.LesenAsync(geloeschtId);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, widerrufen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, widerrufen.VeroeffentlichungsStatus);
        Assert.Equal(BeitragRegeln.WiderrufStatusNichtErforderlich, widerrufen.WiderrufStatus);
        Assert.Equal(BeitragRegeln.ZustandGeloescht, geloescht!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, geloescht.VeroeffentlichungsStatus);
        Assert.Equal(new AbgleichErgebnis(1, 0, 0, 0), ergebnis);
    }

    [Fact]
    public async Task Abgleich_Ausfall_beim_Indexieren_holt_im_zweiten_Lauf_nach()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var ausfall = true;
        var rwi = new RwiDoppel(_ => ausfall
            ? new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null)
            : new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        var erster = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(1, rwi.AnlegenAufrufe);
        var nachErstem = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, nachErstem!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, nachErstem.VeroeffentlichungsStatus);
        Assert.Null(nachErstem.VeroeffentlichtAm);
        Assert.Equal(new AbgleichErgebnis(0, 0, 0, 1), erster);

        ausfall = false;
        var zweiter = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(2, rwi.AnlegenAufrufe);
        var nachZweitem = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, nachZweitem!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht, nachZweitem.VeroeffentlichungsStatus);
        Assert.NotNull(nachZweitem.VeroeffentlichtAm);
        Assert.Equal(new AbgleichErgebnis(0, 1, 1, 0), zweiter);
    }

    [Fact]
    public async Task Abgleich_Widerruf_ausstehend_mit_leerem_Verfasser_widerruft_Karte()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        Assert.True(await Ablauf(new RwiDoppel()).IndexierenAsync(beitragId));
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var vorher = await repository.LesenAsync(beitragId);
        Assert.Null(vorher!.VerfasserKontoId);
        Assert.Equal(BeitragRegeln.WiderrufStatusAusstehend, vorher.WiderrufStatus);
        Assert.NotNull(vorher.RwiKennung);
        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(1, rwi.WiderrufAufrufe);
        Assert.Equal(vorher.RwiKennung, rwi.LetzteKennung);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen!.WiderrufStatus);
        Assert.NotNull(gelesen.RwiWiderrufenAm);
        Assert.Equal(new AbgleichErgebnis(1, 0, 0, 0), ergebnis);
    }

    [Fact]
    public async Task Abgleich_zweiter_Lauf_ist_idempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var rwi = new RwiDoppel();

        var erster = await Abgleich(rwi).AbgleichenAsync();
        var nachErstem = await repository.LesenAsync(beitragId);
        Assert.Equal(new AbgleichErgebnis(0, 1, 1, 0), erster);

        var zweiter = await Abgleich(rwi).AbgleichenAsync();
        var nachZweitem = await repository.LesenAsync(beitragId);

        Assert.Equal(1, rwi.AnlegenAufrufe);
        Assert.Equal(0, rwi.WiderrufAufrufe);
        Assert.Equal(nachErstem!.Zustand, nachZweitem!.Zustand);
        Assert.Equal(nachErstem.VeroeffentlichungsStatus, nachZweitem.VeroeffentlichungsStatus);
        Assert.Equal(nachErstem.VeroeffentlichtAm, nachZweitem.VeroeffentlichtAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);
        Assert.Equal(new AbgleichErgebnis(0, 0, 0, 0), zweiter);
    }

    [Fact]
    public async Task Abgleich_Zaehlwerte_stimmen_ueber_mehrere_Beitraege()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var offenId = await BeitragAnlegenAsync(ortId, kontoId);
        var indexiertId = await BeitragAnlegenAsync(ortId, kontoId);
        Assert.True(await Ablauf(new RwiDoppel()).IndexierenAsync(indexiertId));
        await BeitragAnlegenAsync(ortId, kontoId, BeitragRegeln.ZustandEntwurf);
        var widerrufenId = await BeitragAnlegenAsync(ortId, kontoId);
        Assert.True(await Ablauf(new RwiDoppel()).IndexierenAsync(widerrufenId));
        await repository.ZustandSetzenAsync(widerrufenId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var geloeschtId = await BeitragAnlegenAsync(ortId, kontoId);
        await repository.ZustandSetzenAsync(geloeschtId, BeitragRegeln.ZustandGeloescht, DateTimeOffset.UtcNow);

        var rwi = new RwiDoppel();

        var ergebnis = await Abgleich(rwi).AbgleichenAsync();

        Assert.Equal(1, rwi.WiderrufAufrufe);
        Assert.Equal(1, rwi.AnlegenAufrufe);
        Assert.Equal(new AbgleichErgebnis(1, 1, 2, 0), ergebnis);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, (await repository.LesenAsync(offenId))!.Zustand);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, (await repository.LesenAsync(indexiertId))!.Zustand);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, (await repository.LesenAsync(widerrufenId))!.WiderrufStatus);
    }
}
