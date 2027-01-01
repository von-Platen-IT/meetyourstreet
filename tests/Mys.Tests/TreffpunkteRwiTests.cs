using System.Net;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

/// <summary>
/// Prüfungen WP-13-02A: interne RWI-Knoten und die Verhältnisse <c>verfasser</c>,
/// <c>standort_von</c> und <c>thema</c> (datastructure.md § 59.5).
/// </summary>
public class TreffpunkteRwiTests
{
    private const string Heimatadresse = "https://mys.test";

    static TreffpunkteRwiTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestRwiVerhaeltnisse : IRwiVerhaeltnisse
    {
        public bool Erreichbar { get; set; } = true;
        public List<RwiKnoten> Knoten { get; } = new();
        public List<RwiMitglied> Angehaengt { get; } = new();
        public List<RwiMitglied> Ausgetragen { get; } = new();
        public List<string> Reihenfolge { get; } = new();

        public Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
            RwiKnoten knoten,
            CancellationToken cancellationToken = default)
        {
            Knoten.Add(knoten);
            Reihenfolge.Add("knoten");
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
            RwiVerhaeltnis verhaeltnis,
            CancellationToken cancellationToken = default)
        {
            Reihenfolge.Add("verhaeltnis");
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Angehaengt.Add(mitglied);
            Reihenfolge.Add("anhaengen");
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Neu : RwiVerhaeltnisErgebnis.Ausfall);
        }

        public Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
            RwiMitglied mitglied,
            CancellationToken cancellationToken = default)
        {
            Ausgetragen.Add(mitglied);
            Reihenfolge.Add("austragen");
            return Task.FromResult(Erreichbar ? RwiVerhaeltnisErgebnis.Vorhanden : RwiVerhaeltnisErgebnis.Ausfall);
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
        string text,
        string? rwiKennung = null,
        string zustand = BeitragRegeln.ZustandUnveroeffentlicht,
        string status = BeitragRegeln.VeroeffentlichungsStatusIndexiert)
    {
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = text,
            RwiKennung = rwiKennung,
            Zustand = zustand,
            VeroeffentlichungsStatus = status,
            VeroeffentlichtAm = zustand == BeitragRegeln.ZustandVeroeffentlicht ? DateTimeOffset.UtcNow : null,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static (BeitragAblaeufe Ablauf, RwiVerhaeltnisAblaeufe Verhaeltnisse) Ablauf(
        IRwiZugriff? rwi,
        IRwiVerhaeltnisse? verhaeltnisse)
    {
        var db = new MysDb(ConnectionString());
        var nachhol = new RwiNachholRepository(db);
        var knotenNachhol = new RwiKnotenNachholRepository(db);
        var ablauf = new RwiVerhaeltnisAblaeufe(nachhol, verhaeltnisse, knotenNachhol);
        var beitraege = new BeitragAblaeufe(
            new BeitragRepository(db),
            new OrtRepository(db),
            rwi,
            Heimatadresse,
            ablauf);
        return (beitraege, ablauf);
    }

    [Fact]
    public void Kennungen_feste_Werte()
    {
        var konto = Guid.Parse("0190f0e0-0000-7000-8000-000000000001");
        var ort = Guid.Parse("0190f0e0-0000-7000-8000-000000000002");
        var beitrag = Guid.Parse("0190f0e0-0000-7000-8000-000000000003");

        Assert.Equal(Guid.Parse("deac31a8-c25f-5db3-ab98-881eacee4358"), KnotenKennung.Konto(konto));
        Assert.Equal(Guid.Parse("ee8e6fca-b2ed-54bd-b3fd-4167afdf9bde"), KnotenKennung.Ort(ort));
        Assert.Equal(Guid.Parse("6a6236cf-662a-5822-baf6-a568ae6ccb23"), KnotenKennung.Thema("garten"));
        Assert.Equal(Guid.Parse("d5555d9c-4126-5eef-8a32-3e3129a71d1c"), VerhaeltnisKennung.Verfasser(beitrag));
        Assert.Equal(Guid.Parse("91faf798-9af1-5a7e-b41f-f5bcaae63fd7"), VerhaeltnisKennung.Standort(beitrag));
        Assert.Equal(Guid.Parse("28ad7468-2943-5e72-81ae-25d0941579ad"), VerhaeltnisKennung.Thema("garten"));

        // Kommentar-Kennung unverändert wie vor der Umstellung auf Uuid5.
        var eltern = Guid.Parse("0190f0e0-0000-7000-8000-000000000001");
        Assert.Equal(Guid.Parse("27a0820e-a23e-54ef-a5cc-8366bfceab4a"), VerhaeltnisKennung.Kommentar(eltern));
    }

    [Fact]
    public async Task Veroeffentlichen_reiht_Knoten_und_Verhaeltnisse_ein()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragKennung = Guid.NewGuid();
        var beitragId = await BeitragAnlegenAsync(
            ortId, kontoId, "Ein Aushang mit #garten und #fest.", beitragKennung.ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var (ablauf, _) = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(beitragId));

        var knoten = (await connection.QueryAsync<RwiKnotenNachholEintrag>(
            "SELECT * FROM rwi_knoten_nachhol ORDER BY id;")).AsList();
        Assert.Equal(4, knoten.Count);
        Assert.Equal(KnotenKennung.Konto(kontoId), knoten[0].KnotenGuid);
        Assert.Equal("mys", knoten[0].Quelle);
        Assert.Equal("konto:" + kontoId.ToString("D"), knoten[0].Schluessel);
        Assert.Equal("geschlossen", knoten[0].Sichtbarkeit);
        Assert.NotNull(knoten[0].ErledigtAm);
        Assert.Equal(KnotenKennung.Ort(ortId), knoten[1].KnotenGuid);
        Assert.Equal("ort:" + ortId.ToString("D"), knoten[1].Schluessel);
        Assert.Equal("geschlossen", knoten[1].Sichtbarkeit);
        Assert.Equal(KnotenKennung.Thema("fest"), knoten[2].KnotenGuid);
        Assert.Equal("thema:fest", knoten[2].Schluessel);
        Assert.Equal("oeffentlich", knoten[2].Sichtbarkeit);
        Assert.Equal(KnotenKennung.Thema("garten"), knoten[3].KnotenGuid);
        Assert.Equal("thema:garten", knoten[3].Schluessel);
        Assert.Equal("oeffentlich", knoten[3].Sichtbarkeit);

        var verhaeltnisse = (await connection.QueryAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol ORDER BY id;")).AsList();
        Assert.Equal(4, verhaeltnisse.Count);

        var verfasser = verhaeltnisse[0];
        Assert.Equal(VerhaeltnisKennung.Verfasser(beitragId), verfasser.VerhaeltnisGuid);
        Assert.Equal("an", verfasser.Richtung);
        Assert.Equal("graph", verfasser.VerhaeltnisArt);
        Assert.Equal("verfasser", verfasser.Bezug);
        Assert.Equal("Verfasser", verfasser.Bezeichnung);
        Assert.Equal(beitragKennung, verfasser.TraegerGuid);
        Assert.Equal(KnotenKennung.Konto(kontoId), verfasser.KnotenGuid);
        Assert.Equal("verfasser", verfasser.Rolle);
        Assert.NotNull(verfasser.ErledigtAm);

        var standort = verhaeltnisse[1];
        Assert.Equal(VerhaeltnisKennung.Standort(beitragId), standort.VerhaeltnisGuid);
        Assert.Equal("standort_von", standort.Bezug);
        Assert.Equal("Standort", standort.Bezeichnung);
        Assert.Equal(beitragKennung, standort.TraegerGuid);
        Assert.Equal(KnotenKennung.Ort(ortId), standort.KnotenGuid);
        Assert.Equal("standort", standort.Rolle);

        var themaFest = verhaeltnisse[2];
        Assert.Equal(VerhaeltnisKennung.Thema("fest"), themaFest.VerhaeltnisGuid);
        Assert.Equal("thema", themaFest.Bezug);
        Assert.Equal("Thema", themaFest.Bezeichnung);
        Assert.Equal(KnotenKennung.Thema("fest"), themaFest.TraegerGuid);
        Assert.Equal(beitragKennung, themaFest.KnotenGuid);
        Assert.Equal("beitrag", themaFest.Rolle);

        var themaGarten = verhaeltnisse[3];
        Assert.Equal(VerhaeltnisKennung.Thema("garten"), themaGarten.VerhaeltnisGuid);
        Assert.Equal(KnotenKennung.Thema("garten"), themaGarten.TraegerGuid);
        Assert.Equal(beitragKennung, themaGarten.KnotenGuid);

        // Reihenfolge: Knoten vor Verhältnis.
        Assert.Equal(
            new[] { "knoten", "knoten", "knoten", "knoten", "anhaengen", "anhaengen", "anhaengen", "anhaengen" },
            naht.Reihenfolge);
    }

    [Fact]
    public async Task Beitrag_ohne_Hashtag_hat_kein_Thema()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(
            ortId, kontoId, "Ein Aushang ohne Marke.", Guid.NewGuid().ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var (ablauf, _) = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(beitragId));

        var knoten = (await connection.QueryAsync<RwiKnotenNachholEintrag>(
            "SELECT * FROM rwi_knoten_nachhol ORDER BY id;")).AsList();
        Assert.Equal(2, knoten.Count);
        Assert.DoesNotContain(knoten, k => k.Sichtbarkeit == "oeffentlich");

        var verhaeltnisse = (await connection.QueryAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol ORDER BY id;")).AsList();
        Assert.Equal(2, verhaeltnisse.Count);
        Assert.Equal("verfasser", verhaeltnisse[0].Bezug);
        Assert.Equal("standort_von", verhaeltnisse[1].Bezug);
        Assert.DoesNotContain(verhaeltnisse, v => v.Bezug == "thema");
    }

    [Fact]
    public async Task Loeschen_traegt_Verhaeltnisse_aus_und_laesst_Knoten_stehen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragKennung = Guid.NewGuid();
        var beitragId = await BeitragAnlegenAsync(
            ortId, kontoId, "Ein Aushang mit #garten und #fest.", beitragKennung.ToString("D"));
        var naht = new TestRwiVerhaeltnisse();
        var (ablauf, _) = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(beitragId));
        var geloescht = await ablauf.LoeschenAsync(beitragId, kontoId);
        Assert.True(geloescht.Geloescht);

        var knoten = await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM rwi_knoten_nachhol;");
        Assert.Equal(4L, knoten);

        var abZeilen = (await connection.QueryAsync<RwiNachholEintrag>(
            "SELECT * FROM rwi_nachhol WHERE richtung = 'ab' ORDER BY id;")).AsList();
        Assert.Equal(4, abZeilen.Count);
        Assert.Equal(VerhaeltnisKennung.Verfasser(beitragId), abZeilen[0].VerhaeltnisGuid);
        Assert.Equal(KnotenKennung.Konto(kontoId), abZeilen[0].KnotenGuid);
        Assert.Equal("verfasser", abZeilen[0].Rolle);
        Assert.Equal(VerhaeltnisKennung.Standort(beitragId), abZeilen[1].VerhaeltnisGuid);
        Assert.Equal(KnotenKennung.Ort(ortId), abZeilen[1].KnotenGuid);
        Assert.Equal("standort", abZeilen[1].Rolle);
        Assert.Equal(VerhaeltnisKennung.Thema("fest"), abZeilen[2].VerhaeltnisGuid);
        Assert.Equal(beitragKennung, abZeilen[2].KnotenGuid);
        Assert.Equal("beitrag", abZeilen[2].Rolle);
        Assert.Equal(VerhaeltnisKennung.Thema("garten"), abZeilen[3].VerhaeltnisGuid);
        Assert.Equal(beitragKennung, abZeilen[3].KnotenGuid);
        Assert.All(abZeilen, z => Assert.NotNull(z.ErledigtAm));
    }

    [Fact]
    public async Task Ausfall_bleibt_offen_und_Nachholen_erledigt_Knoten_vor_Verhaeltnis()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(
            ortId, kontoId, "Ein Aushang mit #garten und #fest.", Guid.NewGuid().ToString("D"));
        var naht = new TestRwiVerhaeltnisse { Erreichbar = false };
        var (ablauf, verhaeltnisse) = Ablauf(new RwiZugriffDoppel(), naht);

        Assert.True(await ablauf.VeroeffentlichenAsync(beitragId));

        var offeneKnoten = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_knoten_nachhol WHERE erledigt_am IS NULL;");
        Assert.Equal(4L, offeneKnoten);
        var offeneVerhaeltnisse = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;");
        Assert.Equal(4L, offeneVerhaeltnisse);

        // Doppelaufruf erzeugt dank des offenen Unique-Index keine zweite offene Zeile.
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var beitrag = await repository.LesenAsync(beitragId);
        var hashtags = await repository.HashtagsLesenAsync(beitragId);
        await verhaeltnisse.EinreihenBeitragAsync(beitrag!, hashtags);
        Assert.Equal(4L, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM rwi_knoten_nachhol;"));
        Assert.Equal(4L, await connection.ExecuteScalarAsync<long>("SELECT count(*) FROM rwi_nachhol;"));

        naht.Erreichbar = true;
        naht.Reihenfolge.Clear();
        await verhaeltnisse.NachholenAsync();

        Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_knoten_nachhol WHERE erledigt_am IS NULL;"));
        Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rwi_nachhol WHERE erledigt_am IS NULL;"));
        Assert.Equal(
            new[] { "knoten", "knoten", "knoten", "knoten", "anhaengen", "anhaengen", "anhaengen", "anhaengen" },
            naht.Reihenfolge);
    }

    [Fact]
    public async Task KnotenSichernAsync_sendet_nur_quelle_schluessel_sichtbarkeit()
    {
        var doppel = new PruefDoppel(_ => new HttpResponseMessage(HttpStatusCode.Created));
        var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
        var naht = new HttpRwiVerhaeltnisse(client, "geheim");
        var knoten = new RwiKnoten(Guid.NewGuid(), "mys", "konto:0190f0e0-0000-7000-8000-000000000001", "geschlossen");

        var ergebnis = await naht.KnotenSichernAsync(knoten);

        Assert.Equal(RwiVerhaeltnisErgebnis.Neu, ergebnis);
        Assert.Equal(HttpMethod.Put, doppel.LetzteAnfrage!.Method);
        Assert.Equal("/api/v1/rwi", doppel.LetzteAnfrage.RequestUri!.AbsolutePath);
        Assert.True(doppel.LetzteAnfrage.Headers.TryGetValues("X-Rwi-Schluessel", out var werte));
        Assert.Equal("geheim", werte!.Single());

        var rumpf = doppel.LetzterRumpf!;
        Assert.DoesNotContain("Ein Aushang", rumpf);
        Assert.DoesNotContain("Anna", rumpf);
        Assert.DoesNotContain("http", rumpf);
        using var doc = JsonDocument.Parse(rumpf);
        var wurzel = doc.RootElement;
        Assert.Equal(3, wurzel.EnumerateObject().Count());
        Assert.Equal("mys", wurzel.GetProperty("quelle").GetString());
        Assert.Equal(knoten.Schluessel, wurzel.GetProperty("schluessel").GetString());
        Assert.Equal("geschlossen", wurzel.GetProperty("sichtbarkeit").GetString());
    }

    [Fact]
    public async Task KnotenSichernAsync_ordnet_Status_codes_zu()
    {
        async Task<RwiVerhaeltnisErgebnis> Mit(HttpStatusCode code)
        {
            var doppel = new PruefDoppel(_ => new HttpResponseMessage(code));
            var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
            var naht = new HttpRwiVerhaeltnisse(client, null);
            return await naht.KnotenSichernAsync(new RwiKnoten(Guid.NewGuid(), "mys", "ort:x", "geschlossen"));
        }

        Assert.Equal(RwiVerhaeltnisErgebnis.Neu, await Mit(HttpStatusCode.Created));
        Assert.Equal(RwiVerhaeltnisErgebnis.Vorhanden, await Mit(HttpStatusCode.OK));
        Assert.Equal(RwiVerhaeltnisErgebnis.Unbrauchbar, await Mit(HttpStatusCode.BadRequest));
        Assert.Equal(RwiVerhaeltnisErgebnis.Unbrauchbar, await Mit(HttpStatusCode.Unauthorized));
        Assert.Equal(RwiVerhaeltnisErgebnis.Unbrauchbar, await Mit(HttpStatusCode.Conflict));
        Assert.Equal(RwiVerhaeltnisErgebnis.NichtGefunden, await Mit(HttpStatusCode.NotFound));
        Assert.Equal(RwiVerhaeltnisErgebnis.Ausfall, await Mit(HttpStatusCode.InternalServerError));
    }

    [Fact]
    public async Task Aufraeum_Bloecke_enthalten_rwi_knoten_nachhol_und_Schema_ist_zweimal_einspielbar()
    {
        var wurzel = new DirectoryInfo(AppContext.BaseDirectory);
        while (wurzel is not null && !File.Exists(Path.Combine(wurzel.FullName, "Mys.slnx")))
        {
            wurzel = wurzel.Parent;
        }

        Assert.NotNull(wurzel);
        var testDateien = Directory.GetFiles(Path.Combine(wurzel!.FullName, "tests", "Mys.Tests"), "*.cs");
        var mitDrop = testDateien
            .Where(d => File.ReadAllText(d).Contains("DROP TABLE IF EXISTS", StringComparison.Ordinal))
            .ToList();
        var bestehende = mitDrop.Where(d => Path.GetFileName(d) != "TreffpunkteRwiTests.cs").ToList();
        Assert.Equal(62, bestehende.Count);
        Assert.All(mitDrop, d => Assert.Contains("rwi_knoten_nachhol", File.ReadAllText(d)));
        Assert.All(mitDrop, d => Assert.Contains("konto_verbundenheit", File.ReadAllText(d)));

        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        await connection.ExecuteAsync(Schema());
    }
}
