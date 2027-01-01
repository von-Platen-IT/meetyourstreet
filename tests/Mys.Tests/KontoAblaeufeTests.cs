using System.Reflection;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class KontoAblaeufeTests
{
    private const string GueltigesPasswort = "Geheim123!456";

    static KontoAblaeufeTests()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private sealed class TestVersandNaht : IVersandNaht
    {
        public List<VersandAuftrag> Auftraege { get; } = new();

        public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
        {
            Auftraege.Add(auftrag);
            return Task.CompletedTask;
        }
    }

    private static string ConnectionString()
    {
        return Environment.GetEnvironmentVariable("MYS_TEST_CONNECTION")
            ?? throw new InvalidOperationException("MYS_TEST_CONNECTION fehlt.");
    }

    private static MysDb Db() => new(ConnectionString());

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
        var repository = new OrtRepository(Db());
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

    private static KontoAblaeufe Ablaeufe(TestVersandNaht naht)
    {
        var db = Db();
        return new KontoAblaeufe(
            new KontoRepository(db),
            new SitzungRepository(db),
            new BestaetigungRepository(db),
            naht);
    }

    private static async Task<(Guid KontoId, string Token)> RegistriereAsync(
        KontoAblaeufe ablaeufe,
        TestVersandNaht naht,
        Guid ortId,
        string email = "anna@example.de")
    {
        var ergebnis = await ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag(email, GueltigesPasswort, "Anna", ortId));
        var auftrag = naht.Auftraege.Last();
        return (ergebnis.KontoId, auftrag.Token);
    }

    [Fact]
    public void PasswortMindestlaenge12()
    {
        Assert.False(KontoRegeln.IstPasswortGueltig(null));
        Assert.False(KontoRegeln.IstPasswortGueltig(""));
        Assert.False(KontoRegeln.IstPasswortGueltig("12345678901"));
        Assert.True(KontoRegeln.IstPasswortGueltig("123456789012"));
        Assert.Equal(12, KontoRegeln.PasswortMindestlaenge);
    }

    [Fact]
    public void GeraeteKennungIstGekuerzterSha256OhneRohdaten()
    {
        var roh = "geraet-abc";
        var kennung = GeraeteKennung.Bilde(roh);
        Assert.NotNull(kennung);
        Assert.Equal(16, kennung!.Length);
        Assert.Equal(TokenHasher.Hashe(roh)[..16], kennung);
        Assert.NotEqual(roh, kennung);
        Assert.Null(GeraeteKennung.Bilde(null));
        Assert.Null(GeraeteKennung.Bilde("   "));
    }

    [Fact]
    public async Task RegistrierungSchliesstAbUndSendetTokenGenauEinmal()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);

        var ergebnis = await ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag("Anna@Example.DE", GueltigesPasswort, "Anna", ortId));

        var konto = await new KontoRepository(Db()).LadenAsync(ergebnis.KontoId);
        Assert.NotNull(konto);
        Assert.Equal(KontoRegeln.ZustandAktiv, konto!.Zustand);
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitUnbestaetigt, konto.OrtszugehoerigkeitStatus);
        Assert.Null(konto.EmailBestaetigtAm);
        Assert.NotEqual(GueltigesPasswort, konto.PasswortHash);
        Assert.True(PasswortHasher.Pruefe(konto.PasswortHash, GueltigesPasswort));
        Assert.Equal("anna@example.de", konto.EmailNormalisiert);

        Assert.Single(naht.Auftraege);
        var auftrag = naht.Auftraege[0];
        Assert.Equal(KontoRegeln.ZweckEmailBestaetigung, auftrag.Zweck);
        Assert.Equal("Anna@Example.DE", auftrag.Empfaenger);
        Assert.False(string.IsNullOrEmpty(auftrag.Token));

        var bestaetigung = await new BestaetigungRepository(Db()).LadenAsync(ergebnis.BestaetigungId);
        Assert.NotNull(bestaetigung);
        Assert.Equal(TokenHasher.Hashe(auftrag.Token), bestaetigung!.TokenHash);
        Assert.NotEqual(auftrag.Token, bestaetigung.TokenHash);

        // Token steht nie im Klartext in der Datenbank.
        var klartext = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_bestaetigung WHERE token_hash = @Token;",
            new { Token = auftrag.Token });
        Assert.Equal(0, klartext);
    }

    [Fact]
    public async Task RegistrierungOhneOrtOderKurzesPasswortAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag("a@example.de", GueltigesPasswort, "A", null)));

        await Assert.ThrowsAsync<ArgumentException>(() => ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag("a@example.de", "kurz", "A", ortId)));

        await Assert.ThrowsAsync<ArgumentException>(() => ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag("a@example.de", "12345678901", "A", ortId)));

        Assert.Empty(naht.Auftraege);
    }

    [Fact]
    public async Task EmailBestaetigungSetztZeitpunktUndTokenEinmalig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, token) = await RegistriereAsync(ablaeufe, naht, ortId);

        Assert.True(await ablaeufe.EmailBestaetigenAsync(token));

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.NotNull(konto!.EmailBestaetigtAm);

        var bestaetigungId = await connection.ExecuteScalarAsync<Guid>(
            "SELECT bestaetigung_id FROM konto_bestaetigung WHERE konto_id = @KontoId;",
            new { KontoId = kontoId });
        var bestaetigung = await new BestaetigungRepository(Db()).LadenAsync(bestaetigungId);
        Assert.NotNull(bestaetigung);
        Assert.NotNull(bestaetigung!.VerbrauchtAm);

        // Einmalig verwendbar.
        Assert.False(await ablaeufe.EmailBestaetigenAsync(token));

        // Abgelaufener Token wird abgewiesen.
        var abgelaufen = TokenHasher.ErzeugeToken();
        await new BestaetigungRepository(Db()).AnlegenAsync(
            kontoId, null, KontoRegeln.ZweckEmailBestaetigung, KontoRegeln.WegEmail,
            abgelaufen, null, DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.False(await ablaeufe.EmailBestaetigenAsync(abgelaufen));
    }

    [Fact]
    public async Task FalschesPasswortKeineSitzung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortId);

        // Gegenbeispiel 2: falsches Passwort -> keine Sitzung.
        var falsch = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", "FalschesPasswort123", "geraet-1"));
        Assert.Null(falsch);
        Assert.Empty(await new SitzungRepository(Db()).ListeJeKontoAsync(kontoId));

        var erfolg = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-1"));
        Assert.NotNull(erfolg);
        Assert.Equal(kontoId, erfolg!.KontoId);
        Assert.False(string.IsNullOrEmpty(erfolg.Sitzungsschluessel));

        var sitzung = await new SitzungRepository(Db()).LadenNachSchluesselAsync(erfolg.Sitzungsschluessel);
        Assert.NotNull(sitzung);
        Assert.Equal(GeraeteKennung.Bilde("geraet-1"), sitzung!.GeraetKennung);
        Assert.NotEqual("geraet-1", sitzung.GeraetKennung);
        Assert.Equal(16, sitzung.GeraetKennung!.Length);

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.NotNull(konto!.ZuletztAngemeldetAm);
    }

    [Fact]
    public async Task GesperrtesUndGeloeschtesKontoAbgewiesen()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortId);

        var anmeldung = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-1"));
        Assert.NotNull(anmeldung);

        await ablaeufe.SperrenAsync(kontoId, "Verstoss gegen Regeln");

        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal(KontoRegeln.ZustandGesperrt, konto!.Zustand);
        Assert.NotNull(konto.GesperrtAm);
        Assert.Equal("Verstoss gegen Regeln", konto.Sperrgrund);

        var sitzung = await new SitzungRepository(Db()).LadenNachSchluesselAsync(anmeldung!.Sitzungsschluessel);
        Assert.NotNull(sitzung);
        Assert.NotNull(sitzung!.WiderrufenAm);
        Assert.Equal(KontoRegeln.WiderrufSperre, sitzung.WiderrufenGrund);

        // Gegenbeispiel 6: gesperrtes Konto kann sich nicht anmelden.
        Assert.Null(await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-2")));

        Assert.True(await ablaeufe.LoeschenAsync(kontoId));
        Assert.Null(await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-3")));
    }

    [Fact]
    public async Task PasswortResetWiderruftAlleSitzungenUndErneuertStempel()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortId);

        var s1 = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-1"));
        var s2 = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-2"));
        Assert.NotNull(s1);
        Assert.NotNull(s2);

        var vorher = await new KontoRepository(Db()).LadenAsync(kontoId);
        var stempelVorher = vorher!.SicherheitsStempel;

        await ablaeufe.PasswortResetAnfordernAsync(kontoId);
        var auftrag = naht.Auftraege.Last();
        Assert.Equal(KontoRegeln.ZweckPasswortReset, auftrag.Zweck);
        Assert.Equal("anna@example.de", auftrag.Empfaenger);

        const string neuesPasswort = "NeuesPasswort123";
        Assert.True(await ablaeufe.PasswortResetAbschliessenAsync(auftrag.Token, neuesPasswort));

        var nachher = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(nachher);
        Assert.True(PasswortHasher.Pruefe(nachher!.PasswortHash, neuesPasswort));
        Assert.False(PasswortHasher.Pruefe(nachher.PasswortHash, GueltigesPasswort));
        Assert.NotEqual(stempelVorher, nachher.SicherheitsStempel);

        var sitzungen = new SitzungRepository(Db());
        foreach (var schluessel in new[] { s1!.Sitzungsschluessel, s2!.Sitzungsschluessel })
        {
            var sitzung = await sitzungen.LadenNachSchluesselAsync(schluessel);
            Assert.NotNull(sitzung);
            Assert.NotNull(sitzung!.WiderrufenAm);
            Assert.Equal(KontoRegeln.WiderrufPasswortReset, sitzung.WiderrufenGrund);
        }

        // Token einmalig verwendbar.
        Assert.False(await ablaeufe.PasswortResetAbschliessenAsync(auftrag.Token, "NochEinPasswort123"));

        // Altes Passwort abgewiesen, neues Passwort erfolgreich.
        Assert.Null(await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-3")));
        Assert.NotNull(await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", neuesPasswort, "geraet-3")));
    }

    [Fact]
    public async Task WohnortwechselAendertKontoIdNichtUndMachtAlteOrtsbestaetigungUngueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortA = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ortB = await OrtAnlegenAsync("2867542", "Heinsberg");
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortA);

        var bestaetigungen = new BestaetigungRepository(Db());
        var alteOrtsbestaetigung = await bestaetigungen.AnlegenAsync(
            kontoId, ortA, KontoRegeln.ZweckOrtszugehoerigkeit, KontoRegeln.WegPostkarte,
            null, "kennzeichen-a", DateTimeOffset.UtcNow.AddDays(7));

        var wechsel = await ablaeufe.WohnortWechselnAsync(new WohnortwechselAuftrag(kontoId, ortB));

        // Gegenbeispiel 4: konto_id bleibt, ort_id neu, Status unbestaetigt.
        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal(kontoId, konto!.KontoId);
        Assert.Equal(ortB, konto.OrtId);
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitUnbestaetigt, konto.OrtszugehoerigkeitStatus);

        // Alte Ortsbestaetigung ist ungueltig, neue an ortB gebunden.
        var alteGeladen = await bestaetigungen.LadenAsync(alteOrtsbestaetigung.BestaetigungId);
        Assert.NotNull(alteGeladen);
        Assert.True(alteGeladen!.GueltigBis <= DateTimeOffset.UtcNow || alteGeladen.VerbrauchtAm is not null);

        var neueGeladen = await bestaetigungen.LadenAsync(wechsel.BestaetigungId);
        Assert.NotNull(neueGeladen);
        Assert.Equal(ortB, neueGeladen!.OrtId);
        Assert.Equal(KontoRegeln.ZweckOrtszugehoerigkeit, neueGeladen.Zweck);

        // Gegenbeispiel 9: Bestaetigung fuer Ort A gilt nicht fuer Ort B und umgekehrt.
        Assert.False(await ablaeufe.OrtszugehoerigkeitBestaetigenAsync(
            alteOrtsbestaetigung.BestaetigungId, ortA));
        Assert.False(await ablaeufe.OrtszugehoerigkeitBestaetigenAsync(
            wechsel.BestaetigungId, ortA));
        Assert.True(await ablaeufe.OrtszugehoerigkeitBestaetigenAsync(
            wechsel.BestaetigungId, ortB));

        var nachBestaetigung = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.Equal(KontoRegeln.OrtszugehoerigkeitBestaetigt, nachBestaetigung!.OrtszugehoerigkeitStatus);
    }

    [Fact]
    public async Task LoeschungLeertPersonenbezogeneFelderUndLoeschtAbhaengigkeiten()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortId);

        await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-1"));

        var rollen = new RolleRepository(Db());
        var rolleId = await rollen.AnlegenAsync("moderator", "Moderation");
        await rollen.ZuordnenAsync(kontoId, rolleId);

        await new KontoExternRepository(Db()).VerknuepfenAsync(kontoId, "buergerlobby", "ext-1");

        var vorher = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(vorher);

        Assert.True(await ablaeufe.LoeschenAsync(kontoId));

        // Gegenbeispiel 5: personenbezogene Felder geleert, konto_id bleibt pseudonym.
        var konto = await new KontoRepository(Db()).LadenAsync(kontoId);
        Assert.NotNull(konto);
        Assert.Equal(kontoId, konto!.KontoId);
        Assert.Equal(vorher!.ErstelltAm, konto.ErstelltAm);
        Assert.Equal(KontoRegeln.ZustandGeloescht, konto.Zustand);
        Assert.NotNull(konto.GeloeschtAm);
        Assert.Null(konto.Email);
        Assert.Null(konto.EmailNormalisiert);
        Assert.Null(konto.Anzeigename);
        Assert.Null(konto.PasswortHash);
        Assert.Null(konto.PasswortGeaendertAm);
        Assert.Null(konto.SicherheitsStempel);
        Assert.Null(konto.EmailBestaetigtAm);
        Assert.Null(konto.OrtId);
        Assert.Null(konto.OrtszugehoerigkeitStatus);
        Assert.Null(konto.GesperrtAm);
        Assert.Null(konto.Sperrgrund);
        Assert.Null(konto.ZuletztAngemeldetAm);

        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM sitzung WHERE konto_id = @KontoId;", new { KontoId = kontoId }));
        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_bestaetigung WHERE konto_id = @KontoId;", new { KontoId = kontoId }));
        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_rolle WHERE konto_id = @KontoId;", new { KontoId = kontoId }));
        Assert.Equal(0, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM konto_extern WHERE konto_id = @KontoId;", new { KontoId = kontoId }));

        // Rolle bleibt als Stammdaten erhalten.
        Assert.Equal(1, await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM rolle WHERE rolle_id = @RolleId;", new { RolleId = rolleId }));

        Assert.Null(await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-2")));
    }

    [Fact]
    public async Task GezieltesAbmeldenLaesstAndereSitzungenGueltig()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var (kontoId, _) = await RegistriereAsync(ablaeufe, naht, ortId);

        var s1 = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-1"));
        var s2 = await ablaeufe.AnmeldenAsync(
            new AnmeldungAuftrag("anna@example.de", GueltigesPasswort, "geraet-2"));
        Assert.NotNull(s1);
        Assert.NotNull(s2);

        // Gegenbeispiel 3: eine Sitzung widerrufen, andere bleibt gueltig.
        Assert.True(await ablaeufe.AbmeldenAsync(s1!.SitzungId));

        var sitzungen = new SitzungRepository(Db());
        var geladen1 = await sitzungen.LadenNachSchluesselAsync(s1.Sitzungsschluessel);
        var geladen2 = await sitzungen.LadenNachSchluesselAsync(s2!.Sitzungsschluessel);
        Assert.NotNull(geladen1);
        Assert.NotNull(geladen2);
        Assert.NotNull(geladen1!.WiderrufenAm);
        Assert.Equal(KontoRegeln.WiderrufAbgemeldet, geladen1.WiderrufenGrund);
        Assert.Null(geladen2!.WiderrufenAm);
        Assert.True(SitzungRegeln.IstGueltig(geladen2.GueltigBis, geladen2.WiderrufenAm, DateTimeOffset.UtcNow));

        // Alle Sitzungen abmelden widerruft nur die noch offene.
        Assert.Equal(1, await ablaeufe.AlleAbmeldenAsync(kontoId));
        var nachher2 = await sitzungen.LadenNachSchluesselAsync(s2.Sitzungsschluessel);
        Assert.NotNull(nachher2);
        Assert.NotNull(nachher2!.WiderrufenAm);
    }

    [Fact]
    public async Task KeineZusammenfuehrungUeberGleicheEmail()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);

        var ortId = await OrtAnlegenAsync();
        var konten = new KontoRepository(Db());
        var wirtId = await konten.AnlegenAsync(new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartWirt,
            Email = "gleich@example.de",
            Anzeigename = "Wirt",
            SicherheitsStempel = "stempel-wirt",
            OrtId = ortId,
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = DateTimeOffset.UtcNow
        });

        var naht = new TestVersandNaht();
        var ablaeufe = Ablaeufe(naht);
        var ergebnis = await ablaeufe.RegistrierungAbschliessenAsync(
            new RegistrierungAuftrag("gleich@example.de", GueltigesPasswort, "Lokal", ortId));

        // Gegenbeispiel 8: gleiche E-Mail fuehrt nicht zur Zusammenfuehrung.
        Assert.NotEqual(wirtId, ergebnis.KontoId);
        Assert.NotNull(await konten.LadenAsync(wirtId));
        Assert.NotNull(await konten.LadenAsync(ergebnis.KontoId));
    }
}
