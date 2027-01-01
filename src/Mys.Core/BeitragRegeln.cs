namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Zustands- und Uebergangsregeln des Beitrags (datastructure.md Teil 3 § 26, § 30; M06, M09, ZM5).
/// Reine Regeln ohne Datenbank und ohne Oberflaeche (V2).
/// </summary>
public static class BeitragRegeln
{
    public const string ZustandEntwurf = "entwurf";
    public const string ZustandUnveroeffentlicht = "unveroeffentlicht";
    public const string ZustandVeroeffentlicht = "veroeffentlicht";
    public const string ZustandWiderrufen = "widerrufen";
    public const string ZustandGeloescht = "geloescht";

    public const string VeroeffentlichungsStatusNichtIndexiert = "nicht_indexiert";
    public const string VeroeffentlichungsStatusIndexiert = "indexiert";
    public const string VeroeffentlichungsStatusVeroeffentlicht = "veroeffentlicht";
    public const string VeroeffentlichungsStatusFehlgeschlagen = "fehlgeschlagen";

    public const string WiderrufStatusNichtErforderlich = "nicht_erforderlich";
    public const string WiderrufStatusAusstehend = "ausstehend";
    public const string WiderrufStatusBestaetigt = "bestaetigt";
    public const string WiderrufStatusFehlgeschlagen = "fehlgeschlagen";

    /// <summary>Textlaenge 10-2.000 Zeichen (M06).</summary>
    public const int TextMindestlaenge = 10;
    public const int TextHoechstlaenge = 2000;

    /// <summary>Standard-Art, wenn keine Art gewaehlt wurde (E-MYS-139).</summary>
    public const string ArtNichtBestimmt = "nicht_bestimmt";

    /// <summary>Treffpunktart: erscheint auf persoenlichem und Ortstreffpunkt (E-MYS-183).</summary>
    public const string TreffpunktartPersoenlichUndOrt = "persoenlich_und_ort";

    /// <summary>Treffpunktart: Verlautbarung, nur auf dem Ortstreffpunkt (E-MYS-183).</summary>
    public const string TreffpunktartNurOrt = "nur_ort";

    /// <summary>Treffpunktart: leer/fehlend wird zu <see cref="TreffpunktartPersoenlichUndOrt"/>.</summary>
    public static string TreffpunktartNormalisieren(string? treffpunktart) =>
        string.IsNullOrWhiteSpace(treffpunktart) ? TreffpunktartPersoenlichUndOrt : treffpunktart;

    public static bool IstTreffpunktart(string? treffpunktart) =>
        treffpunktart is TreffpunktartPersoenlichUndOrt or TreffpunktartNurOrt;

    /// <summary>Ortsnennung: 1-120 Zeichen nach Trim (E-MYS-139).</summary>
    public const int OrtsnennungHoechstlaenge = 120;

    /// <summary>Zulaessiger Bereich fuer zeitpunkt_am (E-MYS-139).</summary>
    public static readonly DateTimeOffset ZeitpunktMin = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset ZeitpunktMax = new(2100, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Art: leer/fehlend wird zu <see cref="ArtNichtBestimmt"/>; sonst unveraendert (E-MYS-139).</summary>
    public static string ArtNormalisieren(string? art) =>
        string.IsNullOrWhiteSpace(art) ? ArtNichtBestimmt : art;

    /// <summary>Ortsnennung: leer erlaubt; sonst 1-120 Zeichen nach Trim (E-MYS-139).</summary>
    public static bool IstOrtsnennungGueltig(string? ortNennung) =>
        ortNennung is null || (ortNennung.Length >= 1 && ortNennung.Length <= OrtsnennungHoechstlaenge);

    /// <summary>Standort: nur beide zusammen, Wertebereiche (E-MYS-139).</summary>
    public static bool IstStandortGueltig(double? lat, double? lon)
    {
        if (lat is null && lon is null)
        {
            return true;
        }

        if (lat is null || lon is null)
        {
            return false;
        }

        return lat.Value >= -90 && lat.Value <= 90 && lon.Value >= -180 && lon.Value <= 180;
    }

    /// <summary>Zeit des Aushangs: optional, Bereich 2000-01-01 bis 2100-01-01 (E-MYS-139).</summary>
    public static bool IstZeitpunktGueltig(DateTimeOffset? zeitpunkt) =>
        zeitpunkt is null || (zeitpunkt.Value >= ZeitpunktMin && zeitpunkt.Value <= ZeitpunktMax);

    public static bool IstZustand(string? zustand) =>
        zustand is ZustandEntwurf or ZustandUnveroeffentlicht or ZustandVeroeffentlicht
            or ZustandWiderrufen or ZustandGeloescht;

    public static bool IstVeroeffentlichungsStatus(string? status) =>
        status is VeroeffentlichungsStatusNichtIndexiert or VeroeffentlichungsStatusIndexiert
            or VeroeffentlichungsStatusVeroeffentlicht or VeroeffentlichungsStatusFehlgeschlagen;

    public static bool IstWiderrufStatus(string? status) =>
        status is WiderrufStatusNichtErforderlich or WiderrufStatusAusstehend
            or WiderrufStatusBestaetigt or WiderrufStatusFehlgeschlagen;

    public static bool IstTextGueltig(string? text) =>
        text is not null && text.Length >= TextMindestlaenge && text.Length <= TextHoechstlaenge;

    /// <summary>Bei widerrufen und geloescht werden Text und Verfasserzuordnung geleert (M09, ZM5).</summary>
    public static bool BrauchtInhalt(string? zustand) =>
        zustand is not ZustandWiderrufen and not ZustandGeloescht;

    /// <summary>
    /// Erlaubte Zustandsuebergaenge nach datastructure.md § 30.
    /// entwurf/unveroeffentlicht -> veroeffentlicht; veroeffentlicht -> widerrufen; widerrufen -> geloescht.
    /// Widerruf und Loeschung sind aus jedem nicht abgeschlossenen Zustand moeglich.
    /// </summary>
    public static bool IstUebergangErlaubt(string? von, string? nach)
    {
        if (!IstZustand(von) || !IstZustand(nach))
        {
            return false;
        }

        if (von == nach)
        {
            return true;
        }

        return von switch
        {
            ZustandEntwurf => nach is ZustandUnveroeffentlicht or ZustandWiderrufen or ZustandGeloescht,
            ZustandUnveroeffentlicht => nach is ZustandVeroeffentlicht or ZustandWiderrufen or ZustandGeloescht,
            ZustandVeroeffentlicht => nach is ZustandWiderrufen or ZustandGeloescht,
            ZustandWiderrufen => nach is ZustandGeloescht,
            ZustandGeloescht => false,
            _ => false
        };
    }
}
