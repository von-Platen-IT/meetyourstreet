namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Gueltigkeitsregeln der Sitzung (datastructure.md Teil 2 § 16).
/// Reine Regel ohne Datenbank.
/// </summary>
public static class SitzungRegeln
{
    public static bool IstGueltig(DateTimeOffset gueltigBis, DateTimeOffset? widerrufenAm, DateTimeOffset jetzt) =>
        widerrufenAm is null && gueltigBis > jetzt;
}
