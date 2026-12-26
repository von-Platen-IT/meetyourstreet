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

/// <summary>Inhalt der Indexkarte (E-MYS-12): Adresse, Veröffentlichungszeitpunkt und Anker.</summary>
public sealed record RwiKarte(string Url, DateTimeOffset VeroeffentlichtAm, double Lat, double Lon);

/// <summary>Ergebnis der Kartenanlage (E-MYS-13).</summary>
public enum RwiKartenErgebnis
{
    /// <summary>201: neu angelegt.</summary>
    Neu,

    /// <summary>200: vorhanden und ergänzt.</summary>
    Ergaenzt,

    /// <summary>409: dieselbe Kennung ist mit einer anderen URL belegt.</summary>
    Kollision,

    /// <summary>400: Eingabe unbrauchbar.</summary>
    Unbrauchbar,

    /// <summary>Kein Netz, Zeitüberschreitung oder unlesbare Antwort.</summary>
    Ausfall
}

/// <summary>Antwort der Kartenanlage: Ergebnis und, bei Erfolg, die RWI-Kennung.</summary>
public sealed record RwiKartenAnlage(RwiKartenErgebnis Ergebnis, Guid? Kennung);

/// <summary>Ergebnis des Kartenwiderrufs (E-MYS-16).</summary>
public enum RwiWiderrufErgebnis
{
    /// <summary>204 widerrufen oder 404 keine Karte mehr vorhanden.</summary>
    Bestaetigt,

    /// <summary>400 oder unlesbare Antwort.</summary>
    Unbrauchbar,

    /// <summary>Kein Netz oder Zeitüberschreitung; nachholbar.</summary>
    Ausfall
}

/// <summary>
/// Zugriffsnaht zum RWI (README § 3.3). Der Kern kennt weder Datenbank noch Oberfläche;
/// die HTTP-Umsetzung liegt in Mys.Web.
/// </summary>
public interface IRwiZugriff
{
    Task<RwiAufloesung> AufloesenAsync(string url, CancellationToken cancellationToken = default);

    Task<RwiKartenAnlage> KarteAnlegenAsync(RwiKarte karte, CancellationToken cancellationToken = default);

    Task<RwiWiderrufErgebnis> KarteWiderrufenAsync(string kennung, CancellationToken cancellationToken = default);
}
