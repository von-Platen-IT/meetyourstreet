using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace ItKuemmerer.MeetYourStreet.Web;

/// <summary>
/// Liefert die statischen Oberflaechen-Dateien aus wwwroot der Bibliothek unter dem
/// Wurzelpfad aus (E-MYS-58, V2, V5). Kein Serverzustand, keine Razor-Seiten;
/// Mys.Api verdrahtet nur.
/// </summary>
public static class MysOberflaeche
{
    private const string InhaltsPraefix = "_content/ItKuemmerer.MeetYourStreet.Web";

    public static void Verdrahte(WebApplication app, string? pfadbasis = null)
    {
        // Die statischen Webinhalte der Bibliothek liegen im Static-Web-Assets-Manifest
        // unter _content/<Assembly>. Fuer die Oberflaeche werden sie am Wurzelpfad
        // angeboten, damit /, /app.css, /app.js und /lib/... erreichbar sind.
        StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
        var provider = new UnterpfadFileProvider(app.Environment.WebRootFileProvider, InhaltsPraefix);

        if (string.IsNullOrWhiteSpace(pfadbasis))
        {
            HaengeOberflaecheEin(app, provider);
            return;
        }

        // Mit Pfadbasis liefert mys nur unter dem freigegebenen Unterpfad aus;
        // die Wurzel und fremde Pfade des Wirts bleiben unberuehrt (README § 3.9).
        app.UseWhen(
            context => string.Equals(context.Request.PathBase.Value, pfadbasis, StringComparison.OrdinalIgnoreCase),
            branch => HaengeOberflaecheEin(branch, provider));
    }

    private static void HaengeOberflaecheEin(IApplicationBuilder app, IFileProvider provider)
    {
        // Antwortkompression (Brotli/Gzip) fuer die statisch ausgelieferten Dateien
        // (NFA-03, E-MYS-109). Rahmenwerk-Mittel, keine fremde Adresse.
        app.UseResponseCompression();

        // "/" liefert index.html ausdruecklich aus, statt sich auf die
        // Verzeichnisauflistung des Wirts-WebRootFileProviders zu verlassen.
        // "/thema/<tag>" liefert die Seite thema.html aus (A15, MYS-13-03).
        app.Use(async (context, next) =>
        {
            var pfad = context.Request.Path.Value;
            if (string.IsNullOrEmpty(pfad) || pfad == "/")
            {
                var index = provider.GetFileInfo("index.html");
                if (index.Exists)
                {
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(index);
                    return;
                }
            }

            if (HttpMethods.IsGet(context.Request.Method)
                && pfad is not null
                && pfad.StartsWith("/thema/", StringComparison.Ordinal)
                && pfad.Length > "/thema/".Length
                && pfad.IndexOf('/', "/thema/".Length) < 0)
            {
                var thema = provider.GetFileInfo("thema.html");
                if (thema.Exists)
                {
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(thema);
                    return;
                }
            }

            // "/person/<konto-kennung>" liefert die Seite person.html aus (A13, MYS-13-04).
            if (HttpMethods.IsGet(context.Request.Method)
                && pfad is not null
                && pfad.StartsWith("/person/", StringComparison.Ordinal)
                && pfad.Length > "/person/".Length
                && pfad.IndexOf('/', "/person/".Length) < 0)
            {
                var person = provider.GetFileInfo("person.html");
                if (person.Exists)
                {
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.SendFileAsync(person);
                    return;
                }
            }

            await next();
        });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = provider });
    }

    private sealed class UnterpfadFileProvider : IFileProvider
    {
        private readonly IFileProvider _inner;
        private readonly string _praefix;

        public UnterpfadFileProvider(IFileProvider inner, string praefix)
        {
            _inner = inner;
            _praefix = praefix.TrimEnd('/') + "/";
        }

        public IFileInfo GetFileInfo(string subpath) =>
            _inner.GetFileInfo(_praefix + subpath.TrimStart('/'));

        public IDirectoryContents GetDirectoryContents(string subpath) =>
            _inner.GetDirectoryContents(_praefix + subpath.TrimStart('/'));

        public IChangeToken Watch(string filter) =>
            _inner.Watch(_praefix + filter.TrimStart('/'));
    }
}
