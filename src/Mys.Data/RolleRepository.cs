using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class RolleRepository
{
    private readonly MysDb _db;

    public RolleRepository(MysDb db)
    {
        _db = db;
    }

    public async Task<Guid> AnlegenAsync(string name, string? beschreibung = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Rollenname fehlt.", nameof(name));
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            "INSERT INTO rolle (name, beschreibung) VALUES (@Name, @Beschreibung) RETURNING rolle_id;",
            new { Name = name, Beschreibung = beschreibung });
    }

    public async Task ZuordnenAsync(Guid kontoId, Guid rolleId, DateTimeOffset? gueltigVon = null)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            "INSERT INTO konto_rolle (konto_id, rolle_id, gueltig_von) VALUES (@KontoId, @RolleId, @GueltigVon);",
            new { KontoId = kontoId, RolleId = rolleId, GueltigVon = gueltigVon ?? DateTimeOffset.UtcNow });
    }

    public async Task<IReadOnlyList<RolleEintrag>> RollenJeKontoAsync(Guid kontoId)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<RolleEintrag>(
            """
            SELECT r.rolle_id, r.name, r.beschreibung
            FROM rolle r
            JOIN konto_rolle kr ON kr.rolle_id = r.rolle_id
            WHERE kr.konto_id = @KontoId AND kr.gueltig_bis IS NULL
            ORDER BY r.name;
            """, new { KontoId = kontoId });
        return rows.AsList();
    }
}
