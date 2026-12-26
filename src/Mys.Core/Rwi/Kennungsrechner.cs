using ItKuemmerer.Rwi.Core.Ableitung;
using ItKuemmerer.Rwi.Core.Url;

namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>
/// Rechnet die RWI-Kennung einer Adresse über das RWI-Paket vor (ZM1, E-MYS-10).
/// Keine eigene UUIDv5-Umsetzung: mys ruft ausdrücklich <c>ItKuemmerer.Rwi.Core</c>.
/// </summary>
public static class Kennungsrechner
{
    /// <summary>
    /// Kanonisiert die Adresse und berechnet daraus die Kennung.
    /// </summary>
    /// <returns><c>true</c> bei brauchbarer Adresse; sonst <c>false</c> und <c>kennung</c> = <see cref="Guid.Empty"/>.</returns>
    public static bool Versuche(string url, out Guid kennung)
    {
        try
        {
            var kanonisch = Kanonisierer.Kanonisieren(url);
            kennung = Kennung.Aus(kanonisch);
            return true;
        }
        catch (ArgumentException)
        {
            kennung = Guid.Empty;
            return false;
        }
    }
}
