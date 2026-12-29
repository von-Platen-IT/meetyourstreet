namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Status- und Zugriffsregeln des Kontos (datastructure.md Teil 2 § 14, § 17, § 20; README § 8.1).
/// Reine Regeln ohne Datenbank.
/// </summary>
public static class KontoRegeln
{
    public const string BetriebsartEigenstaendig = "eigenstaendig";
    public const string BetriebsartWirt = "wirt";

    public const string ZustandAktiv = "aktiv";
    public const string ZustandGesperrt = "gesperrt";
    public const string ZustandGeloescht = "geloescht";

    public const string OrtszugehoerigkeitUnbestaetigt = "unbestaetigt";
    public const string OrtszugehoerigkeitBestaetigt = "bestaetigt";
    public const string OrtszugehoerigkeitAbgelehnt = "abgelehnt";

    public const string ZweckEmailBestaetigung = "email_bestaetigung";
    public const string ZweckPasswortReset = "passwort_reset";
    public const string ZweckOrtszugehoerigkeit = "ortszugehoerigkeit";

    public const string WegBuergschaft = "buergschaft";
    public const string WegPostkarte = "postkarte";
    public const string WegMuendlich = "muendlich";
    public const string WegEmail = "email";

    public const string WiderrufAbgemeldet = "abgemeldet";
    public const string WiderrufPasswortReset = "passwort_reset";
    public const string WiderrufSperre = "sperre";
    public const string WiderrufKontoloeschung = "kontoloeschung";

    /// <summary>Mindestlaenge des Passworts im Kern (KONTO-03, docs/entscheidungen.md).</summary>
    public const int PasswortMindestlaenge = 12;

    /// <summary>Mindestlaenge 12 Zeichen, keine erzwungenen Zeichenklassen, nie Klartext (KONTO-03).</summary>
    public static bool IstPasswortGueltig(string? passwort) =>
        !string.IsNullOrEmpty(passwort) && passwort.Length >= PasswortMindestlaenge;

    public static bool IstBetriebsart(string? betriebsart) =>
        betriebsart is BetriebsartEigenstaendig or BetriebsartWirt;

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandAktiv or ZustandGesperrt or ZustandGeloescht;

    public static bool IstOrtszugehoerigkeitStatus(string? status) =>
        status is OrtszugehoerigkeitUnbestaetigt or OrtszugehoerigkeitBestaetigt or OrtszugehoerigkeitAbgelehnt;

    public static bool IstZweck(string? zweck) =>
        zweck is ZweckEmailBestaetigung or ZweckPasswortReset or ZweckOrtszugehoerigkeit;

    /// <summary>Leer oder einer der vier Nachweiswege; sonst unbekannt (E-MYS-131).</summary>
    public static bool IstWeg(string? weg) =>
        string.IsNullOrEmpty(weg)
        || weg is WegBuergschaft or WegPostkarte or WegMuendlich or WegEmail;

    /// <summary>Nur lokale Konten haben ein Passwort; bei wirt bleibt passwort_hash leer.</summary>
    public static bool BrauchtPasswort(string? betriebsart) =>
        betriebsart == BetriebsartEigenstaendig;

    public static bool DarfAnmelden(string? zustand) =>
        zustand == ZustandAktiv;

    /// <summary>Schreiben erst nach bestaetigter Ortszugehoerigkeit (M03, README § 8.1).</summary>
    public static bool DarfSchreiben(string? zustand, string? ortszugehoerigkeitStatus) =>
        zustand == ZustandAktiv && ortszugehoerigkeitStatus == OrtszugehoerigkeitBestaetigt;

    /// <summary>Nachbar ist ein Konto mit bestaetigter Ortszugehoerigkeit; keine gespeicherte Rolle.</summary>
    public static bool IstNachbar(string? zustand, string? ortszugehoerigkeitStatus) =>
        DarfSchreiben(zustand, ortszugehoerigkeitStatus);

    /// <summary>Ohne Ortswahl kein Abschluss (M02).</summary>
    public static bool DarfAbschliessen(Guid? ortId) =>
        ortId is not null && ortId != Guid.Empty;
}
