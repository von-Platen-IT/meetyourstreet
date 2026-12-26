using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Data;
using ItKuemmerer.MeetYourStreet.Web;

var builder = WebApplication.CreateBuilder(args);

// A5/ZM8: Ohne Heimatadresse verweigert der Dienst den Start.
Heimatadresse.Pruefe(builder.Configuration["MeetYourStreet:Heimatadresse"]);

builder.Services.AddMysData(builder.Configuration);
builder.Services.AddMysWeb(builder.Configuration);

var app = builder.Build();

app.UseRateLimiter();
MysOberflaeche.Verdrahte(app);
app.MapMysApi();

app.Run();

public partial class Program { }
