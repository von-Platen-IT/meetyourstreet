using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class MeldeTests
{
    static MeldeTests()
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

    private static async Task<Guid> KontoAnlegenAsync(Guid ortId, string email, string anzeigename = "Anna")
    {
        var repository = new KontoRepository(new MysDb(ConnectionString()));
        return await repository.AnlegenAsync(new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = email,
            Anzeigename = anzeigename,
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

    private static MeldungAblaeufe MeldungAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new MeldungAblaeufe(new MeldungRepository(db));
    }

    private static SperreAblaeufe SperreAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new SperreAblaeufe(new SperreRepository(db));
    }

    private static KontaktAblaeufe KontaktAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new KontaktAblaeufe(
            new KontaktanfrageRepository(db),
            new GespraechRepository(db),
            new SperreRepository(db));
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
        return (ortId, a, b, c, beitragId);
    }

    [Fact]
    public async Task MeldenVerlangtPflichtfelderUndSpeichertZustandOffen()
    {
        var (_, a, _, _, beitragId) = await VorbereitenAsync();
        var ablauf = MeldungAblaeufe();

        var erfolg = await ablauf.MeldenAsync(a, MeldeRegeln.ZielArtBeitrag, beitragId, "Beleidigend");
        Assert.Equal(MeldungAblaufStatus.Erfolg, erfolg.Status);
        Assert.NotNull(erfolg.MeldungId);

        // Pflichtfelder: ziel_art, ziel_id und grund.
        var ohneGrund = await ablauf.MeldenAsync(a, MeldeRegeln.ZielArtBeitrag, beitragId, "   ");
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, ohneGrund.Status);

        var ohneZiel = await ablauf.MeldenAsync(a, MeldeRegeln.ZielArtBeitrag, Guid.Empty, "Grund");
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, ohneZiel.Status);

        var falscheArt = await ablauf.MeldenAsync(a, "unbekannt", beitragId, "Grund");
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, falscheArt.Status);

        var ohneMelder = await ablauf.MeldenAsync(Guid.Empty, MeldeRegeln.ZielArtBeitrag, beitragId, "Grund");
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, ohneMelder.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<(string Zustand, string Grund, Guid Melder)>(
            "SELECT zustand, grund, melder_konto_id FROM meldung WHERE meldung_id = @Id;",
            new { Id = erfolg.MeldungId!.Value });
        Assert.Equal(MeldeRegeln.MeldungOffen, zeile.Zustand);
        Assert.Equal("Beleidigend", zeile.Grund);
        Assert.Equal(a, zeile.Melder);
    }

    [Fact]
    public async Task EntscheidenSetztFelderUndVerbietetRueckweg()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = MeldungAblaeufe();

        var gemeldet = await ablauf.MeldenAsync(a, MeldeRegeln.ZielArtBeitrag, beitragId, "Spam");
        var meldungId = gemeldet.MeldungId!.Value;

        var geprueft = await ablauf.PruefenAsync(meldungId, b);
        Assert.Equal(MeldungAblaufStatus.Erfolg, geprueft.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zustand = await connection.QuerySingleAsync<(string Zustand, DateTimeOffset? BearbeitetAm)>(
                "SELECT zustand, bearbeitet_am FROM meldung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(MeldeRegeln.MeldungGeprueft, zustand.Zustand);
            Assert.NotNull(zustand.BearbeitetAm);
        }

        var entschieden = await ablauf.EntscheidenAsync(meldungId, b, "ausblenden");
        Assert.Equal(MeldungAblaufStatus.Erfolg, entschieden.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var zeile = await connection.QuerySingleAsync<(string Zustand, string? Entscheidung, Guid? Von, DateTimeOffset? Am)>(
                "SELECT zustand, entscheidung, entschieden_von_konto_id, entschieden_am FROM meldung WHERE meldung_id = @Id;",
                new { Id = meldungId });
            Assert.Equal(MeldeRegeln.MeldungEntschieden, zeile.Zustand);
            Assert.Equal("ausblenden", zeile.Entscheidung);
            Assert.Equal(b, zeile.Von);
            Assert.NotNull(zeile.Am);
        }

        // Der Uebergang von entschieden zurueck ist abgewiesen.
        var zurueck = await ablauf.PruefenAsync(meldungId, b);
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, zurueck.Status);

        var nochmal = await ablauf.EntscheidenAsync(meldungId, b, "keine_massnahme");
        Assert.Equal(MeldungAblaufStatus.Abgewiesen, nochmal.Status);
    }

    [Fact]
    public async Task SperreBlockiertKontaktanfrageInBeideRichtungenUndIstEindeutig()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var sperren = SperreAblaeufe();
        var kontakt = KontaktAblaeufe();

        var gesperrt = await sperren.SperrenAsync(a, b);
        Assert.Equal(SperreAblaufStatus.Erfolg, gesperrt.Status);
        Assert.NotNull(gesperrt.SperreId);

        // Eine aktive Sperre blockiert neue Anfragen in beide Richtungen.
        var vonA = await kontakt.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Blockiert, vonA.Status);

        var vonB = await kontakt.StellenAsync(b, a, beitragId);
        Assert.Equal(KontaktAblaufStatus.Blockiert, vonB.Status);

        // Eine zweite aktive Sperre derselben Richtung entsteht nicht.
        var zweite = await sperren.SperrenAsync(a, b);
        Assert.Equal(SperreAblaufStatus.Konflikt, zweite.Status);

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            var anzahl = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM sperre WHERE sperrer_konto_id = @A AND gesperrtes_konto_id = @B AND gueltig_bis IS NULL;",
                new { A = a, B = b });
            Assert.Equal(1, anzahl);
        }

        // Nach Aufhebung ist die Anfrage wieder moeglich.
        var aufgehoben = await sperren.AufhebenAsync(gesperrt.SperreId!.Value, a);
        Assert.Equal(SperreAblaufStatus.Erfolg, aufgehoben.Status);

        var danach = await kontakt.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, danach.Status);
    }

    [Fact]
    public async Task EigeneSperrenListetNurEigeneAktiveAbsteigendMitAnzeigename()
    {
        var (ortId, a, _, _, _) = await VorbereitenAsync();
        var b = await KontoAnlegenAsync(ortId, "bernd2@example.de", "Bernd");
        var c = await KontoAnlegenAsync(ortId, "carla2@example.de", "Carla");
        var d = await KontoAnlegenAsync(ortId, "dora@example.de", "Dora");

        var db = new MysDb(ConnectionString());
        var sperren = new SperreAblaeufe(new SperreRepository(db), null, new KontoRepository(db));

        var t1 = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddMinutes(5);
        var s1 = await sperren.SperrenAsync(a, b, t1);
        var s2 = await sperren.SperrenAsync(a, c, t2);
        var s3 = await sperren.SperrenAsync(a, d, t1);
        Assert.Equal(SperreAblaufStatus.Erfolg, s1.Status);
        Assert.Equal(SperreAblaufStatus.Erfolg, s2.Status);
        Assert.Equal(SperreAblaufStatus.Erfolg, s3.Status);

        // Eine selbst aufgehobene Sperre und eine fremde Sperre zaehlen nicht.
        var aufgehoben = await sperren.AufhebenAsync(s3.SperreId!.Value, a, t2);
        Assert.Equal(SperreAblaufStatus.Erfolg, aufgehoben.Status);
        var fremd = await sperren.SperrenAsync(b, c, t1);
        Assert.Equal(SperreAblaufStatus.Erfolg, fremd.Status);

        var eigene = await sperren.EigeneAsync(a);
        Assert.Equal(2, eigene.Count);
        Assert.Equal(s2.SperreId!.Value, eigene[0].Sperre.SperreId);
        Assert.Equal("Carla", eigene[0].Anzeigename);
        Assert.Equal(s1.SperreId!.Value, eigene[1].Sperre.SperreId);
        Assert.Equal("Bernd", eigene[1].Anzeigename);

        // Eine befristete Sperre (gueltig_bis gesetzt, aufgehoben_am gesetzt) erscheint nicht.
        var repository = new SperreRepository(db);
        var befristet = await repository.AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = a,
            GesperrtesKontoId = d,
            ErstelltAm = t1,
            GueltigBis = t1.AddHours(1),
            AufgehobenAm = t1
        });
        var vorAblauf = await sperren.EigeneAsync(a, t1.AddMinutes(30));
        Assert.DoesNotContain(vorAblauf, e => e.Sperre.SperreId == befristet);
        var nachAblauf = await sperren.EigeneAsync(a, t1.AddHours(2));
        Assert.DoesNotContain(nachAblauf, e => e.Sperre.SperreId == befristet);
    }

    [Fact]
    public async Task DritterMitBekannterGespraechskennungBleibtAbgewiesen()
    {
        var (_, a, b, c, beitragId) = await VorbereitenAsync();
        var kontakt = KontaktAblaeufe();
        var anfrage = await kontakt.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, anfrage.Status);
        var angenommen = await kontakt.AnnehmenAsync(anfrage.KontaktanfrageId!.Value, b);
        Assert.Equal(KontaktAblaufStatus.Erfolg, angenommen.Status);
        var gespraechId = angenommen.GespraechId!.Value;

        var db = new MysDb(ConnectionString());
        var nachrichten = new NachrichtAblaeufe(new NachrichtRepository(db), new GespraechRepository(db));
        var vonC = await nachrichten.SendenAsync(gespraechId, c, "Ich bin dabei!", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Abgewiesen, vonC.Status);
        var lesenC = await nachrichten.NachholenAsync(gespraechId, c, 0);
        Assert.Equal(NachrichtAblaufStatus.Abgewiesen, lesenC.Status);
        Assert.Empty(lesenC.Nachrichten);
    }

    [Fact]
    public void MeldungUndSperreHabenKeinenOeffentlichenWeg()
    {
        // Kein Ablauf liefert Melder, Grund oder Sperr-Eintraege nach aussen.
        var ergebnisTypen = new[] { typeof(MeldungAblaufErgebnis), typeof(SperreAblaufErgebnis) };
        foreach (var typ in ergebnisTypen)
        {
            var namen = typ.GetProperties().Select(p => p.Name).ToArray();
            Assert.DoesNotContain(namen, n => n.Contains("Grund", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(namen, n => n.Contains("Melder", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(namen, n => n.Contains("Sperrer", StringComparison.OrdinalIgnoreCase));
        }

        var ablaufTypen = new[] { typeof(MeldungAblaeufe), typeof(SperreAblaeufe) };
        foreach (var typ in ablaufTypen)
        {
            var methoden = typ.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            Assert.DoesNotContain(methoden, m => m.ReturnType == typeof(MeldungEintrag));
            Assert.DoesNotContain(methoden, m => m.ReturnType == typeof(SperreEintrag));
            Assert.DoesNotContain(methoden, m => m.ReturnType == typeof(IEnumerable<MeldungEintrag>));
            Assert.DoesNotContain(methoden, m => m.ReturnType == typeof(IEnumerable<SperreEintrag>));
        }
    }

    [Fact]
    public void MeldeAblaeufeNutzenKeinenRwiZugriff()
    {
        // Meldungen bleiben ohne RWI. Sperren geben seit MYS-13-07 nur das Verhaeltnis
        // blockiert ueber RwiVerhaeltnisAblaeufe hinaus, nie direkt IRwiZugriff/IRwiVerhaeltnisse.
        var meldungFelder = typeof(MeldungAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(meldungFelder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));

        var sperreFelder = typeof(SperreAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.All(sperreFelder, f => Assert.Equal(typeof(RwiVerhaeltnisAblaeufe), f.FieldType));
    }
}
