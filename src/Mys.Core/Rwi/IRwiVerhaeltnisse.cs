namespace ItKuemmerer.MeetYourStreet.Core.Rwi;

/// <summary>Ergebnis eines Schreibaufrufs an RWI-Verhältnisse (E-MYS-150).</summary>
public enum RwiVerhaeltnisErgebnis
{
    /// <summary>201: neu angelegt.</summary>
    Neu,

    /// <summary>200/204/404: vorhanden bzw. bereits erledigt.</summary>
    Vorhanden,

    /// <summary>400: Eingabe unbrauchbar.</summary>
    Unbrauchbar,

    /// <summary>404: Verhältnis oder Knoten nicht gefunden.</summary>
    NichtGefunden,

    /// <summary>Kein Netz, Zeitüberschreitung oder unlesbare Antwort.</summary>
    Ausfall
}

/// <summary>Inhalt eines RWI-Verhältnisses: nur Kennungen und Bezeichnung, keine Inhalte.</summary>
public sealed record RwiVerhaeltnis(
    Guid VerhaeltnisGuid,
    string Art,
    string Bezug,
    string? Bezeichnung,
    Guid? TraegerGuid);

/// <summary>Ein Mitglied eines RWI-Verhältnisses: nur Kennungen und Rolle, keine Inhalte.</summary>
public sealed record RwiMitglied(
    Guid VerhaeltnisGuid,
    Guid KnotenGuid,
    Guid? ElternGuid,
    string? Rolle);

/// <summary>
/// Ein anwendungsinterner RWI-Knoten (MYS-13-02A): nur Kennung, Quelle, Schlüssel und
/// Sichtbarkeit, keine Inhalte.
/// </summary>
public sealed record RwiKnoten(
    Guid Kennung,
    string Quelle,
    string Schluessel,
    string Sichtbarkeit);

/// <summary>Ergebnisart des lesenden Knotenabrufs (MYS-13-05, E-MYS-181).</summary>
public enum RwiKnotenStandArt
{
    /// <summary>200 mit lesbarer Verbindungszahl.</summary>
    Gefunden,

    /// <summary>404: Knoten unbekannt.</summary>
    NichtGefunden,

    /// <summary>Kein Netz, Zeitüberschreitung, 401/403 oder unlesbare Antwort.</summary>
    Ausfall
}

/// <summary>
/// Gelesener Knotenstand (MYS-13-05): nur die abgeleitete Zahl der RWI-Verhältnisse,
/// keine Inhalte. Bei <see cref="RwiKnotenStandArt.Ausfall"/> und
/// <see cref="RwiKnotenStandArt.NichtGefunden"/> ist <c>Verbindungen</c> 0 und ungenutzt.
/// </summary>
public sealed record RwiKnotenStand(RwiKnotenStandArt Art, int Verbindungen);

/// <summary>
/// Schreibnaht für RWI-Verhältnisse (E-MYS-140/141/150). Der Kern kennt weder Datenbank noch
/// Oberfläche; die HTTP-Umsetzung liegt in Mys.Web. Kein Feld überträgt Inhalte.
/// </summary>
public interface IRwiVerhaeltnisse
{
    Task<RwiVerhaeltnisErgebnis> KnotenSichernAsync(
        RwiKnoten knoten,
        CancellationToken cancellationToken = default);

    Task<RwiVerhaeltnisErgebnis> VerhaeltnisAnlegenAsync(
        RwiVerhaeltnis verhaeltnis,
        CancellationToken cancellationToken = default);

    Task<RwiVerhaeltnisErgebnis> MitgliedAnhaengenAsync(
        RwiMitglied mitglied,
        CancellationToken cancellationToken = default);

    Task<RwiVerhaeltnisErgebnis> MitgliedAustragenAsync(
        RwiMitglied mitglied,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Liest den Knotenstand (MYS-13-05): <c>GET /api/v1/rwi/{guid}</c>, rein lesend, nur die
    /// Kennung geht hinaus. Wirft nicht; Ausfall, 401, 403, 404 und unlesbare Antworten
    /// ergeben <see cref="RwiKnotenStandArt.Ausfall"/> bzw. <see cref="RwiKnotenStandArt.NichtGefunden"/>.
    /// </summary>
    Task<RwiKnotenStand> KnotenLesenAsync(
        Guid kennung,
        CancellationToken cancellationToken = default);
}
