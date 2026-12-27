using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;

var builder = WebApplication.CreateBuilder(args);

// A5/ZM8: Ohne Heimatadresse verweigert der Dienst den Start.
Heimatadresse.Pruefe(builder.Configuration["MeetYourStreet:Heimatadresse"]);

builder.Services.AddMysData(builder.Configuration);
builder.Services.AddMysWeb(builder.Configuration);

var app = builder.Build();

var pfadbasis = builder.Configuration["MeetYourStreet:Pfadbasis"];
if (IstGueltigePfadbasis(pfadbasis))
{
    app.UsePathBase(pfadbasis);
}

app.UseRateLimiter();
MysOberflaeche.Verdrahte(app);
app.MapMysApi();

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
