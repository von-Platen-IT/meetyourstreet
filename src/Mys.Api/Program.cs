using ItKuemmerer.MeetYourStreet.Web;

var builder = WebApplication.CreateBuilder(args);

// A5/ZM8: Ohne Heimatadresse verweigert der Dienst den Start.
builder.Services.AddMeetYourStreet(builder.Configuration);

var app = builder.Build();

app.UseMeetYourStreet();
app.UseRateLimiter();
app.MapMeetYourStreet();

app.Run();

public partial class Program { }
