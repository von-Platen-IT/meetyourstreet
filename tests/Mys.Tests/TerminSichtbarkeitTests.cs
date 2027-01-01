using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// A11 zeigt nur Termine lesbarer Beitraege, und das Loeschen nimmt den Termin mit
/// (E-MYS-164, WP-12-20).
/// </summary>
public class TerminSichtbarkeitTests
{
    static TerminSichtbarkeitTests()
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

    private static async Task<Guid> OrtAnlegenAsync(string geonamesId = "2813786", string name = "Wassenberg")
    {
        var repository = new OrtRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new OrtEintrag
        {
            GeonamesId = geonamesId,
            Land = "DE",
            Name = name,
            NameNormalisiert = name.ToLowerInvariant(),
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

    private static async Task<Guid> BeitragAnlegenAsync(
        Guid ortId,
        Guid kontoId,
        string kreis = "nachbarschaft",
        string zustand = BeitragRegeln.ZustandVeroeffentlicht)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var jetzt = DateTimeOffset.UtcNow;
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Termin",
            Kreis = kreis,
            Text = "Ein Terminbeitrag fuer den Ort.",
            Zustand = zustand,
            VeroeffentlichungsStatus = zustand == BeitragRegeln.ZustandVeroeffentlicht
                ? BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht
                : BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            VeroeffentlichtAm = zustand == BeitragRegeln.ZustandVeroeffentlicht ? jetzt : null,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static TerminRepository Repository() => new(new MysDb(ConnectionString()));

    private static TerminEintrag NeuerTermin(Guid ortId, Guid beitragId)
    {
        return new TerminEintrag
        {
            BeitragId = beitragId,
            OrtId = ortId,
            Titel = "Sommerfest",
            Beschreibung = "Ein Termin im Ortskalender.",
            BeginnAm = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            EndeAm = new DateTimeOffset(2026, 7, 1, 20, 0, 0, TimeSpan.Zero),
            Zeitzone = "Europe/Berlin",
            Ganztaegig = false,
            Kostenlos = true,
            Veranstalter = "Heimatverein",
            Sichtbarkeit = TerminRegeln.SichtbarkeitOeffentlich,
            Zustand = TerminRegeln.ZustandGeplant
        };
    }

    private static readonly DateTimeOffset Von = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Bis = new(2026, 7, 2, 0, 0, 0, TimeSpan.Zero);

    private static async Task<(Guid OrtId, Guid KontoId)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        return (ortId, kontoId);
    }

    [Fact]
    public async Task GeloeschterBeitragNimmtDenTerminMit()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortId, beitragId));

        var ablauf = new BeitragAblaeufe(
            new BeitragRepository(new MysDb(ConnectionString())),
            new OrtRepository(new MysDb(ConnectionString())),
            null,
            null);
        var ergebnis = await ablauf.LoeschenAsync(beitragId, kontoId);
        Assert.Equal(BeitragAnlegenFehler.Keiner, ergebnis.Fehler);
        Assert.True(ergebnis.Geloescht);

        var liste = await repository.ListeOeffentlicherAsync(ortId, Von, Bis, kontoId);
        Assert.DoesNotContain(terminId, liste.Select(x => x.TerminId));

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM termin WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(0, anzahl);
    }

    [Fact]
    public async Task AusgeblendeterBeitragFehltInDerListe()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortId, beitragId));

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var meldungId = await connection.ExecuteScalarAsync<Guid>(
                """
                INSERT INTO meldung (melder_konto_id, ziel_art, ziel_id, grund, zustand,
                                     erstellt_am, entscheidung, entschieden_von_konto_id, entschieden_am)
                VALUES (@Melder, 'beitrag', @Ziel, 'Unpassend', 'entschieden',
                        @Jetzt, 'ausblenden', @Melder, @Jetzt)
                RETURNING meldung_id;
                """, new { Melder = kontoId, Ziel = beitragId, Jetzt = DateTimeOffset.UtcNow });
            await connection.ExecuteAsync(
                """
                INSERT INTO moderationsentscheidung (meldung_id, moderator_konto_id, entscheidung,
                                                     begruendung, erstellt_am, gueltig_bis)
                VALUES (@MeldungId, @Moderator, 'ausblenden', 'Ausgeblendet', @Jetzt, NULL);
                """, new { MeldungId = meldungId, Moderator = kontoId, Jetzt = DateTimeOffset.UtcNow });
        }

        var liste = await repository.ListeOeffentlicherAsync(ortId, Von, Bis, kontoId);
        Assert.DoesNotContain(terminId, liste.Select(x => x.TerminId));
    }

    [Fact]
    public async Task UnveroeffentlichterBeitragFehltInDerListe()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var beitragId = await BeitragAnlegenAsync(
            ortId, kontoId, zustand: BeitragRegeln.ZustandUnveroeffentlicht);
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortId, beitragId));

        var liste = await repository.ListeOeffentlicherAsync(ortId, Von, Bis, kontoId);
        Assert.DoesNotContain(terminId, liste.Select(x => x.TerminId));
    }

    [Fact]
    public async Task HeimatortBeitragIstNurImEigenenOrtSichtbar()
    {
        var (ortA, verfasserId) = await VorbereitenAsync();
        var ortB = await OrtAnlegenAsync("2813787", "Orsbeck");
        var leserA = await KontoAnlegenAsync(ortA, "leser-a@example.de");
        var leserB = await KontoAnlegenAsync(ortB, "leser-b@example.de");

        var beitragId = await BeitragAnlegenAsync(ortA, verfasserId, kreis: "heimatort");
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortA, beitragId));

        var imEigenenOrt = await repository.ListeOeffentlicherAsync(ortA, Von, Bis, leserA);
        Assert.Contains(terminId, imEigenenOrt.Select(x => x.TerminId));

        var imFremdenOrt = await repository.ListeOeffentlicherAsync(ortA, Von, Bis, leserB);
        Assert.DoesNotContain(terminId, imFremdenOrt.Select(x => x.TerminId));
    }

    [Fact]
    public async Task GesperrterVerfasserTerminFehltFuerDenLeser()
    {
        var (ortId, verfasserId) = await VorbereitenAsync();
        var leserId = await KontoAnlegenAsync(ortId, "leser@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, verfasserId);
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortId, beitragId));

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                """
                INSERT INTO sperre (sperrer_konto_id, gesperrtes_konto_id, erstellt_am, gueltig_bis)
                VALUES (@Sperrer, @Gesperrt, @Jetzt, NULL);
                """, new { Sperrer = leserId, Gesperrt = verfasserId, Jetzt = DateTimeOffset.UtcNow });
        }

        var liste = await repository.ListeOeffentlicherAsync(ortId, Von, Bis, leserId);
        Assert.DoesNotContain(terminId, liste.Select(x => x.TerminId));
    }

    [Fact]
    public async Task VeroeffentlichterUndAbgesagterTerminBleibenSichtbar()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(
            NeuerTermin(ortId, await BeitragAnlegenAsync(ortId, kontoId)));
        var abgesagtId = await repository.AnlegenAsync(
            NeuerTermin(ortId, await BeitragAnlegenAsync(ortId, kontoId)));
        await repository.ZustandSetzenAsync(
            abgesagtId, TerminRegeln.ZustandAbgesagt, DateTimeOffset.UtcNow, "Faellt aus");

        var mitLeser = await repository.ListeOeffentlicherAsync(ortId, Von, Bis, kontoId);
        var ids = mitLeser.Select(x => x.TerminId).ToList();
        Assert.Contains(terminId, ids);
        Assert.Contains(abgesagtId, ids);

        var ohneLeser = await repository.ListeOeffentlicherAsync(ortId, Von, Bis);
        var idsOhne = ohneLeser.Select(x => x.TerminId).ToList();
        Assert.Contains(terminId, idsOhne);
        Assert.Contains(abgesagtId, idsOhne);
    }
}
