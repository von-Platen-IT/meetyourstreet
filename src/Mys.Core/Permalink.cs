namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Bildet den Permalink eines Beitrags (E-MYS-11): Heimatadresse + "/b/" + beitrag_id.
/// Rein, ohne Datenbank und Netz; die Heimatadresse kommt ausschließlich aus der Konfiguration (A1).
/// </summary>
public static class Permalink
{
    public static string Bilde(string? heimatadresse, Guid beitragId)
    {
        var basis = Heimatadresse.Pruefe(heimatadresse);
        if (beitragId == Guid.Empty)
        {
            throw new ArgumentException("beitrag_id fehlt.", nameof(beitragId));
        }

        var wurzel = basis.ToString().TrimEnd('/');
        return $"{wurzel}/b/{beitragId:D}";
    }
}
