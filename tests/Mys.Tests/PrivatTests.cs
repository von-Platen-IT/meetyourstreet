using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class PrivatTests
{
    static PrivatTests()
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

    private static KontaktAblaeufe KontaktAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new KontaktAblaeufe(new KontaktanfrageRepository(db), new GespraechRepository(db));
    }

    private static NachrichtAblaeufe NachrichtAblaeufe()
    {
        var db = new MysDb(ConnectionString());
        return new NachrichtAblaeufe(new NachrichtRepository(db), new GespraechRepository(db));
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

    private static async Task<Guid> GespraechStartenAsync(Guid a, Guid b, Guid beitragId)
    {
        var ablauf = KontaktAblaeufe();
        var anfrage = await ablauf.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, anfrage.Status);
        var angenommen = await ablauf.AnnehmenAsync(anfrage.KontaktanfrageId!.Value, b);
        Assert.Equal(KontaktAblaufStatus.Erfolg, angenommen.Status);
        return angenommen.GespraechId!.Value;
    }

    [Fact]
    public async Task SchemaEnthaeltVierNeueTabellenUndSpalten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        foreach (var tabelle in new[] { "kontaktanfrage", "gespraech", "gespraech_teilnehmer", "nachricht" })
        {
            var gefunden = await connection.ExecuteScalarAsync<string?>(
                "SELECT to_regclass(@Name)::text;", new { Name = "public." + tabelle });
            Assert.Equal(tabelle, gefunden);
        }

        var erwartet = new Dictionary<string, string[]>
        {
            ["kontaktanfrage"] = new[]
            {
                "kontaktanfrage_id", "von_konto_id", "an_konto_id", "bezug_beitrag_id",
                "zustand", "erstellt_am", "beantwortet_am", "beendet_am", "hinweis"
            },
            ["gespraech"] = new[]
            {
                "gespraech_id", "art", "kontaktanfrage_id", "initiative_id",
                "zustand", "erstellt_am", "beendet_am"
            },
            ["gespraech_teilnehmer"] = new[]
            {
                "gespraech_id", "konto_id", "rolle", "gueltig_von", "gueltig_bis", "ausgetreten_am",
                "zuletzt_gelesen_am"
            },
            ["nachricht"] = new[]
            {
                "nachricht_id", "gespraech_id", "absender_konto_id", "text", "gesendet_am",
                "bearbeitet_am", "geloescht_am", "zustand", "idempotenz_schluessel", "sequenz"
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
    public async Task AnfrageStellenZeigtAbsenderUndBezugOhneFreienText()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = KontaktAblaeufe();

        var ergebnis = await ablauf.StellenAsync(a, b, beitragId);

        Assert.Equal(KontaktAblaufStatus.Erfolg, ergebnis.Status);
        Assert.True(ergebnis.Neu);
        Assert.NotNull(ergebnis.KontaktanfrageId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zeile = await connection.QuerySingleAsync<KontaktanfrageEintrag>(
            "SELECT * FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
            new { Id = ergebnis.KontaktanfrageId });
        Assert.Equal(a, zeile.VonKontoId);
        Assert.Equal(b, zeile.AnKontoId);
        Assert.Equal(beitragId, zeile.BezugBeitragId);
        Assert.Equal(PrivatRegeln.KontaktanfrageOffen, zeile.Zustand);

        var spalten = (await connection.QueryAsync<string>(
            "SELECT column_name FROM information_schema.columns WHERE table_name = 'kontaktanfrage';")).ToHashSet();
        Assert.DoesNotContain("text", spalten);
        Assert.DoesNotContain("nachricht", spalten);
    }

    [Fact]
    public async Task ZweiteBestaetigungErzeugtKeineZweiteOffeneAnfrage()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = KontaktAblaeufe();

        var erste = await ablauf.StellenAsync(a, b, beitragId);
        var zweite = await ablauf.StellenAsync(a, b, beitragId);

        Assert.Equal(KontaktAblaufStatus.Erfolg, zweite.Status);
        Assert.False(zweite.Neu);
        Assert.Equal(erste.KontaktanfrageId, zweite.KontaktanfrageId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM kontaktanfrage WHERE von_konto_id = @A AND an_konto_id = @B AND zustand = 'offen';",
            new { A = a, B = b });
        Assert.Equal(1, anzahl);
    }

    [Fact]
    public async Task AnnehmenLegtGenauEinEinzelgespraechUndZweiTeilnehmerAn()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = KontaktAblaeufe();
        var anfrage = await ablauf.StellenAsync(a, b, beitragId);

        var ergebnis = await ablauf.AnnehmenAsync(anfrage.KontaktanfrageId!.Value, b);

        Assert.Equal(KontaktAblaufStatus.Erfolg, ergebnis.Status);
        Assert.NotNull(ergebnis.GespraechId);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anfrageZeile = await connection.QuerySingleAsync<KontaktanfrageEintrag>(
            "SELECT * FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
            new { Id = anfrage.KontaktanfrageId });
        Assert.Equal(PrivatRegeln.KontaktanfrageAngenommen, anfrageZeile.Zustand);
        Assert.NotNull(anfrageZeile.BeantwortetAm);

        var gespraeche = (await connection.QueryAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE kontaktanfrage_id = @Id;",
            new { Id = anfrage.KontaktanfrageId })).ToList();
        Assert.Single(gespraeche);
        Assert.Equal(PrivatRegeln.GespraechArtEinzel, gespraeche[0].Art);
        Assert.Equal(PrivatRegeln.GespraechAktiv, gespraeche[0].Zustand);

        var teilnehmer = (await connection.QueryAsync<GespraechTeilnehmerEintrag>(
            "SELECT * FROM gespraech_teilnehmer WHERE gespraech_id = @Id;",
            new { Id = ergebnis.GespraechId })).ToList();
        Assert.Equal(2, teilnehmer.Count);
        Assert.Contains(teilnehmer, t => t.KontoId == a && t.Rolle == PrivatRegeln.RolleMitglied && t.GueltigBis is null);
        Assert.Contains(teilnehmer, t => t.KontoId == b && t.Rolle == PrivatRegeln.RolleMitglied && t.GueltigBis is null);
    }

    [Fact]
    public async Task AblehnenErzeugtKeinGespraechUndBlockiertErneuteAnfrageOhneRichtungswechsel()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = KontaktAblaeufe();
        var anfrage = await ablauf.StellenAsync(a, b, beitragId);

        var abgelehnt = await ablauf.AblehnenAsync(anfrage.KontaktanfrageId!.Value, b);
        Assert.Equal(KontaktAblaufStatus.Erfolg, abgelehnt.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var gespraeche = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM gespraech WHERE kontaktanfrage_id = @Id;",
            new { Id = anfrage.KontaktanfrageId });
        Assert.Equal(0, gespraeche);

        var erneut = await ablauf.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Blockiert, erneut.Status);

        // Richtungswechsel: die zuvor ablehnende Person B richtet eine Anfrage an A.
        var richtungswechsel = await ablauf.StellenAsync(b, a, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, richtungswechsel.Status);
        Assert.True(richtungswechsel.Neu);

        // Danach ist A -> B wieder moeglich.
        var danach = await ablauf.StellenAsync(a, b, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, danach.Status);
        Assert.True(danach.Neu);
    }

    [Fact]
    public async Task ZurueckziehenSetztZustandUndBeendenBeendetZugriff()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var ablauf = KontaktAblaeufe();

        var anfrage = await ablauf.StellenAsync(a, b, beitragId);
        var zurueck = await ablauf.ZurueckziehenAsync(anfrage.KontaktanfrageId!.Value, a);
        Assert.Equal(KontaktAblaufStatus.Erfolg, zurueck.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var zustand = await connection.ExecuteScalarAsync<string>(
            "SELECT zustand FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
            new { Id = anfrage.KontaktanfrageId });
        Assert.Equal(PrivatRegeln.KontaktanfrageZurueckgezogen, zustand);

        // Nach Ruecknahme ist A -> B blockiert; der Richtungswechsel B -> A startet das Gespraech.
        var anfrage2 = await ablauf.StellenAsync(b, a, beitragId);
        Assert.Equal(KontaktAblaufStatus.Erfolg, anfrage2.Status);
        var angenommen = await ablauf.AnnehmenAsync(anfrage2.KontaktanfrageId!.Value, a);
        Assert.Equal(KontaktAblaufStatus.Erfolg, angenommen.Status);
        var gespraechId = angenommen.GespraechId!.Value;
        var nachrichten = NachrichtAblaeufe();
        var gesendet = await nachrichten.SendenAsync(gespraechId, a, "Hallo Bernd!", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, gesendet.Status);

        var beendet = await ablauf.BeendenAsync(gespraechId, a);
        Assert.Equal(KontaktAblaufStatus.Erfolg, beendet.Status);

        var nachBeenden = await nachrichten.SendenAsync(gespraechId, a, "Noch da?", "s-2");
        Assert.Equal(NachrichtAblaufStatus.Abgewiesen, nachBeenden.Status);
    }

    [Fact]
    public async Task ZugriffNurFuerDieZweiTeilnehmerAuchBeiBekannterKennung()
    {
        var (_, a, b, c, beitragId) = await VorbereitenAsync();
        var gespraechId = await GespraechStartenAsync(a, b, beitragId);
        var nachrichten = NachrichtAblaeufe();

        var vonA = await nachrichten.SendenAsync(gespraechId, a, "Hallo Bernd!", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, vonA.Status);

        var vonB = await nachrichten.SendenAsync(gespraechId, b, "Hallo Anna!", "s-2");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, vonB.Status);

        var vonC = await nachrichten.SendenAsync(gespraechId, c, "Ich bin dabei!", "s-3");
        Assert.Equal(NachrichtAblaufStatus.Abgewiesen, vonC.Status);

        var lesenC = await nachrichten.NachholenAsync(gespraechId, c, 0);
        Assert.Equal(NachrichtAblaufStatus.Abgewiesen, lesenC.Status);
        Assert.Empty(lesenC.Nachrichten);

        var lesenA = await nachrichten.NachholenAsync(gespraechId, a, 0);
        Assert.Equal(NachrichtAblaufStatus.Erfolg, lesenA.Status);
        Assert.Equal(2, lesenA.Nachrichten.Count);
    }

    [Fact]
    public async Task SendenVergibtFortlaufendeSequenzUndIdempotenzOhneDuplikat()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var gespraechId = await GespraechStartenAsync(a, b, beitragId);
        var nachrichten = NachrichtAblaeufe();

        var erste = await nachrichten.SendenAsync(gespraechId, a, "Erste Nachricht", "s-1");
        var zweite = await nachrichten.SendenAsync(gespraechId, b, "Zweite Nachricht", "s-2");
        var dritte = await nachrichten.SendenAsync(gespraechId, a, "Dritte Nachricht", "s-3");

        Assert.Equal(1, erste.Sequenz);
        Assert.Equal(2, zweite.Sequenz);
        Assert.Equal(3, dritte.Sequenz);

        var wiederholt = await nachrichten.SendenAsync(gespraechId, a, "Erste Nachricht", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, wiederholt.Status);
        Assert.False(wiederholt.Neu);
        Assert.Equal(erste.NachrichtId, wiederholt.NachrichtId);
        Assert.Equal(1, wiederholt.Sequenz);

        var konflikt = await nachrichten.SendenAsync(gespraechId, a, "Anderer Text", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Konflikt, konflikt.Status);

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        var anzahl = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM nachricht WHERE gespraech_id = @Id;", new { Id = gespraechId });
        Assert.Equal(3, anzahl);
    }

    [Fact]
    public async Task GeloeschteNachrichtBleibtAlsPlatzhalterInDerSequenz()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var gespraechId = await GespraechStartenAsync(a, b, beitragId);
        var nachrichten = NachrichtAblaeufe();

        var erste = await nachrichten.SendenAsync(gespraechId, a, "Erste Nachricht", "s-1");
        var zweite = await nachrichten.SendenAsync(gespraechId, b, "Zweite Nachricht", "s-2");
        var dritte = await nachrichten.SendenAsync(gespraechId, a, "Dritte Nachricht", "s-3");

        var geloescht = await nachrichten.LoeschenAsync(erste.NachrichtId!.Value, a);
        Assert.Equal(NachrichtAblaufStatus.Erfolg, geloescht.Status);

        var verlauf = await nachrichten.NachholenAsync(gespraechId, b, 0);
        Assert.Equal(3, verlauf.Nachrichten.Count);
        Assert.Equal(new[] { 1, 2, 3 }, verlauf.Nachrichten.Select(n => n.Sequenz).ToArray());

        var platzhalter = verlauf.Nachrichten[0];
        Assert.Equal(PrivatRegeln.NachrichtGeloescht, platzhalter.Zustand);
        Assert.Null(platzhalter.Text);
        Assert.NotNull(platzhalter.GeloeschtAm);

        // Die naechste Nachricht erhaelt die naechste Sequenz, keine Luecke.
        var vierte = await nachrichten.SendenAsync(gespraechId, b, "Vierte Nachricht", "s-4");
        Assert.Equal(4, vierte.Sequenz);
    }

    [Fact]
    public async Task NachladenVorwaertsRueckwaertsUndAbgleichUebernimmtAenderungen()
    {
        var (_, a, b, _, beitragId) = await VorbereitenAsync();
        var gespraechId = await GespraechStartenAsync(a, b, beitragId);
        var nachrichten = NachrichtAblaeufe();

        var n1 = await nachrichten.SendenAsync(gespraechId, a, "Eins", "s-1");
        var n2 = await nachrichten.SendenAsync(gespraechId, b, "Zwei", "s-2");
        var n3 = await nachrichten.SendenAsync(gespraechId, a, "Drei", "s-3");
        var n4 = await nachrichten.SendenAsync(gespraechId, b, "Vier", "s-4");

        // Vorwaerts: nach Sequenz 2 die neueren holen.
        var vorwaerts = await nachrichten.NachholenAsync(gespraechId, a, 2);
        Assert.Equal(new[] { 3, 4 }, vorwaerts.Nachrichten.Select(n => n.Sequenz).ToArray());

        // Rueckwaerts: vor Sequenz 3 die aelteren laden (absteigend).
        var rueckwaerts = await nachrichten.VerlaufAsync(gespraechId, a, 3);
        Assert.Equal(new[] { 2, 1 }, rueckwaerts.Nachrichten.Select(n => n.Sequenz).ToArray());

        // Aenderung und Loeschung im geladenen Ausschnitt.
        var bearbeitet = await nachrichten.BearbeitenAsync(n2.NachrichtId!.Value, b, "Zwei geaendert");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, bearbeitet.Status);
        var geloescht = await nachrichten.LoeschenAsync(n3.NachrichtId!.Value, a);
        Assert.Equal(NachrichtAblaufStatus.Erfolg, geloescht.Status);

        var abgleich = await nachrichten.AbgleichenAsync(gespraechId, a, 1, 4);
        Assert.Equal(NachrichtAblaufStatus.Erfolg, abgleich.Status);
        Assert.Equal(4, abgleich.Nachrichten.Count);
        Assert.Equal("Zwei geaendert", abgleich.Nachrichten[1].Text);
        Assert.Equal(PrivatRegeln.NachrichtBearbeitet, abgleich.Nachrichten[1].Zustand);
        Assert.NotNull(abgleich.Nachrichten[1].BearbeitetAm);
        Assert.Equal(PrivatRegeln.NachrichtGeloescht, abgleich.Nachrichten[2].Zustand);
        Assert.Null(abgleich.Nachrichten[2].Text);
    }

    [Fact]
    public void PrivatAblaeufeNutzenKeinenRwiZugriff()
    {
        // Nachrichten bleiben ohne RWI. Kontakte geben seit MYS-13-07 nur kontakt,
        // chat_teilnehmer und chat_zu ueber RwiVerhaeltnisAblaeufe hinaus, nie direkt
        // IRwiZugriff/IRwiVerhaeltnisse.
        var nachrichtFelder = typeof(NachrichtAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(nachrichtFelder, f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase));

        var kontaktFelder = typeof(KontaktAblaeufe)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(f => f.FieldType.Name.Contains("Rwi", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.All(kontaktFelder, f => Assert.Equal(typeof(RwiVerhaeltnisAblaeufe), f.FieldType));
    }
}
