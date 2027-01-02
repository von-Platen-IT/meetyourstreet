using System.Globalization;

namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Systemeinstellung Nachbarschaftsradius (E-MYS-196, datastructure.md § 61).
/// Leer/fehlend ergibt die Vorgabe 8000 m; erlaubt ist eine ganze Zahl von 1000 bis 50000 m.
/// </summary>
public static class Nachbarschaftsradius
{
    public const int Vorgabe = 8000;
    public const int Minimum = 1000;
    public const int Maximum = 50000;

    public static int Pruefe(string? wert)
    {
        if (string.IsNullOrWhiteSpace(wert))
        {
            return Vorgabe;
        }

        if (!int.TryParse(wert.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var meter)
            || meter < Minimum
            || meter > Maximum)
        {
            throw new InvalidOperationException(
                $"MeetYourStreet:Nachbarschaft:RadiusM muss eine ganze Zahl zwischen {Minimum} und {Maximum} Metern sein (angegeben: \"{wert}\").");
        }

        return meter;
    }
}

/// <summary>Der geprüfte Nachbarschaftsradius als Singleton (E-MYS-196).</summary>
public sealed class NachbarschaftsradiusEinstellung
{
    public NachbarschaftsradiusEinstellung(int radiusM)
    {
        RadiusM = radiusM;
    }

    public int RadiusM { get; }
}
