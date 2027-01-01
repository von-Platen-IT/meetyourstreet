using System.Net;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web.Rwi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class BeitragIndexierungTests
{
    private const string Heimatadresse = "https://mys.test";

    static BeitragIndexierungTests()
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

        public RwiKarte? LetzteKarte { get; private set; }
        public int Aufrufe { get; private set; }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            LetzteKarte = karte;
            Aufrufe++;
            return Task.FromResult(_antwort(karte));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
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

    private static HttpRwiZugriff Klient(PruefDoppel doppel)
    {
        var client = new HttpClient(doppel) { BaseAddress = new Uri("http://rwi.test") };
        return new HttpRwiZugriff(client);
    }

    private static HttpResponseMessage Antwort(HttpStatusCode status, string? location = null)
    {
        var antwort = new HttpResponseMessage(status);
        if (location is not null)
        {
            antwort.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        }

        return antwort;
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

    [Fact]
    public void Permalink_entspricht_Heimatadresse_und_beitragId()
    {
        var id = Guid.Parse("0190f0e0-0000-7000-8000-000000000001");

        Assert.Equal($"https://mys.test/b/{id:D}", Permalink.Bilde("https://mys.test", id));
        Assert.Equal($"https://mys.test/b/{id:D}", Permalink.Bilde("https://mys.test/", id));
        Assert.Throws<InvalidOperationException>(() => Permalink.Bilde("keine-adresse", id));
    }

    [Fact]
    public async Task KarteAnlegen_201_liefert_Neu_mit_Kennung_aus_Location()
    {
        var kennung = Guid.NewGuid();
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.Created, $"/api/v1/rwi/{kennung}"));
        var zugriff = Klient(doppel);
        var karte = new RwiKarte(
            "https://mys.test/b/0190f0e0-0000-7000-8000-000000000001",
            DateTimeOffset.FromUnixTimeSeconds(1765000000),
            51.09,
            6.15);

        var ergebnis = await zugriff.KarteAnlegenAsync(karte);

        Assert.Equal(RwiKartenErgebnis.Neu, ergebnis.Ergebnis);
        Assert.Equal(kennung, ergebnis.Kennung);
        Assert.Equal(HttpMethod.Put, doppel.LetzteAnfrage!.Method);
        Assert.Equal("/api/v1/rwi", doppel.LetzteAnfrage.RequestUri!.AbsolutePath);

        using var doc = JsonDocument.Parse(doppel.LetzterRumpf!);
        var wurzel = doc.RootElement;
        Assert.Equal(3, wurzel.EnumerateObject().Count());
        Assert.Equal(karte.Url, wurzel.GetProperty("url").GetString());
        var time = wurzel.GetProperty("time");
        Assert.Equal(1765000000, time.GetProperty("von").GetInt64());
        Assert.Equal(1765000000, time.GetProperty("bis").GetInt64());
        var location = wurzel.GetProperty("location");
        Assert.Equal(51.09, location.GetProperty("lat").GetDouble(), 5);
        Assert.Equal(6.15, location.GetProperty("lon").GetDouble(), 5);
        Assert.False(wurzel.TryGetProperty("typeId", out _));
        Assert.False(wurzel.TryGetProperty("relations", out _));
        Assert.False(wurzel.TryGetProperty("meta", out _));
    }

    [Fact]
    public async Task KarteAnlegen_200_liefert_Ergaenzt()
    {
        var kennung = Guid.NewGuid();
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.OK, $"/api/v1/rwi/{kennung}"));
        var zugriff = Klient(doppel);
        var karte = new RwiKarte("https://mys.test/b/x", DateTimeOffset.FromUnixTimeSeconds(1765000000), 51.09, 6.15);

        var ergebnis = await zugriff.KarteAnlegenAsync(karte);

        Assert.Equal(RwiKartenErgebnis.Ergaenzt, ergebnis.Ergebnis);
        Assert.Equal(kennung, ergebnis.Kennung);
    }

    [Fact]
    public async Task KarteAnlegen_409_liefert_Kollision()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.Conflict));
        var zugriff = Klient(doppel);
        var karte = new RwiKarte("https://mys.test/b/x", DateTimeOffset.FromUnixTimeSeconds(1765000000), 51.09, 6.15);

        var ergebnis = await zugriff.KarteAnlegenAsync(karte);

        Assert.Equal(RwiKartenErgebnis.Kollision, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task KarteAnlegen_400_liefert_Unbrauchbar()
    {
        var doppel = new PruefDoppel(_ => Antwort(HttpStatusCode.BadRequest));
        var zugriff = Klient(doppel);
        var karte = new RwiKarte("https://mys.test/b/x", DateTimeOffset.FromUnixTimeSeconds(1765000000), 51.09, 6.15);

        var ergebnis = await zugriff.KarteAnlegenAsync(karte);

        Assert.Equal(RwiKartenErgebnis.Unbrauchbar, ergebnis.Ergebnis);
        Assert.Null(ergebnis.Kennung);
    }

    [Fact]
    public async Task KarteAnlegen_500_und_Wurf_liefern_Ausfall()
    {
        var karte = new RwiKarte("https://mys.test/b/x", DateTimeOffset.FromUnixTimeSeconds(1765000000), 51.09, 6.15);

        var server = await Klient(new PruefDoppel(_ => Antwort(HttpStatusCode.InternalServerError)))
            .KarteAnlegenAsync(karte);
        var wurf = await Klient(new PruefDoppel(_ => throw new HttpRequestException("kein Netz")))
            .KarteAnlegenAsync(karte);

        Assert.Equal(RwiKartenErgebnis.Ausfall, server.Ergebnis);
        Assert.Equal(RwiKartenErgebnis.Ausfall, wurf.Ergebnis);
    }

    [Fact]
    public async Task Indexieren_201_setzt_indexiert_und_laesst_zustand_unveroeffentlicht()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var zeitpunkt = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId, zeitpunkt);
        var kennung = Guid.NewGuid();
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, kennung));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.True(geaendert);
        var gelesen = await new BeitragRepository(new MysDb(ConnectionString())).LesenAsync(beitragId);
        Assert.NotNull(gelesen);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusIndexiert, gelesen!.VeroeffentlichungsStatus);
        Assert.Equal(kennung.ToString("D"), gelesen.RwiKennung);
        Assert.Equal($"{Heimatadresse}/b/{beitragId:D}", gelesen.RwiAdresse);
        Assert.NotNull(gelesen.RwiVeroeffentlichtAm);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, gelesen.Zustand);
        Assert.Equal(zeitpunkt, gelesen.VeroeffentlichtAm);

        Assert.NotNull(rwi.LetzteKarte);
        Assert.Equal(gelesen.RwiAdresse, rwi.LetzteKarte!.Url);
        Assert.Equal(zeitpunkt, rwi.LetzteKarte.VeroeffentlichtAm);
        Assert.Equal(51.09, rwi.LetzteKarte.Lat, 5);
        Assert.Equal(6.15, rwi.LetzteKarte.Lon, 5);
    }

    [Fact]
    public async Task Indexieren_200_setzt_indexiert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var kennung = Guid.NewGuid();
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Ergaenzt, kennung));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.True(geaendert);
        var gelesen = await new BeitragRepository(new MysDb(ConnectionString())).LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusIndexiert, gelesen!.VeroeffentlichungsStatus);
        Assert.Equal(kennung.ToString("D"), gelesen.RwiKennung);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, gelesen.Zustand);
    }

    [Fact]
    public async Task Indexieren_409_setzt_fehlgeschlagen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Kollision, null));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.True(geaendert);
        var gelesen = await new BeitragRepository(new MysDb(ConnectionString())).LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusFehlgeschlagen, gelesen!.VeroeffentlichungsStatus);
        Assert.Null(gelesen.RwiKennung);
        Assert.Equal(BeitragRegeln.ZustandUnveroeffentlicht, gelesen.Zustand);
    }

    [Fact]
    public async Task Indexieren_400_setzt_fehlgeschlagen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Unbrauchbar, null));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.True(geaendert);
        var gelesen = await new BeitragRepository(new MysDb(ConnectionString())).LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusFehlgeschlagen, gelesen!.VeroeffentlichungsStatus);
        Assert.Null(gelesen.RwiKennung);
    }

    [Fact]
    public async Task Indexieren_Ausfall_laesst_nicht_indexiert()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.False(geaendert);
        var gelesen = await new BeitragRepository(new MysDb(ConnectionString())).LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, gelesen!.VeroeffentlichungsStatus);
        Assert.Null(gelesen.RwiKennung);
        Assert.Null(gelesen.RwiAdresse);
        Assert.Null(gelesen.RwiVeroeffentlichtAm);
    }

    [Fact]
    public async Task Verspaeteter_Erfolg_bei_widerrufen_wird_verworfen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandWiderrufen, DateTimeOffset.UtcNow);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.False(geaendert);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandWiderrufen, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, gelesen.VeroeffentlichungsStatus);
        Assert.Null(gelesen.RwiKennung);
        Assert.Null(gelesen.RwiAdresse);
    }

    [Fact]
    public async Task Verspaeteter_Erfolg_bei_geloescht_wird_verworfen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = new BeitragRepository(new MysDb(ConnectionString()));
        await repository.ZustandSetzenAsync(beitragId, BeitragRegeln.ZustandGeloescht, DateTimeOffset.UtcNow);
        var rwi = new RwiDoppel(_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));

        var geaendert = await Ablauf(rwi).IndexierenAsync(beitragId);

        Assert.False(geaendert);
        var gelesen = await repository.LesenAsync(beitragId);
        Assert.Equal(BeitragRegeln.ZustandGeloescht, gelesen!.Zustand);
        Assert.Equal(BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert, gelesen.VeroeffentlichungsStatus);
        Assert.Null(gelesen.RwiKennung);
    }

    [Fact]
    public void Registrierung_verdrahtet_BeitragAblaeufe()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Mys"] = ConnectionString(),
                ["MeetYourStreet:Heimatadresse"] = Heimatadresse
            })
            .Build();
        var services = new ServiceCollection();

        services.AddMysData(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetService<BeitragAblaeufe>());
    }
}
