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
}
