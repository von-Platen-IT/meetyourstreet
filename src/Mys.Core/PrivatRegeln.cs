namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands- und Uebergangsregeln fuer Kontaktanfrage, Gespraech und Nachricht
/// (datastructure.md Teil 4 § 37-39, § 44; M23, M27; E-MYS-20 bis E-MYS-22).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class PrivatRegeln
{
    public const string KontaktanfrageOffen = "offen";
    public const string KontaktanfrageAngenommen = "angenommen";
    public const string KontaktanfrageAbgelehnt = "abgelehnt";
    public const string KontaktanfrageZurueckgezogen = "zurueckgezogen";
    public const string KontaktanfrageBeendet = "beendet";

    public const string GespraechArtEinzel = "einzel";
    public const string GespraechArtGruppe = "gruppe";

    public const string GespraechAktiv = "aktiv";
    public const string GespraechBeendet = "beendet";
    public const string GespraechGeloescht = "geloescht";

    public const string RolleMitglied = "mitglied";
    public const string RolleLeitung = "leitung";

    public const string NachrichtGesendet = "gesendet";
    public const string NachrichtBearbeitet = "bearbeitet";
    public const string NachrichtGeloescht = "geloescht";

    public static bool IstKontaktanfrageZustand(string? zustand) =>
        zustand is KontaktanfrageOffen or KontaktanfrageAngenommen or KontaktanfrageAbgelehnt
            or KontaktanfrageZurueckgezogen or KontaktanfrageBeendet;

    public static bool IstGespraechArt(string? art) =>
        art is GespraechArtEinzel or GespraechArtGruppe;

    public static bool IstGespraechZustand(string? zustand) =>
        zustand is GespraechAktiv or GespraechBeendet or GespraechGeloescht;

    public static bool IstTeilnehmerRolle(string? rolle) =>
        rolle is RolleMitglied or RolleLeitung;

    public static bool IstNachrichtZustand(string? zustand) =>
        zustand is NachrichtGesendet or NachrichtBearbeitet or NachrichtGeloescht;

    /// <summary>
    /// Erlaubte Uebergaenge der Kontaktanfrage (M23, E-MYS-20):
    /// offen -> angenommen/abgelehnt/zurueckgezogen; angenommen -> beendet.
    /// </summary>
    public static bool IstKontaktanfrageUebergangErlaubt(string? von, string? nach)
    {
        if (!IstKontaktanfrageZustand(von) || !IstKontaktanfrageZustand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            KontaktanfrageOffen => nach is KontaktanfrageAngenommen or KontaktanfrageAbgelehnt
                or KontaktanfrageZurueckgezogen,
            KontaktanfrageAngenommen => nach is KontaktanfrageBeendet,
            _ => false
        };
    }

    /// <summary>
    /// Erlaubte Uebergaenge der Nachricht (E-MYS-22):
    /// gesendet -> bearbeitet/geloescht; bearbeitet -> bearbeitet/geloescht; geloescht ist endgueltig.
    /// </summary>
    public static bool IstNachrichtUebergangErlaubt(string? von, string? nach)
    {
        if (!IstNachrichtZustand(von) || !IstNachrichtZustand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            NachrichtGesendet => nach is NachrichtBearbeitet or NachrichtGeloescht,
            NachrichtBearbeitet => nach is NachrichtBearbeitet or NachrichtGeloescht,
            _ => false
        };
    }

    /// <summary>Schreiben ist erst nach Annahme moeglich (M23).</summary>
    public static bool DarfSchreiben(string? kontaktanfrageZustand) =>
        kontaktanfrageZustand == KontaktanfrageAngenommen;

    /// <summary>
    /// Zugriff auf ein Gespraech hat nur ein aktiver Teilnehmer (gueltig_bis leer) in einem
    /// aktiven Gespraech (E-MYS-21, M27).
    /// </summary>
    public static bool DarfZugreifen(string? gespraechZustand, DateTimeOffset? teilnehmerGueltigBis) =>
        gespraechZustand == GespraechAktiv && teilnehmerGueltigBis is null;

    /// <summary>Nach Ablehnung oder Ruecknahme ist eine erneute Anfrage ohne Richtungswechsel gesperrt (E-MYS-20).</summary>
    public static bool BlockiertErneuteAnfrage(string? letzterZustand) =>
        letzterZustand is KontaktanfrageAbgelehnt or KontaktanfrageZurueckgezogen;
}
