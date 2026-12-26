using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class KontoExternRepository
{
    private readonly MysDb _db;

    public KontoExternRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Verknuepft eine externe Kennung explizit mit einer konto_id.
    /// Keine automatische Zusammenfuehrung ueber gleiche E-Mail (datastructure.md Teil 2 § 18).
    /// </summary>
    public async Task<Guid> VerknuepfenAsync(
        Guid kontoId,
        string quelle,
        string externeKennung,
        DateTimeOffset? gueltigVon = null)
    {
        if (string.IsNullOrWhiteSpace(quelle) || string.IsNullOrWhiteSpace(externeKennung))
        {
            throw new ArgumentException("Quelle und externe Kennung sind Pflicht.");
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO konto_extern (konto_id, quelle, externe_kennung, gueltig_von)
            VALUES (@KontoId, @Quelle, @ExterneKennung, @GueltigVon)
            RETURNING konto_extern_id;
            """, new
            {
                KontoId = kontoId,
                Quelle = quelle,
                ExterneKennung = externeKennung,
                GueltigVon = gueltigVon ?? DateTimeOffset.UtcNow
            });
    }

    public async Task<KontoExternEintrag?> LadenNachQuelleUndKennungAsync(string quelle, string externeKennung)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<KontoExternEintrag>(
            """
            SELECT * FROM konto_extern
            WHERE quelle = @Quelle AND externe_kennung = @ExterneKennung AND gueltig_bis IS NULL;
            """, new { Quelle = quelle, ExterneKennung = externeKennung });
    }
}
