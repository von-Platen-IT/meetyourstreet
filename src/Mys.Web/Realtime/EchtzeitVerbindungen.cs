namespace ItKuemmerer.MeetYourStreet.Web.Realtime;

/// <summary>
/// Eine angemeldete Echtzeitverbindung (M43, M45; E-MYS-91). Verbindungen leben nur im
/// Speicher; es gibt keine Tabelle und keinen zweiten Prozess.
/// </summary>
public sealed record EchtzeitVerbindung(
    string VerbindungsId,
    Guid KontoId,
    string Sitzungsschluessel,
    Func<Task> Beenden);

/// <summary>
/// Verzeichnis der offenen Echtzeitverbindungen je Konto. Gruppen sind nur ein
/// Zustellungsweg, kein Recht (E-MYS-91).
/// </summary>
public sealed class EchtzeitVerbindungen
{
    private readonly object _sperre = new();
    private readonly Dictionary<string, EchtzeitVerbindung> _verbindungen = new(StringComparer.Ordinal);

    public void Anmelden(EchtzeitVerbindung verbindung)
    {
        lock (_sperre)
        {
            _verbindungen[verbindung.VerbindungsId] = verbindung;
        }
    }

    public void Abmelden(string verbindungsId)
    {
        lock (_sperre)
        {
            _verbindungen.Remove(verbindungsId);
        }
    }

    public IReadOnlyList<EchtzeitVerbindung> FuerKonto(Guid kontoId)
    {
        lock (_sperre)
        {
            return _verbindungen.Values.Where(v => v.KontoId == kontoId).ToList();
        }
    }

    /// <summary>
    /// Liefert die Kontokennungen aller offenen Verbindungen der Instanz (je Konto einmal).
    /// Nur lesend; aendert bestehendes Verhalten nicht.
    /// </summary>
    public IReadOnlyCollection<Guid> VerbundeneKontoIds()
    {
        lock (_sperre)
        {
            return _verbindungen.Values.Select(v => v.KontoId).Distinct().ToList();
        }
    }
}
