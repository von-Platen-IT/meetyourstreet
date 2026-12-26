namespace ItKuemmerer.MeetYourStreet.Core;

public static class Entfernung
{
    private const double ErdradiusMeter = 6371000.0;

    public static int InMetern(double lat1, double lon1, double lat2, double lon2)
    {
        var phi1 = GradInBogenmass(lat1);
        var phi2 = GradInBogenmass(lat2);
        var deltaPhi = GradInBogenmass(lat2 - lat1);
        var deltaLambda = GradInBogenmass(lon2 - lon1);
        var a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2)
              + Math.Cos(phi1) * Math.Cos(phi2) * Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return (int)Math.Round(ErdradiusMeter * c);
    }

    private static double GradInBogenmass(double grad) => grad * Math.PI / 180.0;
}
