using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Stand der Konto-Voreinstellungen inklusive der Vorgaben aus dem Konto (Heimatort).
/// Ohne gespeicherte Zeile sind Art/Empfaengerkreis die Vorgaben und die Zeiten leer.
/// </summary>
public sealed class VoreinstellungStand
{
    public Guid KontoId { get; set; }
    public string Art { get; set; } = "nicht_bestimmt";
    public Guid? OrtId { get; set; }
    public string? OrtName { get; set; }
    public string Empfaengerkreis { get; set; } = "nachbarschaft";
    public TimeSpan? ZeitVon { get; set; }
    public TimeSpan? ZeitBis { get; set; }
    public DateTimeOffset? ZuletztGeaendertAm { get; set; }
}

/// <summary>
/// Datenhaltung der Konto-Voreinstellungen (datastructure.md § 53, Stufe 2).
/// Eine Zeile je Konto; Laden und Speichern per UPSERT.
/// </summary>
public sealed class VoreinstellungRepository
{
    private readonly MysDb _db;

    public VoreinstellungRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Laedt die Voreinstellungen eines Kontos. Fehlt eine Zeile, liefert der Dienst
    /// die Vorgaben (Art nicht_bestimmt, Ort = Heimatort, Empfaengerkreis nachbarschaft,
    /// Zeiten leer) — kein Fehler.
    /// </summary>
    public async Task<VoreinstellungStand?> LadenAsync(Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<VoreinstellungStand>(
            """
            SELECT k.konto_id,
                   COALESCE(v.art, 'nicht_bestimmt') AS art,
                   COALESCE(v.ort_id, k.ort_id) AS ort_id,
                   o.name AS ort_name,
                   COALESCE(v.empfaengerkreis, 'nachbarschaft') AS empfaengerkreis,
                   v.zeit_von,
                   v.zeit_bis,
                   v.zuletzt_geaendert_am
            FROM konto k
            LEFT JOIN konto_voreinstellung v ON v.konto_id = k.konto_id
            LEFT JOIN ort o ON o.ort_id = COALESCE(v.ort_id, k.ort_id)
            WHERE k.konto_id = @KontoId;
            """,
            new { KontoId = kontoId });
    }

    /// <summary>
    /// Speichert die Voreinstellungen eines Kontos (eine Zeile je Konto, UPSERT).
    /// </summary>
    public async Task SpeichernAsync(
        Guid kontoId,
        string art,
        Guid? ortId,
        string empfaengerkreis,
        TimeSpan? zeitVon,
        TimeSpan? zeitBis)
    {
        using var connection = _db.Oeffne();
        var jetzt = DateTimeOffset.UtcNow;
        await connection.ExecuteAsync(
            """
            INSERT INTO konto_voreinstellung
                (konto_id, art, ort_id, empfaengerkreis, zeit_von, zeit_bis,
                 erstellt_am, zuletzt_geaendert_am)
            VALUES (@KontoId, @Art, @OrtId, @Empfaengerkreis, @ZeitVon, @ZeitBis,
                    @Jetzt, @Jetzt)
            ON CONFLICT (konto_id) DO UPDATE SET
                art = EXCLUDED.art,
                ort_id = EXCLUDED.ort_id,
                empfaengerkreis = EXCLUDED.empfaengerkreis,
                zeit_von = EXCLUDED.zeit_von,
                zeit_bis = EXCLUDED.zeit_bis,
                zuletzt_geaendert_am = EXCLUDED.zuletzt_geaendert_am;
            """,
            new
            {
                KontoId = kontoId,
                Art = art,
                OrtId = ortId,
                Empfaengerkreis = empfaengerkreis,
                ZeitVon = zeitVon,
                ZeitBis = zeitBis,
                Jetzt = jetzt
            });
    }
}
