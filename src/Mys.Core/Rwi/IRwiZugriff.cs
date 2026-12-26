namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>Ergebnis einer Auflösung einer Adresse beim RWI.</summary>
public enum RwiErgebnis
{
    Gefunden,
    NichtGefunden,
    UnbrauchbareUrl,
    Ausfall
}

/// <summary>Antwort der Zugriffsnaht: Ergebnis und, falls gefunden, die RWI-Kennung.</summary>
public sealed record RwiAufloesung(RwiErgebnis Ergebnis, Guid? Kennung);

/// <summary>
/// Zugriffsnaht zum RWI (README § 3.3). Der Kern kennt weder Datenbank noch Oberfläche;
/// die HTTP-Umsetzung liegt in Mys.Web.
/// </summary>
public interface IRwiZugriff
{
    Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default);
}
