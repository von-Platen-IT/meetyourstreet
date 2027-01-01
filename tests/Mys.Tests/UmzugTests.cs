using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Data.Umzug;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class UmzugTests
{
    private const string AlteHeimatadresse = "https://alt.test";
    private const string NeueHeimatadresse = "https://neu.test";

    static UmzugTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        public List<RwiKarte> Angelegt { get; } = new();
        public List<string> Widerrufen { get; } = new();
        public Func<RwiKarte, RwiKartenAnlage>? AnlegenAntwort { get; set; }
        public Func<string, RwiWiderrufErgebnis>? WiderrufAntwort { get; set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            Angelegt.Add(karte);
            if (AnlegenAntwort is not null)
            {
                return Task.FromResult(AnlegenAntwort(karte));
            }

            var kennung = Kennungsrechner.Versuche(karte.Url, out var berechnet) && berechnet != Guid.Empty
                ? berechnet
                : Guid.NewGuid();
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, kennung));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            Widerrufen.Add(kennung);
            if (WiderrufAntwort is not null)
            {
                return Task.FromResult(WiderrufAntwort(kennung));
            }

            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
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
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitBestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });
    }

    private static async Task<Guid> BeitragVeroeffentlichenAsync(Guid ortId, Guid kontoId, IRwiZugriff rwi)
    {
        var db = new MysDb(ConnectionString());
        var ablauf = new BeitragAblaeufe(new BeitragRepository(db), new OrtRepository(db), rwi, AlteHeimatadresse);
        var ergebnis = await ablauf.AnlegenAsync(
            kontoId,
            ortId,
            "Nachricht",
            "Ein Aushang fuer den Ort.",
            Guid.NewGuid().ToString());
        Assert.Equal(BeitragAnlegenFehler.Keiner, ergebnis.Fehler);
        Assert.True(ergebnis.Veroeffentlicht);
        return ergebnis.BeitragId!.Value;
    }

    private static async Task<(Guid OrtId, Guid KontoId, List<Guid> BeitragIds)> BestandAsync(int anzahlBeitraege)
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var rwi = new RwiDoppel();
        var beitragIds = new List<Guid>();
        for (var i = 0; i < anzahlBeitraege; i++)
        {
            beitragIds.Add(await BeitragVeroeffentlichenAsync(ortId, kontoId, rwi));
        }

        return (ortId, kontoId, beitragIds);
    }

    [Fact]
    public async Task Umzug_ZM9_wechselt_Adresse_und_rechnet_Kennungen_nach()
    {
        var (_, _, beitragIds) = await BestandAsync(3);
        var db = new MysDb(ConnectionString());
        var beitraege = new BeitragRepository(db);

        var alteKennungen = new List<string>();
        foreach (var beitragId in beitragIds)
        {
            var vorher = await beitraege.LesenAsync(beitragId);
            Assert.NotNull(vorher);
            Assert.Equal($"{AlteHeimatadresse}/b/{beitragId:D}", vorher!.RwiAdresse);
            Assert.True(Kennungsrechner.Versuche(vorher.RwiAdresse!, out var alteKennung));
            Assert.Equal(alteKennung.ToString("D"), vorher.RwiKennung);
            alteKennungen.Add(vorher.RwiKennung!);
        }

        var rwi = new RwiDoppel();
        var ablauf = new UmzugAblauf(db, rwi, AlteHeimatadresse, NeueHeimatadresse);

        var ergebnis = await ablauf.AusfuehrenAsync();

        Assert.False(ergebnis.Abgebrochen);
        Assert.True(ergebnis.KontrolleBestanden);
        Assert.Equal(3, ergebnis.OeffentlicheObjekte);
        Assert.Equal(ergebnis.KartenVorher, ergebnis.KartenNachher);
        Assert.Equal(3, ergebnis.KartenVorher);
        Assert.Equal(3, ergebnis.Umgeschrieben);
        Assert.Equal(3, ergebnis.Weiterleitungen);
        Assert.Equal(6, ergebnis.Schritte.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, ergebnis.Schritte.Select(s => s.Nummer).ToArray());

        Assert.Equal(3, rwi.Angelegt.Count);
        Assert.Equal(3, rwi.Widerrufen.Count);
        Assert.Equal(alteKennungen.OrderBy(x => x), rwi.Widerrufen.OrderBy(x => x));

        var weiterleitungen = await new WeiterleitungRepository(db).LesenAsync();
        Assert.Equal(3, weiterleitungen.Count);

        foreach (var beitragId in beitragIds)
        {
            var neueAdresse = $"{NeueHeimatadresse}/b/{beitragId:D}";
            Assert.True(Kennungsrechner.Versuche(neueAdresse, out var erwarteteKennung));

            var nachher = await beitraege.LesenAsync(beitragId);
            Assert.NotNull(nachher);
            Assert.Equal(neueAdresse, nachher!.RwiAdresse);
            Assert.Equal(erwarteteKennung.ToString("D"), nachher.RwiKennung);

            var zeile = Assert.Single(weiterleitungen, w => w.BeitragId == beitragId);
            Assert.Equal($"{AlteHeimatadresse}/b/{beitragId:D}", zeile.AlteAdresse);
            Assert.Equal(neueAdresse, zeile.NeueAdresse);
            Assert.Equal(erwarteteKennung.ToString("D"), zeile.NeueKennung);
            Assert.NotEqual(default, zeile.AngelegtAm);
        }
    }

    [Fact]
    public async Task Probelauf_schreibt_nichts_und_ruft_RWI_nicht()
    {
        var (_, _, beitragIds) = await BestandAsync(2);
        var db = new MysDb(ConnectionString());
        var beitraege = new BeitragRepository(db);
        var vorher = new Dictionary<Guid, (string? Kennung, string? Adresse)>();
        foreach (var beitragId in beitragIds)
        {
            var gelesen = await beitraege.LesenAsync(beitragId);
            vorher[beitragId] = (gelesen!.RwiKennung, gelesen.RwiAdresse);
        }

        var rwi = new RwiDoppel();
        var ablauf = new UmzugAblauf(db, rwi, AlteHeimatadresse, NeueHeimatadresse);

        var ergebnis = await ablauf.ProbelaufAsync();

        Assert.True(ergebnis.Probelauf);
        Assert.False(ergebnis.Abgebrochen);
        Assert.Equal(6, ergebnis.Schritte.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, ergebnis.Schritte.Select(s => s.Nummer).ToArray());
        Assert.Empty(rwi.Angelegt);
        Assert.Empty(rwi.Widerrufen);
        Assert.Equal(0, await new WeiterleitungRepository(db).AnzahlAsync());

        foreach (var beitragId in beitragIds)
        {
            var nachher = await beitraege.LesenAsync(beitragId);
            Assert.Equal(vorher[beitragId].Kennung, nachher!.RwiKennung);
            Assert.Equal(vorher[beitragId].Adresse, nachher.RwiAdresse);
        }
    }

    [Fact]
    public async Task Abbruch_mitten_im_Lauf_laesst_Bestand_unveraendert_und_ist_nachholbar()
    {
        var (_, _, beitragIds) = await BestandAsync(2);
        var db = new MysDb(ConnectionString());
        var beitraege = new BeitragRepository(db);
        var vorher = new Dictionary<Guid, (string? Kennung, string? Adresse)>();
        foreach (var beitragId in beitragIds)
        {
            var gelesen = await beitraege.LesenAsync(beitragId);
            vorher[beitragId] = (gelesen!.RwiKennung, gelesen.RwiAdresse);
        }

        var aufrufe = 0;
        var abbrechenderRwi = new RwiDoppel
        {
            AnlegenAntwort = karte =>
            {
                aufrufe++;
                if (aufrufe == 2)
                {
                    return new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null);
                }

                Kennungsrechner.Versuche(karte.Url, out var kennung);
                return new RwiKartenAnlage(RwiKartenErgebnis.Neu, kennung);
            }
        };

        var abgebrochen = await new UmzugAblauf(db, abbrechenderRwi, AlteHeimatadresse, NeueHeimatadresse)
            .AusfuehrenAsync();

        Assert.True(abgebrochen.Abgebrochen);
        Assert.False(abgebrochen.KontrolleBestanden);
        Assert.Equal(0, abgebrochen.Umgeschrieben);
        Assert.Equal(0, abgebrochen.Weiterleitungen);
        Assert.Equal(0, await new WeiterleitungRepository(db).AnzahlAsync());

        foreach (var beitragId in beitragIds)
        {
            var nachher = await beitraege.LesenAsync(beitragId);
            Assert.Equal(vorher[beitragId].Kennung, nachher!.RwiKennung);
            Assert.Equal(vorher[beitragId].Adresse, nachher.RwiAdresse);
        }

        // Ein erneuter Lauf holt die Karten nach.
        var nachholRwi = new RwiDoppel();
        var nachgeholt = await new UmzugAblauf(db, nachholRwi, AlteHeimatadresse, NeueHeimatadresse)
            .AusfuehrenAsync();

        Assert.False(nachgeholt.Abgebrochen);
        Assert.True(nachgeholt.KontrolleBestanden);
        Assert.Equal(2, nachgeholt.Umgeschrieben);
        Assert.Equal(2, nachgeholt.Weiterleitungen);
        Assert.Equal(2, await new WeiterleitungRepository(db).AnzahlAsync());
    }

    [Fact]
    public async Task Private_Objekte_werden_nicht_angefasst()
    {
        var (ortId, kontoA, beitragIds) = await BestandAsync(1);
        var db = new MysDb(ConnectionString());
        var kontoB = await KontoAnlegenAsync(ortId, "bernd@example.de");

        var kontakt = new KontaktAblaeufe(new KontaktanfrageRepository(db), new GespraechRepository(db));
        var anfrage = await kontakt.StellenAsync(kontoA, kontoB, beitragIds[0]);
        Assert.Equal(KontaktAblaufStatus.Erfolg, anfrage.Status);
        var angenommen = await kontakt.AnnehmenAsync(anfrage.KontaktanfrageId!.Value, kontoB);
        Assert.Equal(KontaktAblaufStatus.Erfolg, angenommen.Status);

        var nachrichten = new NachrichtAblaeufe(new NachrichtRepository(db), new GespraechRepository(db));
        var gesendet = await nachrichten.SendenAsync(angenommen.GespraechId!.Value, kontoA, "Hallo Bernd!", "s-1");
        Assert.Equal(NachrichtAblaufStatus.Erfolg, gesendet.Status);

        var kontoVorher = await new KontoRepository(db).LadenAsync(kontoA);
        Assert.NotNull(kontoVorher);
        var nachrichtVorher = await new NachrichtRepository(db).LesenAsync(gesendet.NachrichtId!.Value);
        Assert.NotNull(nachrichtVorher);

        var rwi = new RwiDoppel();
        var ergebnis = await new UmzugAblauf(db, rwi, AlteHeimatadresse, NeueHeimatadresse).AusfuehrenAsync();

        Assert.False(ergebnis.Abgebrochen);
        Assert.True(ergebnis.KontrolleBestanden);
        Assert.Equal(1, ergebnis.OeffentlicheObjekte);
        Assert.Equal(1, ergebnis.Weiterleitungen);

        var kontoNachher = await new KontoRepository(db).LadenAsync(kontoA);
        Assert.NotNull(kontoNachher);
        Assert.Equal(kontoVorher!.Email, kontoNachher!.Email);
        Assert.Equal(kontoVorher.Anzeigename, kontoNachher.Anzeigename);
        Assert.Equal(kontoVorher.Zustand, kontoNachher.Zustand);

        var nachrichtNachher = await new NachrichtRepository(db).LesenAsync(gesendet.NachrichtId!.Value);
        Assert.NotNull(nachrichtNachher);
        Assert.Equal(nachrichtVorher!.Text, nachrichtNachher!.Text);
        Assert.Equal(nachrichtVorher.Zustand, nachrichtNachher.Zustand);
        Assert.Equal(nachrichtVorher.Sequenz, nachrichtNachher.Sequenz);

        var weiterleitungen = await new WeiterleitungRepository(db).LesenAsync();
        Assert.Single(weiterleitungen);
        Assert.Equal(beitragIds[0], weiterleitungen[0].BeitragId);
    }
}
