using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragVeroeffentlichungTests
{
    private const string Heimatadresse = "https://mys.test";

    static BeitragVeroeffentlichungTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly Func<RwiKarte, RwiKartenAnlage> _antwort;

        public RwiDoppel(Func<RwiKarte, RwiKartenAnlage> antwort)
        {
            _antwort = antwort;
        }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(_antwort(karte));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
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

    private static async Task<Guid> BeitragAnlegenAsync(Guid ortId, Guid kontoId, DateTimeOffset? veroeffentlichtAm = null)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            VeroeffentlichtAm = veroeffentlichtAm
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

    private static async Task<Guid> IndexiertenBeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        DateTimeOffset? veroeffentlichtAm = null)
    {
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId, veroeffentlichtAm);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        var ok = await Ablauf(rwi).IndexierenAsync(beitragId);
        Assert.True(ok);
        return beitragId;
    }

    [Fact]
    public async Task Veroeffentlichen_setzt_zustand_status_und_zeitpunkt_aus_rwi()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = await repository.LesenAsync(beitragId);
        Assert.NotNull(vorher!.RwiVeroeffentlichtAm);

        var erfolg = await Ablauf(null).VeroeffentlichenAsync(beitragId);

        Assert.True(erfolg);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht, gelesen.VeroeffentlichungsStatus);
        Assert.Equal(vorher.RwiVeroeffentlichtAm, gelesen.VeroeffentlichtAm);
    }

    [Fact]
    public async Task Veroeffentlichen_zweiter_Aufruf_ist_idempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        Assert.True(await Ablauf(null).VeroeffentlichenAsync(beitragId));
        var nachErstem = await repository.LesenAsync(beitragId);

        Assert.True(await Ablauf(null).VeroeffentlichenAsync(beitragId));
        var nachZweitem = await repository.LesenAsync(beitragId);

        Assert.Equal(nachErstem!.Zustand, nachZweitem!.Zustand);
        Assert.Equal(nachErstem.VeroeffentlichungsStatus, nachZweitem.VeroeffentlichungsStatus);
        Assert.Equal(nachErstem.VeroeffentlichtAm, nachZweitem.VeroeffentlichtAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);
    }

    [Fact]
    public async Task Veroeffentlichen_ohne_indexiert_erfolgt_nicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var erfolg = await Ablauf(null).VeroeffentlichenAsync(beitragId);

        Assert.False(erfolg);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, gelesen.VeroeffentlichungsStatus);
        Assert.Null(gelesen.VeroeffentlichtAm);
    }

    [Fact]
    public async Task Veroeffentlichen_bei_fehlgeschlagen_erfolgt_nicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Kollision, null));
        Assert.True(await Ablauf(rwi).IndexierenAsync(beitragId));
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var erfolg = await Ablauf(null).VeroeffentlichenAsync(beitragId);

        Assert.False(erfolg);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusFehlgeschlagen, gelesen.VeroeffentlichungsStatus);
    }

    [Fact]
    public async Task Veroeffentlichen_bei_widerrufen_und_geloescht_erfolgt_nicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var widerrufenId = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        await repository.ZustandSetzenAsync(widerrufenId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var geloeschtId = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        await repository.ZustandSetzenAsync(geloeschtId, BeitragRegeln.ZustandGeloescht, DateTimeOffset.UtcNow);

        Assert.False(await Ablauf(null).VeroeffentlichenAsync(widerrufenId));
        Assert.False(await Ablauf(null).VeroeffentlichenAsync(geloeschtId));

        var widerrufen = await repository.LesenAsync(widerrufenId);
        var geloescht = await repository.LesenAsync(geloeschtId);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, widerrufen!.Zustand);
        Assert.Equal(BeitragRegeln.ZustandGeloescht, geloescht!.Zustand);
    }

    [Fact]
    public async Task Veroeffentlichen_ohne_rwi_zeitpunkt_nimmt_aktuellen_zeitpunkt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        await connection.ExecuteAsync(
            "UPDATE beitrag SET rwi_veroeffentlicht_am = NULL WHERE beitrag_id = @BeitragId;",
            new { BeitragId = beitragId });
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = DateTimeOffset.UtcNow;

        var erfolg = await Ablauf(null).VeroeffentlichenAsync(beitragId);

        Assert.True(erfolg);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandVeroeffentlicht, gelesen!.Zustand);
        Assert.NotNull(gelesen.VeroeffentlichtAm);
        Assert.True(gelesen.VeroeffentlichtAm >= vorher.AddSeconds(-1));
        Assert.True(gelesen.VeroeffentlichtAm <= DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task Pinnwand_zeigt_Beitrag_vor_Veröffentlichen_nicht_und_danach_genau_einmal()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var repository = new BeitragRepository(new MysDb(ConnectionString()));

        var aelter = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        var juenger = await IndexiertenBeitragAnlegenAsync(ortId, kontoId);
        await connection.ExecuteAsync(
            "UPDATE beitrag SET rwi_veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
            new { Am = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero), Id = aelter });
        await connection.ExecuteAsync(
            "UPDATE beitrag SET rwi_veroeffentlicht_am = @Am WHERE beitrag_id = @Id;",
            new { Am = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero), Id = juenger });

        var vorher = await repository.PinnwandAsync(ortId, null, null, 10);
        Assert.Empty(vorher);

        Assert.True(await Ablauf(null).VeroeffentlichenAsync(aelter));
        Assert.True(await Ablauf(null).VeroeffentlichenAsync(juenger));

        var nachher = await repository.PinnwandAsync(ortId, null, null, 10);
        Assert.Equal(2, nachher.Count);
        Assert.Equal(juenger, nachher[0].BeitragId);
        Assert.Equal(aelter, nachher[1].BeitragId);
        Assert.Equal(1, nachher.Count(b => b.BeitragId == aelter));
        Assert.Equal(1, nachher.Count(b => b.BeitragId == juenger));
    }
}
