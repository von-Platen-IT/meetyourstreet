using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class RwiVerhaeltnisTests
{
    private const string Heimatadresse = "https://mys.test";

    static RwiVerhaeltnisTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiVerhaeltnisse : IRwiVerhaeltnisse
    {
        private readonly Func<RwiVerhaeltnis, RwiVerhaeltnisErgebnis>? _verhaeltnisAntwort;
        private readonly Func<RwiMitglied, RwiVerhaeltnisErgebnis>? _anhaengenAntwort;
        private readonly Func<RwiMitglied, RwiVerhaeltnisErgebnis>? _austragenAntwort;
        private readonly Func<RwiKnoten, RwiVerhaeltnisErgebnis>? _knotenAntwort;

        public TestRwiVerhaeltnisse(
            Func<RwiVerhaeltnis, RwiVerhaeltnisErgebnis>? verhaeltnisAntwort = null,
            Func<RwiMitglied, RwiVerhaeltnisErgebnis>? anhaengenAntwort = null,
            Func<RwiMitglied, RwiVerhaeltnisErgebnis>? austragenAntwort = null,
            Func<RwiKnoten, RwiVerhaeltnisErgebnis>? knotenAntwort = null)
        {
            _verhaeltnisAntwort = verhaeltnisAntwort;
            _anhaengenAntwort = anhaengenAntwort;
            _austragenAntwort = austragenAntwort;
            _knotenAntwort = knotenAntwort;
        }

        public List<RwiVerhaeltnis> Verhaeltnisse { get; } = new();
        public List<RwiMitglied> Angehaengt { get; } = new();
        public List<RwiMitglied> Ausgetragen { get; } = new();
        public List<RwiKnoten> Knoten { get; } = new();
        public List<string> Reihenfolge { get; } = new();

        public Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
            RwiKnoten knoten,
            CancellationToken cancellationToken = default)
        {
            Knoten.Add(knoten);
            Reihenfolge.Add("knoten");
            return Task.FromResult(_knotenAntwort?.Invoke(knoten) ?? RwiVerhaeltnisErgebnis.Neu);
        }

        public Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
            RwiVerhaeltnis verhaeltnis,
            CancellationToken cancellationToken = default)
        {
            Verhaeltnisse.Add(verhaeltnis);
            Reihenfolge.Add("verhaeltnis");
            return Task.FromResult(_verhaeltnisAntwort?.Invoke(verhaeltnis) ?? RwiVerhaeltnisErgebnis.Neu);
        }

        public Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Angehaengt.Add(mitglied);
            Reihenfolge.Add("anhaengen");
            return Task.FromResult(_anhaengenAntwort?.Invoke(mitglied) ?? RwiVerhaeltnisErgebnis.Neu);
        }

        public Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Ausgetragen.Add(mitglied);
            Reihenfolge.Add("austragen");
            return Task.FromResult(_austragenAntwort?.Invoke(mitglied) ?? RwiVerhaeltnisErgebnis.Vorhanden);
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

    private sealed class PruefDoppel : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _antwort;

        public PruefDoppel(Func<HttpRequestMessage, HttpResponseMessage> antwort)
        {
            _antwort = antwort;
        }

        public HttpRequestMessage? LetzteAnfrage { get; private set; }
        public string? LetzterRumpf { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LetzteAnfrage = request;
            if (request.Content is not null)
            {
                LetzterRumpf = await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return _antwort(request);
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
        Guid? elternbeitragId = null,
        string? rwiKennung = null,
        string zustand = BeitragRegeln.ZustandVeroeffentlicht,
        string status = BeitragRegeln.VeroeffentlichungsStatusIndexiert)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            ElternbeitragId = elternbeitragId,
            RwiKennung = rwiKennung,
            Zustand = zustand,
            VeroeffentlichungsStatus = status,
            VeroeffentlichtAm = zustand == BeitragRegeln.ZustandVeroeffentlicht ? DateTimeOffset.UtcNow : null,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static BeitragAblaeufe Ablauf(IRwiZugriff? rwi, IRwiVerhaeltnisse? verhaeltnisse)
    {
        var db = new MysDb(ConnectionString());
        var nachhol = new RwiNachholRepository(db);
        var ablauf = new RwiVerhaeltnisAblaeufe(nachhol, verhaeltnisse);
        return new BeitragAblaeufe(
            new BeitragRepository(db),
            new OrtRepository(db),
            rwi,
            Heimatadresse,
            ablauf);
    }

    [Fact]
    public async Task Antwort_veroeffentlicht_traegt_Mitglied_ein()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternKennung = Guid.NewGuid();
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: elternKennung.ToString("D"));
        var antwortKennung = Guid.NewGuid();
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: antwortKennung.ToString("D"),
            zustand: BeitragRegeln.ZustandUnveroeffentlicht,
            status: BeitragRegeln.VeroeffentlichungsStatusIndexiert);
        var naht = new TestRwiVerhaeltnisse();

        var veroeffentlicht = await Ablauf(new RwiZugriffDoppel(), naht).VeroeffentlichenAsync(antwortId);

        Assert.True(veroeffentlicht);
        var erwartet = VerhaeltnisKennung.Kommentar(elternId);
        var mitglied = Assert.Single(naht.Angehaengt);
        Assert.Equal(erwartet, mitglied.VerhaeltnisGuid);
        Assert.Equal(antwortKennung, mitglied.KnotenGuid);
        Assert.Equal(elternKennung, mitglied.ElternGuid);
        Assert.Equal("kommentar", mitglied.Rolle);
        var eintrag = await connection.QuerySingleAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol WHERE verhaeltnis_guid = @erwartet;", new { erwartet });
        Assert.Equal("an", eintrag.Richtung);
        Assert.Equal("baum", eintrag.VerhaeltnisArt);
        Assert.Equal("kommentar", eintrag.Bezug);
        Assert.Equal(elternKennung, eintrag.TraegerGuid);
        Assert.Equal(elternKennung, eintrag.ElternGuid);
        Assert.NotNull(eintrag.ErledigtAm);
    }

    [Fact]
    public async Task Wiederholung_erzeugt_keinen_zweiten_Aufruf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: Guid.NewGuid().ToString("D"));
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: Guid.NewGuid().ToString("D"),
            zustand: BeitragRegeln.ZustandUnveroeffentlicht,
            status: BeitragRegeln.VeroeffentlichungsStatusIndexiert);
        var naht = new TestRwiVerhaeltnisse();
        var ablauf = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(antwortId));
        Assert.True(await ablauf.VeroeffentlichenAsync(antwortId));

        Assert.Single(naht.Angehaengt);
        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM rwi_nachhol;");
        Assert.Equal(1L, anzahl);
        var offen = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;");
        Assert.Equal(0L, offen);
    }

    [Fact]
    public async Task Ausfall_laesst_Eintrag_offen_und_Veroeffentlichung_erfolgreich()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: Guid.NewGuid().ToString("D"));
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: Guid.NewGuid().ToString("D"),
            zustand: BeitragRegeln.ZustandUnveroeffentlicht,
            status: BeitragRegeln.VeroeffentlichungsStatusIndexiert);
        var aufrufe = 0;
        var naht = new TestRwiVerhaeltnisse(anhaengenAntwort: _ =>
        {
            aufrufe++;
            return aufrufe == 1 ? RwiVerhaeltnisErgebnis.Ausfall : RwiVerhaeltnisErgebnis.Neu;
        });
        var db = new MysDb(ConnectionString());
        var nachhol = new RwiVerhaeltnisAblaeufe(new RwiNachholRepository(db), naht);
        var ablauf = new BeitragAblaeufe(
            new BeitragRepository(db),
            new OrtRepository(db),
            new RwiZugriffDoppel(),
            Heimatadresse,
            nachhol);

        Assert.True(await ablauf.VeroeffentlichenAsync(antwortId));
        var eintrag = await connection.QuerySingleAsync<RwiNachholEintrag>("SELECT * FROM rwi_nachhol;");
        Assert.Null(eintrag.ErledigtAm);
        Assert.Equal(1, eintrag.Versuche);

        await nachhol.NachholenAsync();
        var danach = await connection.QuerySingleAsync<RwiNachholEintrag>("SELECT * FROM rwi_nachhol;");
        Assert.NotNull(danach.ErledigtAm);
        Assert.Equal(2, danach.Versuche);
    }

    [Fact]
    public async Task NichtGefunden_legt_Verhaeltnis_an_und_haengt_erneut_an()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: Guid.NewGuid().ToString("D"));
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: Guid.NewGuid().ToString("D"),
            zustand: BeitragRegeln.ZustandUnveroeffentlicht,
            status: BeitragRegeln.VeroeffentlichungsStatusIndexiert);
        var aufrufe = 0;
        var naht = new TestRwiVerhaeltnisse(
            verhaeltnisAntwort: _ => RwiVerhaeltnisErgebnis.Neu,
            anhaengenAntwort: _ =>
            {
                aufrufe++;
                return aufrufe == 1 ? RwiVerhaeltnisErgebnis.NichtGefunden : RwiVerhaeltnisErgebnis.Neu;
            });
        var ablauf = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(antwortId));
        Assert.Equal(new[] { "anhaengen", "verhaeltnis", "anhaengen" }, naht.Reihenfolge);
        var eintrag = await connection.QuerySingleAsync<RwiNachholEintrag>("SELECT * FROM rwi_nachhol;");
        Assert.NotNull(eintrag.ErledigtAm);
    }

    [Fact]
    public async Task Widerruf_traegt_Mitglied_aus()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: Guid.NewGuid().ToString("D"));
        var antwortKennung = Guid.NewGuid();
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: antwortKennung.ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var ablauf = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.WiderrufenAsync(antwortId));

        var mitglied = Assert.Single(naht.Ausgetragen);
        Assert.Equal(VerhaeltnisKennung.Kommentar(elternId), mitglied.VerhaeltnisGuid);
        Assert.Equal(antwortKennung, mitglied.KnotenGuid);
        var eintrag = await connection.QuerySingleAsync<RwiNachholEintrag>("SELECT * FROM rwi_nachhol;");
        Assert.Equal("ab", eintrag.Richtung);
        Assert.NotNull(eintrag.ErledigtAm);
    }

    [Fact]
    public async Task Ohne_Naht_gelingen_Veroeffentlichen_und_Loeschen_ohne_Eintrag()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var elternId = await BeitragAnlegenAsync(ortId, kontoId, rwiKennung: Guid.NewGuid().ToString("D"));
        var antwortId = await BeitragAnlegenAsync(
            ortId,
            kontoId,
            elternbeitragId: elternId,
            rwiKennung: Guid.NewGuid().ToString("D"),
            zustand: BeitragRegeln.ZustandUnveroeffentlicht,
            status: BeitragRegeln.VeroeffentlichungsStatusIndexiert);
        var ablauf = Ablauf(new RwiZugriffDoppel(), null);

        Assert.True(await ablauf.VeroeffentlichenAsync(antwortId));
        var geloescht = await ablauf.LoeschenAsync(antwortId, kontoId);
        Assert.True(geloescht.Geloescht);
        var anzahl = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM rwi_nachhol;");
        Assert.Equal(0L, anzahl);
    }

    [Fact]
    public async Task Keine_Inhalte_im_Rumpf()
    {
        var doppel = new PruefDoppel(_ => new HttpResponseMessage(HttpStatusCode.Created));
        var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
        var naht = new HttpRwiVerhaeltnisse(client, null);
        var mitglied = new RwiMitglied(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "kommentar");

        await naht.MitgliedAnhaengenAsync(mitglied);

        var rumpf = doppel.LetzterRumpf!;
        Assert.DoesNotContain("Ein Aushang", rumpf);
        Assert.DoesNotContain("Anna", rumpf);
        Assert.DoesNotContain("konto", rumpf, StringComparison.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(rumpf);
        var wurzel = doc.RootElement;
        Assert.Equal(mitglied.KnotenGuid.ToString("D"), wurzel.GetProperty("rwiGuid").GetString());
        Assert.Equal(mitglied.ElternGuid!.Value.ToString("D"), wurzel.GetProperty("elternGuid").GetString());
        Assert.Equal("kommentar", wurzel.GetProperty("rolle").GetString());
        Assert.Equal(3, wurzel.EnumerateObject().Count());
    }

    [Fact]
    public void VerhaeltnisKennung_fester_Vektor()
    {
        var eltern = Guid.Parse("0190f0e0-0000-7000-8000-000000000001");
        var andere = Guid.Parse("0190f0e0-0000-7000-8000-000000000002");

        Assert.Equal(Guid.Parse("27a0820e-a23e-54ef-a5cc-8366bfceab4a"), VerhaeltnisKennung.Kommentar(eltern));
        Assert.Equal(Guid.Parse("aa54bf88-925d-5f37-9d75-f3f29e2ac958"), VerhaeltnisKennung.Kommentar(andere));
        Assert.NotEqual(VerhaeltnisKennung.Kommentar(eltern), VerhaeltnisKennung.Kommentar(andere));
    }

    [Fact]
    public async Task Dienstschluessel_setzt_Kopfzeile_nur_wenn_gesetzt()
    {
        var ohneDoppel = new PruefDoppel(_ => new HttpResponseMessage(HttpStatusCode.Created));
        var ohne = new HttpRwiVerhaeltnisse(
            new HttpClient(ohneDoppel) { BaseAddress = new Uri("http://rwi.test") }, null);
        await ohne.MitgliedAnhaengenAsync(new RwiMitglied(Guid.NewGuid(), Guid.NewGuid(), null, "kommentar"));
        Assert.False(ohneDoppel.LetzteAnfrage!.Headers.Contains("X-Rwi-Schluessel"));

        var mitDoppel = new PruefDoppel(_ => new HttpResponseMessage(HttpStatusCode.Created));
        var mit = new HttpRwiVerhaeltnisse(
            new HttpClient(mitDoppel) { BaseAddress = new Uri("http://rwi.test") }, "geheim");
        await mit.MitgliedAnhaengenAsync(new RwiMitglied(Guid.NewGuid(), Guid.NewGuid(), null, "kommentar"));
        Assert.True(mitDoppel.LetzteAnfrage!.Headers.TryGetValues("X-Rwi-Schluessel", out var werte));
        Assert.Equal("geheim", werte!.Single());
    }

    [Fact]
    public void Registrierung_verdrahtet_IRwiVerhaeltnisse_nur_mit_RwiAdresse()
    {
        var mitAdresse = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MeetYourStreet:RwiAdresse"] = "http://rwi.test"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddMysWeb(mitAdresse);
        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetService<IRwiVerhaeltnisse>());

        var ohneAdresse = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        var services2 = new ServiceCollection();
        services2.AddMysWeb(ohneAdresse);
        using var provider2 = services2.BuildServiceProvider();
        Assert.Null(provider2.GetService<IRwiVerhaeltnisse>());
    }
}
