using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class TerminDatenhaltungTests
{
    static TerminDatenhaltungTests()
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
        var jetzt = DateTimeOffset.UtcNow;
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Termin",
            Text = "Ein Terminbeitrag fuer den Ort.",
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = jetzt,
            IdempotenzSchluessel = Guid.NewGuid().ToString()
        });
    }

    private static TerminRepository Repository() => new(new MysDb(ConnectionString()));

    private static async Task<(Guid OrtId, Guid KontoId)> VorbereitenAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var kontoId = await KontoAnlegenAsync(ortId, "anna@example.de");
        return (ortId, kontoId);
    }

    private static TerminEintrag NeuerTermin(
        Guid ortId,
        Guid beitragId,
        DateTimeOffset beginn,
        DateTimeOffset ende,
        string sichtbarkeit = TerminRegeln.SichtbarkeitOeffentlich,
        string titel = "Sommerfest")
    {
        return new TerminEintrag
        {
            BeitragId = beitragId,
            OrtId = ortId,
            Titel = titel,
            Beschreibung = "Ein Termin im Ortskalender.",
            BeginnAm = beginn,
            EndeAm = ende,
            Zeitzone = "Europe/Berlin",
            Ganztaegig = false,
            Kostenlos = true,
            Veranstalter = "Heimatverein",
            Sichtbarkeit = sichtbarkeit,
            Zustand = TerminRegeln.ZustandGeplant
        };
    }

    [Fact]
    public async Task AnlegenUndLesenLiefertGleichenTermin()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        var ende = new DateTimeOffset(2026, 7, 1, 20, 0, 0, TimeSpan.Zero);

        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(ortId, beitragId, beginn, ende));
        var gelesen = await repository.LesenAsync(terminId);

        Assert.NotNull(gelesen);
        Assert.Equal(terminId, gelesen!.TerminId);
        Assert.Equal(beitragId, gelesen.BeitragId);
        Assert.Equal(ortId, gelesen.OrtId);
        Assert.Equal("Sommerfest", gelesen.Titel);
        Assert.Equal(beginn, gelesen.BeginnAm);
        Assert.Equal(ende, gelesen.EndeAm);
        Assert.Equal("Europe/Berlin", gelesen.Zeitzone);
        Assert.Equal(TerminRegeln.SichtbarkeitOeffentlich, gelesen.Sichtbarkeit);
        Assert.Equal(TerminRegeln.ZustandGeplant, gelesen.Zustand);

        Assert.Null(await repository.LesenAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListeOeffentlicherEnthaeltNurUeberlappendeOeffentlicheTermine()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var repository = Repository();
        var von = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        var bis = new DateTimeOffset(2026, 7, 2, 0, 0, 0, TimeSpan.Zero);

        var ueberlappt = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 6, 30, 22, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 2, 0, 0, TimeSpan.Zero)));
        var ausserhalb = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 5, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 5, 12, 0, 0, TimeSpan.Zero)));
        var intern = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero),
            TerminRegeln.SichtbarkeitIntern));

        var liste = await repository.ListeOeffentlicherAsync(ortId, von, bis);
        var ids = liste.Select(x => x.TerminId).ToList();

        Assert.Contains(ueberlappt, ids);
        Assert.DoesNotContain(ausserhalb, ids);
        Assert.DoesNotContain(intern, ids);
    }

    [Fact]
    public async Task ListeOeffentlicherSortiertNachBeginnDannTerminId()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var repository = Repository();
        var von = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        var bis = new DateTimeOffset(2026, 7, 10, 0, 0, 0, TimeSpan.Zero);

        var spaeter = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 3, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 3, 12, 0, 0, TimeSpan.Zero)));
        var fruehA = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 2, 12, 0, 0, TimeSpan.Zero)));
        var fruehB = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 2, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 2, 12, 0, 0, TimeSpan.Zero)));

        var liste = await repository.ListeOeffentlicherAsync(ortId, von, bis);
        var ids = liste.Select(x => x.TerminId).ToList();

        Assert.Equal(3, ids.Count);
        Assert.Equal(spaeter, ids[2]);
        var erwarteteFruehe = new[] { fruehA, fruehB }.OrderBy(x => x).ToArray();
        Assert.Equal(erwarteteFruehe, ids.Take(2).ToArray());
    }

    [Fact]
    public async Task AbsageBleibtLesbarUndGrundSichtbar()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var repository = Repository();
        var terminId = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId),
            new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 1, 20, 0, 0, TimeSpan.Zero)));

        var abgesagtAm = new DateTimeOffset(2026, 6, 20, 9, 0, 0, TimeSpan.Zero);
        var geaendert = await repository.ZustandSetzenAsync(
            terminId, TerminRegeln.ZustandAbgesagt, abgesagtAm, "Veranstalter krank");

        Assert.True(geaendert);
        var gelesen = await repository.LesenAsync(terminId);
        Assert.NotNull(gelesen);
        Assert.Equal(TerminRegeln.ZustandAbgesagt, gelesen!.Zustand);
        Assert.Equal(abgesagtAm, gelesen.AbgesagtAm);
        Assert.Equal("Veranstalter krank", gelesen.AbsageGrund);
    }

    [Fact]
    public async Task ZeitzoneWirdAlsUtcGespeichertUndUnveraendertGelesen()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var repository = Repository();

        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var ortszeit = new DateTime(2026, 12, 26, 23, 30, 0, DateTimeKind.Unspecified);
        var beginnUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(ortszeit, berlin), TimeSpan.Zero);
        var endeUtc = beginnUtc.AddHours(1);

        var terminId = await repository.AnlegenAsync(NeuerTermin(
            ortId, await BeitragAnlegenAsync(ortId, kontoId), beginnUtc, endeUtc));
        var gelesen = await repository.LesenAsync(terminId);

        Assert.NotNull(gelesen);
        Assert.Equal(beginnUtc, gelesen!.BeginnAm);
        Assert.Equal(endeUtc, gelesen.EndeAm);
        Assert.Equal(22, gelesen.BeginnAm.UtcDateTime.Hour);
        Assert.Equal(30, gelesen.BeginnAm.UtcDateTime.Minute);
        Assert.Equal("Europe/Berlin", gelesen.Zeitzone);
    }

    [Fact]
    public void RegelnPruefenZeitzoneUndZeitraum()
    {
        Assert.True(TerminRegeln.IstZeitzoneGueltig("Europe/Berlin"));
        Assert.False(TerminRegeln.IstZeitzoneGueltig("Mars/Base"));
        Assert.False(TerminRegeln.IstZeitzoneGueltig(""));
        Assert.False(TerminRegeln.IstZeitzoneGueltig(null));

        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        Assert.True(TerminRegeln.IstZeitraumGueltig(beginn, beginn.AddHours(1)));
        Assert.False(TerminRegeln.IstZeitraumGueltig(beginn, beginn));
        Assert.False(TerminRegeln.IstZeitraumGueltig(beginn, beginn.AddHours(-1)));

        Assert.True(TerminRegeln.IstTitelGueltig("Sommerfest"));
        Assert.False(TerminRegeln.IstTitelGueltig("   "));
        Assert.False(TerminRegeln.IstTitelGueltig(new string('x', 201)));
        Assert.True(TerminRegeln.IstSichtbarkeitGueltig("intern"));
        Assert.True(TerminRegeln.IstSichtbarkeitGueltig("oeffentlich"));
        Assert.False(TerminRegeln.IstSichtbarkeitGueltig("privat"));
    }

    [Fact]
    public async Task ZweiterTerminMitDerselbenBeitragIdWirdAbgewiesen()
    {
        var (ortId, kontoId) = await VorbereitenAsync();
        var beitragId = await BeitragAnlegenAsync(ortId, kontoId);
        var repository = Repository();
        var beginn = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);

        await repository.AnlegenAsync(NeuerTermin(ortId, beitragId, beginn, beginn.AddHours(2)));

        var fehler = await Assert.ThrowsAsync<PostgresException>(() =>
            repository.AnlegenAsync(NeuerTermin(ortId, beitragId, beginn, beginn.AddHours(2))));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, fehler.SqlState);
    }
}
