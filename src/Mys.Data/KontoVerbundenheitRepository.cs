using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Spiegel der RWI-Verbindungszahl je Konto (MYS-13-05, datastructure.md § 59.7, E-MYS-181).
/// Keine eigene Wahrheit: der Wert wird aus <c>verbindungen</c> des RWI-Knotens gelesen und
/// hier nur zwischengespeichert. Ein Ausfall lässt den gespeicherten Wert stehen.
/// </summary>
public sealed class KontoVerbundenheitRepository
{
    private readonly MysDb _db;

    public KontoVerbundenheitRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Schreibt den gelesenen Wert (Upsert auf <c>konto_id</c>, <c>stand_am = jetzt</c>);
    /// eine zweite Zeile je Konto entsteht nicht.
    /// </summary>
    public async Task UpsertAsync(Guid kontoId, int verbindungen, DateTimeOffset jetzt)
    {
        if (verbindungen < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(verbindungen));
        }

        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            INSERT INTO konto_verbundenheit (konto_id, verbindungen, stand_am)
            VALUES (@KontoId, @Verbindungen, @Jetzt)
            ON CONFLICT (konto_id) DO UPDATE
            SET verbindungen = EXCLUDED.verbindungen,
                stand_am = EXCLUDED.stand_am;
            """, new { KontoId = kontoId, Verbindungen = verbindungen, Jetzt = jetzt });
    }
}
