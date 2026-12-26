using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Moderationsentscheidung nach M26 (datastructure.md Teil 4 § 43; E-MYS-25).</summary>
public sealed class ModerationsentscheidungEintrag
{
    public Guid EntscheidungId { get; set; }
    public Guid MeldungId { get; set; }
    public Guid ModeratorKontoId { get; set; }
    public string Entscheidung { get; set; } = string.Empty;
    public string Begruendung { get; set; } = string.Empty;
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
}

public sealed class ModerationsRepository
{
    private readonly MysDb _db;

    public ModerationsRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(ModerationsentscheidungEintrag entscheidung)
    {
        if (entscheidung.MeldungId == Guid.Empty)
        {
            throw new ArgumentException("Meldung ist Pflicht.", nameof(entscheidung));
        }

        if (entscheidung.ModeratorKontoId == Guid.Empty)
        {
            throw new ArgumentException("Moderator ist Pflicht.", nameof(entscheidung));
        }

        if (!ModerationsRegeln.IstEntscheidung(entscheidung.Entscheidung))
        {
            throw new ArgumentException("Unbekannte Entscheidung.", nameof(entscheidung));
        }

        if (string.IsNullOrWhiteSpace(entscheidung.Begruendung))
        {
            throw new ArgumentException("Begruendung ist Pflicht.", nameof(entscheidung));
        }

        if (entscheidung.ErstelltAm == default)
        {
            entscheidung.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO moderationsentscheidung (meldung_id, moderator_konto_id, entscheidung,
                                                 begruendung, erstellt_am, gueltig_bis)
            VALUES (@MeldungId, @ModeratorKontoId, @Entscheidung,
                    @Begruendung, @ErstelltAm, @GueltigBis)
            RETURNING entscheidung_id;
            """, entscheidung);
    }

    public async Task<IReadOnlyList<ModerationsentscheidungEintrag>> LesenJeMeldungAsync(Guid meldungId)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<ModerationsentscheidungEintrag>(
            """
            SELECT * FROM moderationsentscheidung
            WHERE meldung_id = @MeldungId
            ORDER BY erstellt_am, entscheidung_id;
            """, new { MeldungId = meldungId });
        return rows.AsList();
    }
}
