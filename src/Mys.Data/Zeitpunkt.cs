namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Einheitliche Umrechnung von Zeitpunkten fuer die Datenhaltung.
/// Npgsql schreibt in <c>timestamp with time zone</c> nur UTC-Werte; Zeitpunkte
/// mit Zeitzonen-Offset werden deshalb vor dem Schreiben auf UTC normalisiert.
/// </summary>
public static class Zeitpunkt
{
    public static DateTimeOffset NachUtc(DateTimeOffset wert) => wert.ToUniversalTime();

    public static DateTimeOffset? NachUtc(DateTimeOffset? wert) => wert?.ToUniversalTime();
}
