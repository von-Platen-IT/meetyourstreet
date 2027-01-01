using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class TerminwahlOberflaecheTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";

    static TerminwahlOberflaecheTests()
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

    private sealed class TestRwiZugriff : IRwiZugriff
    {
        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiAufloesung(RwiErgebnis.Gefunden, Guid.NewGuid()));
        }

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid()));
        }

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(RwiWiderrufErgebnis.Bestaetigt);
        }
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__Mys", connectionString);
            Environment.SetEnvironmentVariable("MeetYourStreet__Heimatadresse", "https://example.test");

            Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IVersandNaht>();
                    services.AddSingleton<IVersandNaht>(Naht);
                    services.RemoveAll<IRwiZugriff>();
                    services.AddSingleton<IRwiZugriff>(new TestRwiZugriff());
                });
            });

            Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                AllowAutoRedirect = false
            });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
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

    private static async Task<Guid> VeroeffentlichtenBeitragAnlegenAsync(Guid ortId, Guid kontoId)
    {
        var repository = new BeitragRepository(Db());
        return await repository.SichernAsync(new BeitragEintrag
        {
            VerfasserKontoId = kontoId,
            OrtId = ortId,
            Art = "Nachricht",
            Text = "Ein Aushang fuer den Ort.",
            IdempotenzSchluessel = Guid.NewGuid().ToString(),
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            VeroeffentlichtAm = DateTimeOffset.UtcNow
        });
    }

    private static string? LeseSitzungCookie(HttpResponseMessage antwort)
    {
        if (!antwort.Headers.TryGetValues("Set-Cookie", out var werte))
        {
            return null;
        }

        foreach (var wert in werte)
        {
            if (wert.StartsWith("mys_sitzung=", StringComparison.Ordinal))
            {
                var ende = wert.IndexOf(';');
                var paar = ende >= 0 ? wert[..ende] : wert;
                return paar["mys_sitzung=".Length..];
            }
        }

        return null;
    }

    private static HttpRequestMessage MitCookie(HttpMethod methode, string pfad, string? cookie, object? body = null)
    {
        var request = new HttpRequestMessage(methode, pfad);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"mys_sitzung={cookie}");
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static async Task<(Guid KontoId, string Cookie)> RegistriereUndMeldeAnAsync(
        TestAnwendung app, Guid ortId, string email, bool bestaetigt = true)
    {
        var registrierung = await app.Client.PostAsJsonAsync($"{KontoBasis}/registrierung",
            new { email, passwort = GueltigesPasswort, anzeigename = "Anna", ortId });
        Assert.Equal(HttpStatusCode.Created, registrierung.StatusCode);
        var json = await registrierung.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        var kontoId = dokument.RootElement.GetProperty("kontoId").GetGuid();

        var token = app.Naht.Auftraege.Last().Token;
        var bestaetigung = await app.Client.PostAsJsonAsync($"{KontoBasis}/bestaetigung", new { token });
        Assert.Equal(HttpStatusCode.NoContent, bestaetigung.StatusCode);

        if (bestaetigt)
        {
            await using var connection = new NpgsqlConnection(ConnectionString());
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
                new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });
        }

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = "geraet-1" });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        return (kontoId, cookie!);
    }

    private static async Task<Guid> InitiativeGruendenAsync(
        TestAnwendung app, string cookie, Guid beitragId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId }));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("initiativeId").GetGuid();
    }

    private static async Task BeitretenAsync(
        TestAnwendung app, string cookie, Guid initiativeId, HttpStatusCode erwartet = HttpStatusCode.Created)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
    }

    private static object VorschlaegeBody(int anzahl = 2)
    {
        var liste = new List<object>();
        for (var i = 0; i < anzahl; i++)
        {
            var beginn = new DateTimeOffset(2026, 7, 1 + i, 16, 0, 0, TimeSpan.Zero);
            liste.Add(new
            {
                beginn_am = beginn.ToString("O"),
                ende_am = beginn.AddHours(2).ToString("O"),
                zeitzone = "Europe/Berlin"
            });
        }

        return new { vorschlaege = liste };
    }

    private static async Task<Guid> VorschlaegeAnlegenAsync(
        TestAnwendung app, string? cookie, Guid initiativeId, object body,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/terminwahl/vorschlaege", cookie, body));
        Assert.Equal(erwartet, antwort.StatusCode);
        if (erwartet != HttpStatusCode.OK)
        {
            return Guid.Empty;
        }

        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("terminwahl_id").GetGuid();
    }

    private static async Task<JsonElement> WahlLesenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId,
        HttpStatusCode erwartet = HttpStatusCode.OK)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookie));
        Assert.Equal(erwartet, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> StimmeAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, Guid vorschlagId, string? stimme)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Put, $"{Basis}/terminwahl/{terminwahlId}/stimmen/{vorschlagId}", cookie,
            new { stimme }));
    }

    private static async Task<HttpResponseMessage> BestaetigenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, Guid? vorschlagId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/bestaetigen", cookie,
            new { gewaehlter_vorschlag_id = vorschlagId }));
    }

    private static async Task<HttpResponseMessage> FreigebenAsync(
        TestAnwendung app, string? cookie, Guid terminwahlId, object? body)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/freigeben", cookie, body));
    }

    private static async Task<JsonElement> InitiativeLesenAsync(
        TestAnwendung app, string? cookie, Guid initiativeId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/initiativen/{initiativeId}", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    [Fact]
    public async Task TerminwahlVorschlaegeUndStimmenUeberDieOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var (_, cookieGast) = await RegistriereUndMeldeAnAsync(app, ortId, "gast@example.de");

        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);

        // Beispiel: Leitung legt zwei Vorschlaege an (genau die Nutzlast der Seite).
        var terminwahlId = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(2), HttpStatusCode.OK);
        Assert.NotEqual(Guid.Empty, terminwahlId);

        // Mitglied liest die Wahl: zwei Vorschlaege.
        var wahl = await WahlLesenAsync(app, cookieMitglied, terminwahlId);
        var vorschlaege = wahl.GetProperty("vorschlaege").EnumerateArray().ToList();
        Assert.Equal(2, vorschlaege.Count);
        var vorschlagId = vorschlaege[0].GetProperty("vorschlag_id").GetGuid();

        // Erneut: dieselbe offene Wahl.
        var nochmal = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(2), HttpStatusCode.OK);
        Assert.Equal(terminwahlId, nochmal);

        // Mitglied stimmt ja, wechselt auf nein.
        var ja = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagId, "ja");
        Assert.Equal(HttpStatusCode.OK, ja.StatusCode);
        var nein = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagId, "nein");
        Assert.Equal(HttpStatusCode.OK, nein.StatusCode);

        // Gegenbeispiel: nur ein Vorschlag -> 400.
        await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(1), HttpStatusCode.BadRequest);

        // Gegenbeispiel: Nicht-Leitung legt Vorschlaege an -> 403.
        await VorschlaegeAnlegenAsync(
            app, cookieMitglied, initiativeId, VorschlaegeBody(2), HttpStatusCode.Forbidden);

        // Gegenbeispiel: ungueltige Stimme -> 400.
        var vielleicht = await StimmeAsync(app, cookieMitglied, terminwahlId, vorschlagId, "vielleicht");
        Assert.Equal(HttpStatusCode.BadRequest, vielleicht.StatusCode);

        // Gegenbeispiel: Gast (Nicht-Mitglied) liest die Wahl -> 403.
        await WahlLesenAsync(app, cookieGast, terminwahlId, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task TerminwahlBestaetigenUndFreigebenUeberDieOberflaeche()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");

        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);

        var terminwahlId = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(2), HttpStatusCode.OK);
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var vorschlagId = wahl.GetProperty("vorschlaege").EnumerateArray()
            .First().GetProperty("vorschlag_id").GetGuid();

        // Gegenbeispiel: Nicht-Leitung bestaetigt -> 403.
        var mitgliedBestaetigt = await BestaetigenAsync(app, cookieMitglied, terminwahlId, vorschlagId);
        Assert.Equal(HttpStatusCode.Forbidden, mitgliedBestaetigt.StatusCode);

        // Beispiel: Leitung bestaetigt -> 200, zustand = bestaetigt.
        var bestaetigt = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagId);
        Assert.Equal(HttpStatusCode.OK, bestaetigt.StatusCode);
        var bestaetigtJson = await bestaetigt.Content.ReadAsStringAsync();
        using (var dokument = JsonDocument.Parse(bestaetigtJson))
        {
            Assert.Equal("bestaetigt", dokument.RootElement.GetProperty("zustand").GetString());
            Assert.Equal(vorschlagId, dokument.RootElement.GetProperty("gewaehlter_vorschlag_id").GetGuid());
        }

        // Gegenbeispiel: freigeben ohne vorschau_bestaetigt_am -> 400.
        var ohneVorschau = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.BadRequest, ohneVorschau.StatusCode);

        // Beispiel: Leitung veroeffentlicht (genau die Nutzlast der Seite) -> 201 mit termin_id.
        var vorschau = DateTimeOffset.UtcNow.ToString("O");
        var erste = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);
        Guid terminId;
        using (var dokument = JsonDocument.Parse(await erste.Content.ReadAsStringAsync()))
        {
            terminId = dokument.RootElement.GetProperty("termin_id").GetGuid();
        }

        // Wiederholung -> 200 und derselbe termin_id.
        var zweite = await FreigebenAsync(app, cookieLeitung, terminwahlId,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.OK, zweite.StatusCode);
        using (var dokument = JsonDocument.Parse(await zweite.Content.ReadAsStringAsync()))
        {
            Assert.Equal(terminId, dokument.RootElement.GetProperty("termin_id").GetGuid());
        }

        // Gegenbeispiel: freigeben aus offen -> 409.
        var beitrag2 = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiative2 = await InitiativeGruendenAsync(app, cookieLeitung, beitrag2);
        var offeneWahl = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiative2, VorschlaegeBody(2), HttpStatusCode.OK);
        var offen = await FreigebenAsync(app, cookieLeitung, offeneWahl,
            new { vorschau_bestaetigt_am = vorschau, titel = "Sommerfest", beschreibung = "Offenes Treffen" });
        Assert.Equal(HttpStatusCode.Conflict, offen.StatusCode);

        // Gegenbeispiel: unbekannte Wahl -> 404.
        var unbekannt = await BestaetigenAsync(app, cookieLeitung, Guid.NewGuid(), vorschlagId);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task InitiativeLesenTraegtTerminwahlIdNurFuerMitglieder()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ortId, "mitglied@example.de");
        var (_, cookieGast) = await RegistriereUndMeldeAnAsync(app, ortId, "gast@example.de");

        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);

        var terminwahlId = await VorschlaegeAnlegenAsync(
            app, cookieLeitung, initiativeId, VorschlaegeBody(2), HttpStatusCode.OK);

        // Mitglied und Leitung erhalten terminwahl_id.
        var alsLeitung = await InitiativeLesenAsync(app, cookieLeitung, initiativeId);
        Assert.Equal(terminwahlId, alsLeitung.GetProperty("terminwahl_id").GetGuid());
        var alsMitglied = await InitiativeLesenAsync(app, cookieMitglied, initiativeId);
        Assert.Equal(terminwahlId, alsMitglied.GetProperty("terminwahl_id").GetGuid());

        // Gast/Nicht-Mitglied erhaelt null.
        var alsGast = await InitiativeLesenAsync(app, cookieGast, initiativeId);
        Assert.Equal(JsonValueKind.Null, alsGast.GetProperty("terminwahl_id").ValueKind);
        var ohneSitzung = await InitiativeLesenAsync(app, null, initiativeId);
        Assert.Equal(JsonValueKind.Null, ohneSitzung.GetProperty("terminwahl_id").ValueKind);

        // Uebrige Felder unveraendert.
        Assert.Equal("aktiv", alsMitglied.GetProperty("zustand").GetString());
        Assert.True(alsMitglied.GetProperty("mitglied").GetBoolean());
        Assert.False(alsMitglied.GetProperty("leitung").GetBoolean());
        Assert.True(alsLeitung.GetProperty("leitung").GetBoolean());

        // Nach verwerfen liefert die Initiative-Antwort wieder null.
        var verwerfen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/verwerfen", cookieLeitung));
        Assert.Equal(HttpStatusCode.OK, verwerfen.StatusCode);
        var nachVerwerfen = await InitiativeLesenAsync(app, cookieLeitung, initiativeId);
        Assert.Equal(JsonValueKind.Null, nachVerwerfen.GetProperty("terminwahl_id").ValueKind);
    }

    [Fact]
    public async Task TerminwahlOberflaecheZeigtSummenNurIntern()
    {
        await using var app = new TestAnwendung(ConnectionString());

        var html = await app.Client.GetStringAsync("/terminwahl.html");
        var js = await app.Client.GetStringAsync("/terminwahl.js");

        // Bausteine der Seite.
        Assert.Contains("Vorschläge", html);
        Assert.Contains("Ja", html);
        Assert.Contains("Nein", html);
        Assert.Contains("summen", js);
        Assert.Contains("vorschau_bestaetigt_am", js);
        Assert.Contains("vorschlaege", js);
        Assert.Contains("stimme", js);

        // Keine verbotenen Mittel.
        foreach (var inhalt in new[] { html, js })
        {
            Assert.DoesNotContain("localStorage", inhalt, StringComparison.Ordinal);
            Assert.DoesNotContain("innerHTML", inhalt, StringComparison.Ordinal);
            Assert.DoesNotContain("window.confirm", inhalt, StringComparison.Ordinal);
            Assert.DoesNotContain("http://", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https://", inhalt, StringComparison.OrdinalIgnoreCase);
        }

        // initiative.html traegt „Zur Terminwahl“ nur hinter mitglied/leitung.
        var initiativeHtml = await app.Client.GetStringAsync("/initiative.html");
        Assert.Contains("Zur Terminwahl", initiativeHtml);
        Assert.Contains("initiative.mitglied === true || initiative.leitung === true", initiativeHtml);

        // A3 und A11 nennen keine Summen.
        var beitragHtml = await app.Client.GetStringAsync("/beitrag.html");
        var termineHtml = await app.Client.GetStringAsync("/termine.html");
        foreach (var inhalt in new[] { beitragHtml, termineHtml })
        {
            Assert.DoesNotContain("summen", inhalt, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("vorschlag_id", inhalt, StringComparison.OrdinalIgnoreCase);
        }
    }
}
