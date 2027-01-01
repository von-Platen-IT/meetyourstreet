using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class HilfeZusageTests
{
    static HilfeZusageTests()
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

    private static HilfeAblaeufe HilfeAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new HilfeAblaeufe(new HilfegesuchRepository(db), new BeitragRepository(db));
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
    public async Task SchemaEnthaeltHilfegesuchUndZusageMitSpalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        foreach (var tabelle in new[] { "hilfegesuch", "zusage" })
        {
            var gefunden = await connection.ExecuteScalarAsync<string?>(
                "SELECT to_regclass(@Name)::text;", new { Name = "public." + tabelle });
            Assert.Equal(tabelle, gefunden);
        }

        var erwartet = new Dictionary<string, string[]>
        {
            ["hilfegesuch"] = new[]
            {
                "hilfegesuch_id", "beitrag_id", "suchende_konto_id", "stand", "eroeffnet_am",
                "stand_geaendert_am", "geschlossen_am", "wiedereroeffnet_am", "hinweis"
            },
            ["zusage"] = new[]
            {
                "zusage_id", "beitrag_id", "konto_id", "zustand", "zugesagt_am", "zurueckgezogen_am"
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
    public async Task EroeffnenNurAusEigenemVeroeffentlichtenBeitrag()
    {
        var (ortId, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = HilfeAblaeufe();

        // Fremder Beitrag wird abgewiesen.
        var fremd = await ablauf.EroeffnenAsync(beitragId, b);
        Assert.Equal(HilfeAblaufStatus.Abgewiesen, fremd.Status);

        // Unveroeffentlichter eigener Beitrag wird abgewiesen.
        var entwurfId = await BeitragAnlegenAsync(ortId, a);
        var entwurf = await ablauf.EroeffnenAsync(entwurfId, a);
        Assert.Equal(HilfeAblaufStatus.Abgewiesen, entwurf.Status);

        // Eigener, veroeffentlichter Beitrag wird angenommen.
        var eigen = await ablauf.EroeffnenAsync(beitragId, a);
        Assert.Equal(HilfeAblaufStatus.Erfolg, eigen.Status);
        Assert.True(eigen.Neu);
        Assert.NotNull(eigen.HilfegesuchId);
    }

    [Fact]
    public async Task ZweiterEroeffnungsversuchErzeugtKeinZweitesHilfegesuch()
    {
        var (_, a, _, _, beitragId) = await VorbereitenAsync();
        var ablauf = HilfeAblaeufe();

        var erste = await ablauf.EroeffnenAsync(beitragId, a);
        var zweite = await ablauf.EroeffnenAsync(beitragId, a);

        Assert.Equal(HilfeAblaufStatus.Erfolg, zweite.Status);
        Assert.False(zweite.Neu);
        Assert.Equal(erste.HilfegesuchId, zweite.HilfegesuchId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM hilfegesuch WHERE beitrag_id = @Id;", new { Id = beitragId });
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task NurSuchendePersonAendertStandUndZeitpunkteWerdenGesetzt()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = HilfeAblaeufe();
        var eroeffnet = await ablauf.EroeffnenAsync(beitragId, a);
        var id = eroeffnet.HilfegesuchId!.Value;

        var t1 = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        var t4 = new DateTimeOffset(2026, 12, 26, 13, 0, 0, TimeSpan.Zero);
        var t5 = new DateTimeOffset(2026, 12, 26, 14, 0, 0, TimeSpan.Zero);

        // Ein Dritter wird abgewiesen.
        var dritter = await ablauf.HilfeGefundenAsync(id, b, t1);
        Assert.Equal(HilfeAblaufStatus.Abgewiesen, dritter.Status);

        // gesucht -> hilfe_gefunden
        var gefunden = await ablauf.HilfeGefundenAsync(id, a, t1);
        Assert.Equal(HilfeAblaufStatus.Erfolg, gefunden.Status);

        // hilfe_gefunden -> erledigt setzt geschlossen_am
        var erledigt = await ablauf.ErledigenAsync(id, a, t2);
        Assert.Equal(HilfeAblaufStatus.Erfolg, erledigt.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<HilfegesuchEintrag>(
                "SELECT * FROM hilfegesuch WHERE hilfegesuch_id = @Id;", new { Id = id });
            Assert.Equal(HilfeRegeln.StandErledigt, zeile.Stand);
            Assert.Equal(t2, zeile.GeschlossenAm);
            Assert.Equal(t2, zeile.StandGeaendertAm);
            Assert.Null(zeile.WiedereroeffnetAm);
        }

        // erledigt -> gesucht (Wiedereroeffnen) setzt wiedereroeffnet_am
        var wieder = await ablauf.WiedereroeffnenAsync(id, a, t3);
        Assert.Equal(HilfeAblaufStatus.Erfolg, wieder.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<HilfegesuchEintrag>(
                "SELECT * FROM hilfegesuch WHERE hilfegesuch_id = @Id;", new { Id = id });
            Assert.Equal(HilfeRegeln.StandGesucht, zeile.Stand);
            Assert.Equal(t3, zeile.WiedereroeffnetAm);
            Assert.Equal(t3, zeile.StandGeaendertAm);
        }

        // gesucht -> hilfe_gefunden -> gesucht (Ruecknahme)
        Assert.Equal(HilfeAblaufStatus.Erfolg, (await ablauf.HilfeGefundenAsync(id, a, t4)).Status);
        var ruecknahme = await ablauf.RuecknahmeAsync(id, a, t5);
        Assert.Equal(HilfeAblaufStatus.Erfolg, ruecknahme.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<HilfegesuchEintrag>(
                "SELECT * FROM hilfegesuch WHERE hilfegesuch_id = @Id;", new { Id = id });
            Assert.Equal(HilfeRegeln.StandGesucht, zeile.Stand);
            Assert.Equal(t5, zeile.StandGeaendertAm);
        }
    }

    [Fact]
    public async Task OffeneListeNurGesucht()
    {
        var (ortId, a, _, _, _) = await VorbereitenAsync();
        var ablauf = HilfeAblaeufe();

        var b1 = await BeitragAnlegenAsync(ortId, a);
        var b2 = await BeitragAnlegenAsync(ortId, a);
        var b3 = await BeitragAnlegenAsync(ortId, a);
        await BeitragVeroeffentlichenAsync(b1);
        await BeitragVeroeffentlichenAsync(b2);
        await BeitragVeroeffentlichenAsync(b3);

        var h1 = await ablauf.EroeffnenAsync(b1, a);
        var h2 = await ablauf.EroeffnenAsync(b2, a);
        var h3 = await ablauf.EroeffnenAsync(b3, a);
        Assert.Equal(HilfeAblaufStatus.Erfolg, h1.Status);
        Assert.Equal(HilfeAblaufStatus.Erfolg, h2.Status);
        Assert.Equal(HilfeAblaufStatus.Erfolg, h3.Status);

        // h2 auf hilfe_gefunden, h3 auf erledigt.
        Assert.Equal(HilfeAblaufStatus.Erfolg, (await ablauf.HilfeGefundenAsync(h2.HilfegesuchId!.Value, a)).Status);
        Assert.Equal(HilfeAblaufStatus.Erfolg, (await ablauf.HilfeGefundenAsync(h3.HilfegesuchId!.Value, a)).Status);
        Assert.Equal(HilfeAblaufStatus.Erfolg, (await ablauf.ErledigenAsync(h3.HilfegesuchId!.Value, a)).Status);

        var repository = new HilfegesuchRepository(new MysDb(ConnectionString()));
        var offen = await repository.OffeneListeAsync();

        Assert.Single(offen);
        Assert.Equal(h1.HilfegesuchId, offen[0].HilfegesuchId);
        Assert.Equal(HilfeRegeln.StandGesucht, offen[0].Stand);
        Assert.DoesNotContain(offen, h => h.HilfegesuchId == h2.HilfegesuchId);
        Assert.DoesNotContain(offen, h => h.HilfegesuchId == h3.HilfegesuchId);
    }

    [Fact]
    public async Task ZusageDoppelteBetoetigungRuecknahmeUndReaktivierung()
    {
        var (_, _, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = ZusageAblaeufe();

        var erste = await ablauf.ZusagenAsync(beitragId, b);
        Assert.Equal(ZusageAblaufStatus.Erfolg, erste.Status);
        Assert.True(erste.Neu);

        var zweite = await ablauf.ZusagenAsync(beitragId, b);
        Assert.Equal(ZusageAblaufStatus.Erfolg, zweite.Status);
        Assert.False(zweite.Neu);
        Assert.Equal(erste.ZusageId, zweite.ZusageId);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var anzahl = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
                new { B = beitragId, K = b });
            Assert.Equal(1, anzahl);
        }

        var zurueck = await ablauf.ZuruecknehmenAsync(beitragId, b);
        Assert.Equal(ZusageAblaufStatus.Erfolg, zurueck.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<ZusageEintrag>(
                "SELECT * FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
                new { B = beitragId, K = b });
            Assert.Equal(ZusageRegeln.ZustandZurueckgezogen, zeile.Zustand);
            Assert.NotNull(zeile.ZurueckgezogenAm);
        }

        var erneut = await ablauf.ZusagenAsync(beitragId, b);
        Assert.Equal(ZusageAblaufStatus.Erfolg, erneut.Status);
        Assert.Equal(erste.ZusageId, erneut.ZusageId);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var anzahl = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
                new { B = beitragId, K = b });
            Assert.Equal(1, anzahl);
            var zeile = await connection.QuerySingleAsync<ZusageEintrag>(
                "SELECT * FROM zusage WHERE beitrag_id = @B AND konto_id = @K;",
                new { B = beitragId, K = b });
            Assert.Equal(ZusageRegeln.ZustandZugesagt, zeile.Zustand);
            Assert.Null(zeile.ZurueckgezogenAm);
        }
    }

    [Fact]
    public async Task ZusagelisteNurVerfasserSiehtSie()
    {
        var (_, a, b, c, beitragId) = await VorbereitenAsync();
        var ablauf = ZusageAblaeufe();

        Assert.Equal(ZusageAblaufStatus.Erfolg, (await ablauf.ZusagenAsync(beitragId, b)).Status);
        Assert.Equal(ZusageAblaufStatus.Erfolg, (await ablauf.ZusagenAsync(beitragId, c)).Status);

        // Verfasser A (Organisation) sieht die Liste.
        var vonA = await ablauf.ZusagelisteAsync(beitragId, a);
        Assert.Equal(ZusageAblaufStatus.Erfolg, vonA.Status);
        Assert.Equal(2, vonA.Zusagen.Count);

        // Dritte sehen sie nicht.
        var vonB = await ablauf.ZusagelisteAsync(beitragId, b);
        Assert.Equal(ZusageAblaufStatus.Abgewiesen, vonB.Status);
        Assert.Empty(vonB.Zusagen);

        var vonC = await ablauf.ZusagelisteAsync(beitragId, c);
        Assert.Equal(ZusageAblaufStatus.Abgewiesen, vonC.Status);
        Assert.Empty(vonC.Zusagen);
    }

    [Fact]
    public void HilfeZusageAblaeufeNutzenKeinenRwiZugriff()
    {
        var typen = new[] { typeof(HilfeAblaeufe), typeof(ZusageAblaeufe) };
        foreach (var typ in typen)
        {
            var felder = typ.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.DoesNotContain(felder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));
        }
    }
}
