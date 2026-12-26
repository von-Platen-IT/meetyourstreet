using Microsoft.AspNetCore.Builder;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Liefert die statischen Oberflaechen-Dateien aus wwwroot aus (E-MYS-58, V2, V5).
/// Kein Serverzustand, keine Razor-Seiten; Mys.Api verdrahtet nur.
/// </summary>
public static class MysOberflaeche
{
    public static void Verdrahte(WebApplication app)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();
    }
}
