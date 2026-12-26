using System.Globalization;

namespace ItKuemmerer.MeetYourStreet.Core;

public static class Rasterzelle
{
    public const int Zellbits = 12;

    public static string Berechne(double lat, double lon)
    {
        return Zelle(lat, lon).ToString(CultureInfo.InvariantCulture);
    }

    public static int Zelle(double lat, double lon)
    {
        var lat16 = Math.Clamp((int)Math.Round((lat + 90.0) / 180.0 * 65535.0, MidpointRounding.AwayFromZero), 0, 65535);
        var lon16 = Math.Clamp((int)Math.Round((lon + 180.0) / 360.0 * 65535.0, MidpointRounding.AwayFromZero), 0, 65535);
        return ((lat16 >> 4) << Zellbits) | (lon16 >> 4);
    }
}
