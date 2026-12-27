using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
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
            "DROP TABLE IF EXISTS terminwahl_stimme, terminwahl_vorschlag, termin_freigabe, terminwahl, termin, anlege_schutz, moderationsentscheidung, meldung, sperre, nachricht, gespraech_teilnehmer, gespraech, initiative_mitglied, initiative, kontaktanfrage, hilfegesuch, zusage, thema, beitrag, konto_extern, konto_rolle, rolle, sitzung, konto_bestaetigung, konto, ort_quelle, ort_nachbar, ort_plz, ort CASCADE;");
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
}
