namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands- und Sichtbarkeitsregeln fuer die Zusage (datastructure.md Teil 4 § 41; M32).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class ZusageRegeln
{
    public const string ZustandZugesagt = "zugesagt";
    public const string ZustandZurueckgezogen = "zurueckgezogen";

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandZugesagt or ZustandZurueckgezogen;

    /// <summary>
    /// Nur die Organisation (Verfasser des Beitrags) liest die Zusageliste (M32).
    /// Bis zur Initiative (WP-05c) ist das der Verfasser des Beitrags.
    /// </summary>
    public static bool DarfZusagelisteLesen(Guid? verfasserKontoId, Guid? leserKontoId) =>
        verfasserKontoId is not null
        && leserKontoId is not null
        && verfasserKontoId == leserKontoId;
}
