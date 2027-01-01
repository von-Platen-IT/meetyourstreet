using System.Net;
using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragWiderrufTests
{
    private const string Heimatadresse = "https://mys.test";

    static BeitragWiderrufTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly Func<string, RwiWiderrufErgebnis> _widerruf;

        public RwiDoppel(Func<string, RwiWiderrufErgebnis> widerruf)
        {
            _widerruf = widerruf;
        }

        public int WiderrufAufrufe { get; private set; }
        public string? LetzteKennung { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            LetzteKennung = kennung;
            WiderrufAufrufe++;
            return Task.FromResult(_widerruf(kennung));
        }
    }

    private sealed class PruefDoppel : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _antwort;

        public PruefDoppel(Func<HttpRequestMessage, HttpResponseMessage> antwort)
        {
            _antwort = antwort;
        }

        public HttpRequestMessage? LetzteAnfrage { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LetzteAnfrage = request;
            return Task.FromResult(_antwort(request));
        }
    }

    private static HttpRwiZugriff Klient(PruefDoppel doppel)
    {
        var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
        return new HttpRwiZugriff(client);
    }

    private static HttpResponseMessage Antwort(HttpStatusCode status) => new(status);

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

    private static BeitragAblaeufe Ablauf(IRwiZugriff? rwi)
    {
        var db = new MysDb(ConnectionString());
        return new BeitragAblaeufe(
            new BeitragRepository(db),
            new OrtRepository(db),
            rwi,
            Heimatadresse);
    }

    private static async Task<Guid> WiderrufenenBeitragAnlegenAsync(Guid ortId, Guid kontoId)
    {
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var indexierer = new RwiDoppel(_ => RwiWiderrufErgebnis.Bestaetigt);
        Assert.True(await Ablauf(indexierer).IndexierenAsync(beitragId));
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        return beitragId;
    }

    [Fact]
    public async Task KarteWiderrufen_204_liefert_Bestaetigt_und_nutzt_DELETE()
    {
        var kennung = Guid.NewGuid();
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.NoContent));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.KarteWiderrufenAsync(kennung.ToString("D"));

        Assert.Equal(RwiWiderrufErgebnis.Bestaetigt, ergebnis);
        Assert.Equal(HttpMethod.Delete, doppel.LetzteAnfrage!.Method);
        Assert.Equal($"/api/v1/rwi/{kennung:D}", doppel.LetzteAnfrage.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task KarteWiderrufen_404_liefert_Bestaetigt()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.NotFound));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.KarteWiderrufenAsync(Guid.NewGuid().ToString("D"));

        Assert.Equal(RwiWiderrufErgebnis.Bestaetigt, ergebnis);
    }

    [Fact]
    public async Task KarteWiderrufen_400_liefert_Unbrauchbar()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.BadRequest));
        var zugriff = Klient(doppel);

        var ergebnis = await zugriff.KarteWiderrufenAsync(Guid.NewGuid().ToString("D"));

        Assert.Equal(RwiWiderrufErgebnis.Unbrauchbar, ergebnis);
    }

    [Fact]
    public async Task KarteWiderrufen_500_und_Wurf_liefern_Ausfall()
    {
        var server = await Klient(new PruefDoppel(_ => Antwort(HttpStatusCode.InternalServerError)))
            .KarteWiderrufenAsync(Guid.NewGuid().ToString("D"));
        var wurf = await Klient(new PruefDoppel(_ => throw new HttpRequestException("kein Netz")))
            .KarteWiderrufenAsync(Guid.NewGuid().ToString("D"));

        Assert.Equal(RwiWiderrufErgebnis.Ausfall, server);
        Assert.Equal(RwiWiderrufErgebnis.Ausfall, wurf);
    }

    [Fact]
    public async Task KarteWiderrufen_kodiert_Kennung_als_Pfadanteil()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.NoContent));
        var zugriff = Klient(doppel);

        await zugriff.KarteWiderrufenAsync("a/b c");

        Assert.Equal("/api/v1/rwi/a%2Fb%20c", doppel.LetzteAnfrage!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Widerrufen_204_setzt_bestaetigt_und_zeitpunkt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await WiderrufenenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusAusstehend, vorher!.WiderrufStatus);
        Assert.NotNull(vorher.RwiKennung);
        var rwi = new RwiDoppel(_ => RwiWiderrufErgebnis.Bestaetigt);

        var erfolg = await Ablauf(rwi).WiderrufenAsync(beitragId);

        Assert.True(erfolg);
        Assert.Equal(1, rwi.WiderrufAufrufe);
        Assert.Equal(vorher.RwiKennung, rwi.LetzteKennung);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen!.WiderrufStatus);
        Assert.NotNull(gelesen.RwiWiderrufenAm);
        Assert.True(gelesen.ZuletztGeaendertAm >= vorher.ZuletztGeaendertAm);
    }

    [Fact]
    public async Task Widerrufen_404_setzt_bestaetigt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await WiderrufenenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var rwi = new RwiDoppel(_ => RwiWiderrufErgebnis.Bestaetigt);

        var erfolg = await Ablauf(rwi).WiderrufenAsync(beitragId);

        Assert.True(erfolg);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusBestaetigt, gelesen!.WiderrufStatus);
        Assert.NotNull(gelesen.RwiWiderrufenAm);
    }

    [Fact]
    public async Task Widerrufen_Ausfall_laesst_ausstehend()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await WiderrufenenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var vorher = await repository.LesenAsync(beitragId);
        var rwi = new RwiDoppel(_ => RwiWiderrufErgebnis.Ausfall);

        var erfolg = await Ablauf(rwi).WiderrufenAsync(beitragId);

        Assert.False(erfolg);
        Assert.Equal(1, rwi.WiderrufAufrufe);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusAusstehend, gelesen!.WiderrufStatus);
        Assert.Null(gelesen.RwiWiderrufenAm);
        Assert.Equal(vorher!.ZuletztGeaendertAm, gelesen.ZuletztGeaendertAm);
    }

    [Fact]
    public async Task Widerrufen_ohne_rwi_kennung_setzt_nicht_erforderlich_ohne_aufruf()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var rwi = new RwiDoppel(_ => RwiWiderrufErgebnis.Bestaetigt);

        var erfolg = await Ablauf(rwi).WiderrufenAsync(beitragId);

        Assert.True(erfolg);
        Assert.Equal(0, rwi.WiderrufAufrufe);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.WiderrufStatusNichtErforderlich, gelesen!.WiderrufStatus);
        Assert.Null(gelesen.RwiWiderrufenAm);
    }

    [Fact]
    public async Task Widerrufen_zweiter_Aufruf_ist_idempotent()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await WiderrufenenBeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        var rwi = new RwiDoppel(_ => RwiWiderrufErgebnis.Bestaetigt);

        Assert.True(await Ablauf(rwi).WiderrufenAsync(beitragId));
        var nachErstem = await repository.LesenAsync(beitragId);

        Assert.True(await Ablauf(rwi).WiderrufenAsync(beitragId));
        var nachZweitem = await repository.LesenAsync(beitragId);

        Assert.Equal(1, rwi.WiderrufAufrufe);
        Assert.Equal(nachErstem!.WiderrufStatus, nachZweitem!.WiderrufStatus);
        Assert.Equal(nachErstem.RwiWiderrufenAm, nachZweitem.RwiWiderrufenAm);
        Assert.Equal(nachErstem.ZuletztGeaendertAm, nachZweitem.ZuletztGeaendertAm);
    }
}
