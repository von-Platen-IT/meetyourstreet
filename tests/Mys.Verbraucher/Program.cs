using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;

var builder = WebApplication.CreateBuilder(args);

// E-MYS-104: Der Wirt ist eigenstaendig und bezieht mys als Paket.
// Wirt:MysAktiv=false ist die Gegenprobe "ohne verdrahtetes mys".
var mysAktiv = builder.Configuration.GetValue("Wirt:MysAktiv", true);
var pfadbasis = builder.Configuration["MeetYourStreet:Pfadbasis"];
var mysEingebaut = mysAktiv && IstGueltigePfadbasis(pfadbasis);

if (mysEingebaut)
{
    builder.Services.AddMysData(builder.Configuration);
    builder.Services.AddMysWeb(builder.Configuration);
}

var app = builder.Build();

// Eigene Wurzelinhalte des Wirts: / und /sw.js gehoeren dem Wirt, nicht mys.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/wirt/info", () => Results.Json(new
{
    wirt = "Verbraucherwirt",
    mys_eingebaut = mysEingebaut
}));

if (mysEingebaut)
{
    // mys belegt nur den freigegebenen Unterpfad, nie die Wurzel (README § 3.9).
    app.UsePathBase(pfadbasis!);

    // Der Wirt schuetzt seine Wurzel: ausserhalb von /verein/mys und ausserhalb
    // der eigenen Wirtspfade wird nichts von mys ausgeliefert oder beantwortet.
    app.Use(async (context, next) =>
    {
        if (context.Request.PathBase.HasValue
            || context.Request.Path.StartsWithSegments("/wirt"))
        {
            await next();
            return;
        }
        context.Response.StatusCode = StatusCodes.Status404NotFound;
    });

    app.UseRateLimiter();
    MysOberflaeche.Verdrahte(app);
    app.MapMysApi();
}

app.Run();

static bool IstGueltigePfadbasis(string? pfad)
{
    if (string.IsNullOrWhiteSpace(pfad))
    {
        return false;
    }
    if (!pfad.StartsWith('/'))
    {
        return false;
    }
    if (pfad == "/")
    {
        return false;
    }
    if (pfad.Contains("//"))
    {
        return false;
    }
    if (pfad.Contains("://"))
    {
        return false;
    }
    return true;
}

public partial class Program { }
