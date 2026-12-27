namespace ItKuemmerer.MeetYourStreet.Data.Umzug;

/// <summary>Ein geplanter oder ausgeführter Schritt des Umzugslaufs (README § 5.6).</summary>
public sealed record UmzugSchritt(int Nummer, string Beschreibung);

/// <summary>
/// Ergebnis eines Umzugslaufs oder Probelaufs (README § 5.6, ZM9).
/// </summary>
public sealed class UmzugErgebnis
{
    public bool Probelauf { get; init; }
    public bool Abgebrochen { get; init; }
    public string? AbbruchGrund { get; init; }
    public int OeffentlicheObjekte { get; init; }
    public int KartenVorher { get; init; }
    public int KartenNachher { get; init; }
    public int Umgeschrieben { get; init; }
    public int Weiterleitungen { get; init; }
    public bool KontrolleBestanden { get; init; }
    public IReadOnlyList<UmzugSchritt> Schritte { get; init; } = Array.Empty<UmzugSchritt>();
}
