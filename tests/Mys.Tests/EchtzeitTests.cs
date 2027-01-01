using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;
using ItKuemmerer.MeetYourStreet.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class EchtzeitTests
{
    private const string GueltigesPasswort = "Geheim123!456";
    private const string KontoBasis = "/api/mys/v1/konto";
    private const string Basis = "/api/mys/v1";
    private const string RealtimePfad = "/api/mys/v1/realtime";

    static EchtzeitTests()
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

    private sealed class RwiDoppel : IRwiZugriff
    {
        private readonly Func<RwiKarte, RwiKartenAnlage> _antwort;

        public RwiDoppel(Func<RwiKarte, RwiKartenAnlage> antwort)
        {
            _antwort = antwort;
        }

        public Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default)
            => Task.FromResult(new RwiAufloesung(RwiErgebnis.Ausfall, null));

        public Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default)
            => Task.FromResult(_antwort(karte));

        public Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default)
            => Task.FromResult(RwiWiderrufErgebnis.Ausfall);
    }

    private sealed class TestAnwendung : IAsyncDisposable
    {
        public WebApplicationFactory<Program> Factory { get; }
        public TestVersandNaht Naht { get; } = new();
        public RwiDoppel Rwi { get; }
        public HttpClient Client { get; }

        public TestAnwendung(string connectionString, Func<RwiKarte, RwiKartenAnlage>? rwiAntwort = null)
        {
            Rwi = new RwiDoppel(rwiAntwort
                ?? (_ => new RwiKartenAnlage(RwiKartenErgebnis.Neu, Guid.NewGuid())));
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
                    services.AddSingleton<IRwiZugriff>(Rwi);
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
        TestAnwendung app, Guid ortId, string email, string geraet = "geraet-1")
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

        await using (var connection = new NpgsqlConnection(ConnectionString()))
        {
            await connection.OpenAsync();
            await connection.ExecuteAsync(
                "UPDATE konto SET ortszugehoerigkeit_status = @Status WHERE konto_id = @Id;",
                new { Status = KontoRegeln.OrtszugehoerigkeitBestaetigt, Id = kontoId });
        }

        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = geraet });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        return (kontoId, cookie!);
    }

    private static async Task<Guid> GespraechAnlegenAsync(
        TestAnwendung app, Guid kontoA, string cookieA, Guid kontoB, string cookieB)
    {
        var anfrage = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen", cookieA, new { anKontoId = kontoB }));
        Assert.Equal(HttpStatusCode.Created, anfrage.StatusCode);
        var anfrageJson = await anfrage.Content.ReadAsStringAsync();
        using var anfrageDokument = JsonDocument.Parse(anfrageJson);
        var kontaktanfrageId = anfrageDokument.RootElement.GetProperty("kontaktanfrageId").GetGuid();

        var annehmen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/kontaktanfragen/{kontaktanfrageId}/annehmen", cookieB));
        Assert.Equal(HttpStatusCode.OK, annehmen.StatusCode);
        var annehmenJson = await annehmen.Content.ReadAsStringAsync();
        using var annehmenDokument = JsonDocument.Parse(annehmenJson);
        return annehmenDokument.RootElement.GetProperty("gespraechId").GetGuid();
    }

    private static async Task<HttpResponseMessage> SendeNachrichtAsync(
        TestAnwendung app, Guid gespraechId, string cookie, string text, string schluessel)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookie,
            new { text, idempotenz_schluessel = schluessel }));
    }

    private static HubConnection BaueVerbindung(TestAnwendung app, string? cookie)
    {
        var handler = app.Factory.Server.CreateHandler();
        var basis = app.Factory.Server.BaseAddress;
        var url = new Uri(basis, RealtimePfad.TrimStart('/'));

        return new HubConnectionBuilder()
            .WithUrl(url, options =>
            {
                options.HttpMessageHandlerFactory = _ => handler;
                options.Transports = HttpTransportType.LongPolling;
                if (cookie is not null)
                {
                    options.Headers.Add("Cookie", $"mys_sitzung={cookie}");
                }
            })
            .Build();
    }

    private static async Task<bool> WarteAufAblehnungAsync(HubConnection verbindung, int millis = 3000)
    {
        var geschlossen = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        verbindung.Closed += _ =>
        {
            geschlossen.TrySetResult(true);
            return Task.CompletedTask;
        };

        try
        {
            await verbindung.StartAsync();
        }
        catch
        {
            return true;
        }

        if (verbindung.State == HubConnectionState.Disconnected)
        {
            return true;
        }

        var fertig = await Task.WhenAny(geschlossen.Task, Task.Delay(millis));
        return fertig == geschlossen.Task || verbindung.State == HubConnectionState.Disconnected;
    }

    private sealed class HinweisSammler
    {
        public List<JsonElement> Hinweise { get; } = new();
        public TaskCompletionSource<bool> ErsterHinweis { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Registriere(HubConnection verbindung)
        {
            verbindung.On<JsonElement>("Changed", element =>
            {
                lock (Hinweise)
                {
                    Hinweise.Add(element.Clone());
                }

                ErsterHinweis.TrySetResult(true);
            });
        }

        public async Task<bool> WarteAufHinweisAsync(int millis = 3000)
        {
            var fertig = await Task.WhenAny(ErsterHinweis.Task, Task.Delay(millis));
            return fertig == ErsterHinweis.Task;
        }

        public async Task<bool> WarteAufAnzahlAsync(int erwartet, int millis = 3000)
        {
            var ende = DateTimeOffset.UtcNow.AddMilliseconds(millis);
            while (DateTimeOffset.UtcNow < ende)
            {
                if (Anzahl >= erwartet)
                {
                    return true;
                }

                await Task.Delay(25);
            }

            return Anzahl >= erwartet;
        }

        public int Anzahl
        {
            get
            {
                lock (Hinweise)
                {
                    return Hinweise.Count;
                }
            }
        }
    }

    [Fact]
    public async Task PrivaterHinweisErreichtNurDenEmpfaenger()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoA, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "geraet-a");
        var (kontoB, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "bert@example.de", "geraet-b");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ortId, "carla@example.de", "geraet-c");

        var gespraechId = await GespraechAnlegenAsync(app, kontoA, cookieA, kontoB, cookieB);

        // Verbindungen: B (Empfaenger), C (unbeteiligt), Gast (ohne Sitzung).
        var sammlerB = new HinweisSammler();
        var verbindungB = BaueVerbindung(app, cookieB);
        sammlerB.Registriere(verbindungB);
        await verbindungB.StartAsync();

        var sammlerC = new HinweisSammler();
        var verbindungC = BaueVerbindung(app, cookieC);
        sammlerC.Registriere(verbindungC);
        await verbindungC.StartAsync();

        // Gegenbeispiel: Verbindungsversuch ohne gueltige Sitzung wird abgelehnt.
        var verbindungGast = BaueVerbindung(app, null);
        Assert.True(await WarteAufAblehnungAsync(verbindungGast));

        // Beispiel: A sendet B eine Nachricht -> B erhaelt genau einen inbox-Hinweis.
        var senden = await SendeNachrichtAsync(app, gespraechId, cookieA, "Hallo Bert", "schluessel-1");
        Assert.Equal(HttpStatusCode.Created, senden.StatusCode);

        Assert.True(await sammlerB.WarteAufHinweisAsync());
        Assert.Equal(1, sammlerB.Anzahl);
        var hinweis = sammlerB.Hinweise[0];
        Assert.Equal(JsonValueKind.Object, hinweis.ValueKind);
        var eigenschaften = hinweis.EnumerateObject().ToList();
        Assert.Single(eigenschaften);
        Assert.Equal("bereich", eigenschaften[0].Name);
        Assert.Equal("inbox", eigenschaften[0].Value.GetString());

        // C und der Gast erhalten keinen Hinweis.
        await Task.Delay(300);
        Assert.Equal(0, sammlerC.Anzahl);

        // Gegenbeispiel: idempotente Wiederholung -> kein zweiter Hinweis.
        var wiederholung = await SendeNachrichtAsync(app, gespraechId, cookieA, "Hallo Bert", "schluessel-1");
        Assert.Equal(HttpStatusCode.Created, wiederholung.StatusCode);
        await Task.Delay(300);
        Assert.Equal(1, sammlerB.Anzahl);

        // Gegenbeispiel: Speicherung scheitert (Idempotenz-Konflikt) -> kein Hinweis.
        var konflikt = await SendeNachrichtAsync(app, gespraechId, cookieA, "Anderer Text", "schluessel-1");
        Assert.Equal(HttpStatusCode.Conflict, konflikt.StatusCode);
        await Task.Delay(300);
        Assert.Equal(1, sammlerB.Anzahl);

        // Gegenbeispiel: Speicherung scheitert (leerer Text) -> kein Hinweis.
        var leer = await SendeNachrichtAsync(app, gespraechId, cookieA, "   ", "schluessel-2");
        Assert.Equal(HttpStatusCode.BadRequest, leer.StatusCode);
        await Task.Delay(300);
        Assert.Equal(1, sammlerB.Anzahl);

        // Gegenbeispiel: keine Lesebestaetigung -> B liest ueber REST, kein weiterer Hinweis.
        var lesen = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/gespraeche/{gespraechId}/nachrichten", cookieB));
        Assert.Equal(HttpStatusCode.OK, lesen.StatusCode);
        await Task.Delay(300);
        Assert.Equal(1, sammlerB.Anzahl);

        await verbindungB.StopAsync();
        await verbindungC.StopAsync();
        await verbindungB.DisposeAsync();
        await verbindungC.DisposeAsync();
        await verbindungGast.DisposeAsync();
    }

    [Fact]
    public async Task RechtewechselBeendetDieZustellung()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (kontoA, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "geraet-a");
        var (kontoB, cookieB1) = await RegistriereUndMeldeAnAsync(app, ortId, "bert@example.de", "geraet-b1");
        var cookieB2 = await MeldeAnAsync(app, "bert@example.de", "geraet-b2");

        var gespraechId = await GespraechAnlegenAsync(app, kontoA, cookieA, kontoB, cookieB1);

        // Zwei Verbindungen desselben Kontos B (zwei Geraete).
        var sammlerB1 = new HinweisSammler();
        var verbindungB1 = BaueVerbindung(app, cookieB1);
        sammlerB1.Registriere(verbindungB1);
        await verbindungB1.StartAsync();

        var sammlerB2 = new HinweisSammler();
        var verbindungB2 = BaueVerbindung(app, cookieB2);
        sammlerB2.Registriere(verbindungB2);
        await verbindungB2.StartAsync();

        // B meldet sich auf Geraet 1 ab (Sitzung B1 widerrufen).
        var abmeldung = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{KontoBasis}/abmeldung", cookieB1));
        Assert.Equal(HttpStatusCode.NoContent, abmeldung.StatusCode);

        // A sendet eine Nachricht -> B1 erhaelt keinen Hinweis, B2 (weiter gueltig) schon.
        var senden = await SendeNachrichtAsync(app, gespraechId, cookieA, "Hallo Bert", "schluessel-1");
        Assert.Equal(HttpStatusCode.Created, senden.StatusCode);

        Assert.True(await sammlerB2.WarteAufHinweisAsync());
        Assert.Equal(1, sammlerB2.Anzahl);
        await Task.Delay(300);
        Assert.Equal(0, sammlerB1.Anzahl);

        // Gegenbeispiel: Verbindungsende allein entzieht keine Rechte.
        // B2 trennt die Verbindung und verbindet sich mit derselben gueltigen Sitzung neu.
        await verbindungB2.StopAsync();
        await verbindungB2.DisposeAsync();

        var sammlerB2Neu = new HinweisSammler();
        var verbindungB2Neu = BaueVerbindung(app, cookieB2);
        sammlerB2Neu.Registriere(verbindungB2Neu);
        await verbindungB2Neu.StartAsync();

        var senden2 = await SendeNachrichtAsync(app, gespraechId, cookieA, "Zweite Nachricht", "schluessel-2");
        Assert.Equal(HttpStatusCode.Created, senden2.StatusCode);
        Assert.True(await sammlerB2Neu.WarteAufHinweisAsync());
        Assert.Equal(1, sammlerB2Neu.Anzahl);

        await verbindungB1.StopAsync();
        await verbindungB1.DisposeAsync();
        await verbindungB2Neu.StopAsync();
        await verbindungB2Neu.DisposeAsync();
    }

    private static async Task<string> MeldeAnAsync(TestAnwendung app, string email, string geraet)
    {
        var anmeldung = await app.Client.PostAsJsonAsync($"{KontoBasis}/anmeldung",
            new { email, passwort = GueltigesPasswort, geraeteKennung = geraet });
        Assert.Equal(HttpStatusCode.OK, anmeldung.StatusCode);
        var cookie = LeseSitzungCookie(anmeldung);
        Assert.NotNull(cookie);
        Assert.False(string.IsNullOrEmpty(cookie));
        return cookie!;
    }

    private static async Task<HttpResponseMessage> AushangAnlegenAsync(
        TestAnwendung app, string? cookie, string? text, string? art, string? schluessel)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/beitraege", cookie,
            new { text, art, idempotenz_schluessel = schluessel }));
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

    private static async Task<Guid> InitiativeGruendenAsync(
        TestAnwendung app, string cookie, Guid beitragId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen", cookie,
            new { ursprung_beitrag_id = beitragId }));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("initiativeId").GetGuid();
    }

    private static async Task BeitretenAsync(TestAnwendung app, string cookie, Guid initiativeId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/mitglieder", cookie));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
    }

    private static object VorschlaegeBody()
    {
        var liste = new List<object>();
        for (var i = 0; i < 2; i++)
        {
            var beginn = new DateTimeOffset(2026, 7, 1 + i, 16, 0, 0, TimeSpan.Zero);
            liste.Add(new
            {
                beginn_am = beginn,
                ende_am = beginn.AddHours(2),
                zeitzone = "Europe/Berlin"
            });
        }

        return new { vorschlaege = liste };
    }

    private static async Task<Guid> VorschlaegeAnlegenAsync(
        TestAnwendung app, string cookie, Guid initiativeId, object body)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/initiativen/{initiativeId}/terminwahl/vorschlaege", cookie, body));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("terminwahl_id").GetGuid();
    }

    private static async Task<JsonElement> WahlLesenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Get, $"{Basis}/terminwahl/{terminwahlId}", cookie));
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> StimmeAsync(
        TestAnwendung app, string cookie, Guid terminwahlId, Guid vorschlagId, string? stimme)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Put, $"{Basis}/terminwahl/{terminwahlId}/stimmen/{vorschlagId}", cookie,
            new { stimme }));
    }

    private static async Task<HttpResponseMessage> BestaetigenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId, Guid vorschlagId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/bestaetigen", cookie,
            new { gewaehlter_vorschlag_id = vorschlagId }));
    }

    private static async Task<HttpResponseMessage> FreigebenAsync(
        TestAnwendung app, string cookie, Guid terminwahlId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/terminwahl/{terminwahlId}/freigeben", cookie,
            new
            {
                vorschau_bestaetigt_am = DateTimeOffset.UtcNow,
                titel = "Sommerfest",
                beschreibung = "Ein Termin aus der Terminwahl."
            }));
    }

    private static object TerminBody(string? idempotenzSchluessel = null)
    {
        var start = new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero);
        return new
        {
            titel = "Sommerfest",
            beschreibung = "Ein Termin im Ortskalender.",
            beginn_am = start,
            ende_am = start.AddHours(4),
            zeitzone = "Europe/Berlin",
            ganztaegig = false,
            kostenlos = true,
            veranstalter = "Heimatverein",
            sichtbarkeit = "oeffentlich",
            idempotenz_schluessel = idempotenzSchluessel ?? Guid.NewGuid().ToString()
        };
    }

    private static async Task<Guid> TerminAnlegenAsync(TestAnwendung app, string cookie, object body)
    {
        var antwort = await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine", cookie, body));
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var json = await antwort.Content.ReadAsStringAsync();
        using var dokument = JsonDocument.Parse(json);
        return dokument.RootElement.GetProperty("termin_id").GetGuid();
    }

    private static async Task<HttpResponseMessage> TerminAbsagenAsync(
        TestAnwendung app, string cookie, Guid terminId)
    {
        return await app.Client.SendAsync(MitCookie(
            HttpMethod.Post, $"{Basis}/termine/{terminId}/absagen", cookie,
            new { absage_grund = "Veranstalter krank" }));
    }

    private static void PruefeEinzelnenBereich(HinweisSammler sammler, string bereich)
    {
        Assert.Equal(1, sammler.Anzahl);
        var hinweis = sammler.Hinweise[0];
        Assert.Equal(JsonValueKind.Object, hinweis.ValueKind);
        var eigenschaften = hinweis.EnumerateObject().ToList();
        Assert.Single(eigenschaften);
        Assert.Equal("bereich", eigenschaften[0].Name);
        Assert.Equal(bereich, eigenschaften[0].Value.GetString());
    }

    [Fact]
    public async Task OrtsbeitragMeldetBoardNurImEigenenOrt()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ort1 = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ort2 = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ort1, "anna@example.de", "geraet-a");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ort1, "bert@example.de", "geraet-b");
        var (_, cookieC) = await RegistriereUndMeldeAnAsync(app, ort2, "carla@example.de", "geraet-c");

        var sammlerB = new HinweisSammler();
        var verbindungB = BaueVerbindung(app, cookieB);
        sammlerB.Registriere(verbindungB);
        await verbindungB.StartAsync();

        var sammlerC = new HinweisSammler();
        var verbindungC = BaueVerbindung(app, cookieC);
        sammlerC.Registriere(verbindungC);
        await verbindungC.StartAsync();

        // Beispiel: A veroeffentlicht einen Beitrag in Ort 1 -> B erhaelt genau einen board-Hinweis.
        var erste = await AushangAnlegenAsync(
            app, cookieA, "Ein gueltiger Aushang fuer den Ort.", "Nachricht", "schluessel-1");
        Assert.Equal(HttpStatusCode.Created, erste.StatusCode);

        Assert.True(await sammlerB.WarteAufHinweisAsync());
        PruefeEinzelnenBereich(sammlerB, "board");

        // C in Ort 2 erhaelt nichts.
        await Task.Delay(300);
        Assert.Equal(0, sammlerC.Anzahl);

        // Gegenbeispiel: idempotente Wiederholung -> 200, kein zweiter Hinweis.
        var wiederholung = await AushangAnlegenAsync(
            app, cookieA, "Ein gueltiger Aushang fuer den Ort.", "Nachricht", "schluessel-1");
        Assert.Equal(HttpStatusCode.OK, wiederholung.StatusCode);
        await Task.Delay(300);
        Assert.Equal(1, sammlerB.Anzahl);

        await verbindungB.StopAsync();
        await verbindungC.StopAsync();
        await verbindungB.DisposeAsync();
        await verbindungC.DisposeAsync();
    }

    [Fact]
    public async Task NichtVeroeffentlichterBeitragMeldetKeinBoard()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString(),
            _ => new RwiKartenAnlage(RwiKartenErgebnis.Ausfall, null));
        var (_, cookieA) = await RegistriereUndMeldeAnAsync(app, ortId, "anna@example.de", "geraet-a");
        var (_, cookieB) = await RegistriereUndMeldeAnAsync(app, ortId, "bert@example.de", "geraet-b");

        var sammlerB = new HinweisSammler();
        var verbindungB = BaueVerbindung(app, cookieB);
        sammlerB.Registriere(verbindungB);
        await verbindungB.StartAsync();

        // Gegenfall zu E29: RWI nicht erreichbar -> 503, Zustand unveroeffentlicht, kein Hinweis.
        var antwort = await AushangAnlegenAsync(
            app, cookieA, "Ein gueltiger Aushang fuer den Ort.", "Nachricht", "schluessel-1");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, antwort.StatusCode);

        await Task.Delay(300);
        Assert.Equal(0, sammlerB.Anzahl);

        await verbindungB.StopAsync();
        await verbindungB.DisposeAsync();
    }

    [Fact]
    public async Task TerminfreigabeMeldetCalendar()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ort1 = await OrtAnlegenAsync("2813786", "Wassenberg");
        var ort2 = await OrtAnlegenAsync("2813787", "Heinsberg");

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ort1, "leitung@example.de", "geraet-l");
        var (_, cookieMitglied) = await RegistriereUndMeldeAnAsync(app, ort1, "mitglied@example.de", "geraet-m");
        var (_, cookieFremd) = await RegistriereUndMeldeAnAsync(app, ort2, "fremd@example.de", "geraet-f");

        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ort1, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied, initiativeId);

        var terminwahlId = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId, VorschlaegeBody());
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var vorschlagId = wahl.GetProperty("vorschlaege").EnumerateArray()
            .First().GetProperty("vorschlag_id").GetGuid();
        var bestaetigt = await BestaetigenAsync(app, cookieLeitung, terminwahlId, vorschlagId);
        Assert.Equal(HttpStatusCode.OK, bestaetigt.StatusCode);

        var sammlerOrt1 = new HinweisSammler();
        var verbindungOrt1 = BaueVerbindung(app, cookieLeitung);
        sammlerOrt1.Registriere(verbindungOrt1);
        await verbindungOrt1.StartAsync();

        var sammlerOrt2 = new HinweisSammler();
        var verbindungOrt2 = BaueVerbindung(app, cookieFremd);
        sammlerOrt2.Registriere(verbindungOrt2);
        await verbindungOrt2.StartAsync();

        // Beispiel: Freigabe -> genau ein calendar-Hinweis im Ort 1.
        var freigabe = await FreigebenAsync(app, cookieLeitung, terminwahlId);
        Assert.Equal(HttpStatusCode.Created, freigabe.StatusCode);
        Assert.True(await sammlerOrt1.WarteAufHinweisAsync());
        PruefeEinzelnenBereich(sammlerOrt1, "calendar");

        // Gegenbeispiel: Ort 2 erhaelt nichts.
        await Task.Delay(300);
        Assert.Equal(0, sammlerOrt2.Anzahl);

        // Termin anlegen -> weiterer calendar-Hinweis im Ort 1.
        var terminId = await TerminAnlegenAsync(app, cookieLeitung, TerminBody());
        Assert.True(await sammlerOrt1.WarteAufAnzahlAsync(2));
        Assert.Equal(2, sammlerOrt1.Anzahl);

        // Termin absagen -> weiterer calendar-Hinweis im Ort 1.
        var absage = await TerminAbsagenAsync(app, cookieLeitung, terminId);
        Assert.Equal(HttpStatusCode.OK, absage.StatusCode);
        Assert.True(await sammlerOrt1.WarteAufAnzahlAsync(3));
        Assert.Equal(3, sammlerOrt1.Anzahl);

        await Task.Delay(300);
        Assert.Equal(0, sammlerOrt2.Anzahl);

        await verbindungOrt1.StopAsync();
        await verbindungOrt2.StopAsync();
        await verbindungOrt1.DisposeAsync();
        await verbindungOrt2.DisposeAsync();
    }

    [Fact]
    public async Task StimmeMeldetPollNurAnMitglieder()
    {
        await using var connection = new NpgsqlConnection(ConnectionString());
        await connection.OpenAsync();
        await SchemaAnwendenAsync(connection);
        var ortId = await OrtAnlegenAsync();

        await using var app = new TestAnwendung(ConnectionString());
        var (leitung, cookieLeitung) = await RegistriereUndMeldeAnAsync(app, ortId, "leitung@example.de", "geraet-l");
        var (_, cookieMitglied1) = await RegistriereUndMeldeAnAsync(app, ortId, "m1@example.de", "geraet-m1");
        var (_, cookieMitglied2) = await RegistriereUndMeldeAnAsync(app, ortId, "m2@example.de", "geraet-m2");
        var (_, cookieFremd) = await RegistriereUndMeldeAnAsync(app, ortId, "fremd@example.de", "geraet-f");

        var beitrag = await VeroeffentlichtenBeitragAnlegenAsync(ortId, leitung);
        var initiativeId = await InitiativeGruendenAsync(app, cookieLeitung, beitrag);
        await BeitretenAsync(app, cookieMitglied1, initiativeId);
        await BeitretenAsync(app, cookieMitglied2, initiativeId);

        var terminwahlId = await VorschlaegeAnlegenAsync(app, cookieLeitung, initiativeId, VorschlaegeBody());
        var wahl = await WahlLesenAsync(app, cookieLeitung, terminwahlId);
        var vorschlagId = wahl.GetProperty("vorschlaege").EnumerateArray()
            .First().GetProperty("vorschlag_id").GetGuid();

        var sammlerMitglied2 = new HinweisSammler();
        var verbindungMitglied2 = BaueVerbindung(app, cookieMitglied2);
        sammlerMitglied2.Registriere(verbindungMitglied2);
        await verbindungMitglied2.StartAsync();

        var sammlerFremd = new HinweisSammler();
        var verbindungFremd = BaueVerbindung(app, cookieFremd);
        sammlerFremd.Registriere(verbindungFremd);
        await verbindungFremd.StartAsync();

        // Beispiel: Mitglied 1 stimmt ab -> Mitglied 2 erhaelt genau einen poll-Hinweis.
        var stimme = await StimmeAsync(app, cookieMitglied1, terminwahlId, vorschlagId, "ja");
        Assert.Equal(HttpStatusCode.OK, stimme.StatusCode);
        Assert.True(await sammlerMitglied2.WarteAufHinweisAsync());
        PruefeEinzelnenBereich(sammlerMitglied2, "poll");

        // Gegenbeispiel: angemeldetes Konto desselben Ortes ohne Mitgliedschaft erhaelt nichts.
        await Task.Delay(300);
        Assert.Equal(0, sammlerFremd.Anzahl);

        await verbindungMitglied2.StopAsync();
        await verbindungFremd.StopAsync();
        await verbindungMitglied2.DisposeAsync();
        await verbindungFremd.DisposeAsync();
    }
}
