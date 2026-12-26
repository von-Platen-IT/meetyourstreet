using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Teilnahmezusage (datastructure.md Teil 4 § 41; M32).</summary>
public sealed class ZusageEintrag
{
    public Guid ZusageId { get; set; }
    public Guid BeitragId { get; set; }
    public Guid KontoId { get; set; }
    public string Zustand { get; set; } = ZusageRegeln.ZustandZugesagt;
    public DateTimeOffset ZugesagtAm { get; set; }
    public DateTimeOffset? ZurueckgezogenAm { get; set; }
}

public sealed class ZusageRepository
{
    private readonly MysDb _db;

    public ZusageRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    /// <summary>
    /// Sagt zu oder schaltet um: je (beitrag_id, konto_id) gibt es genau eine Zeile.
    /// Doppelte Betoetigung erzeugt keine zweite Zusage; erneutes Zusagen nach Ruecknahme
    /// reaktiviert dieselbe Zeile.
    /// </summary>
    public async Task<(Guid ZusageId, bool Neu)> ZusagenAsync(
        Guid beitragId,
        Guid kontoId,
        DateTimeOffset jetzt)
    {
        if (beitragId == Guid.Empty || kontoId == Guid.Empty)
        {
            throw new ArgumentException("Beitrag und Konto sind Pflicht.");
        }

        using var connection = _db.Oeffne();
        using var transaction = connection.BeginTransaction();

        var vorhanden = await connection.QuerySingleOrDefaultAsync<ZusageEintrag>(
            """
            SELECT * FROM zusage
            WHERE beitrag_id = @BeitragId AND konto_id = @KontoId
            FOR UPDATE;
            """, new { BeitragId = beitragId, KontoId = kontoId }, transaction);

        if (vorhanden is null)
        {
            var id = await connection.ExecuteScalarAsync<Guid>(
                """
                INSERT INTO zusage (beitrag_id, konto_id, zustand, zugesagt_am, zurueckgezogen_am)
                VALUES (@BeitragId, @KontoId, @Zustand, @Jetzt, NULL)
                RETURNING zusage_id;
                """, new
            {
                BeitragId = beitragId,
                KontoId = kontoId,
                Zustand = ZusageRegeln.ZustandZugesagt,
                Jetzt = jetzt
            }, transaction);
            transaction.Commit();
            return (id, true);
        }

        if (vorhanden.Zustand == ZusageRegeln.ZustandZugesagt)
        {
            transaction.Commit();
            return (vorhanden.ZusageId, false);
        }

        await connection.ExecuteAsync(
            """
            UPDATE zusage
            SET zustand = @Zustand,
                zugesagt_am = @Jetzt,
                zurueckgezogen_am = NULL
            WHERE zusage_id = @Id;
            """, new
        {
            Id = vorhanden.ZusageId,
            Zustand = ZusageRegeln.ZustandZugesagt,
            Jetzt = jetzt
        }, transaction);
        transaction.Commit();
        return (vorhanden.ZusageId, false);
    }

    /// <summary>Nimmt eine Zusage zurueck: zustand = zurueckgezogen, zurueckgezogen_am gesetzt.</summary>
    public async Task<bool> ZuruecknehmenAsync(Guid beitragId, Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE zusage
            SET zustand = @Zustand,
                zurueckgezogen_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND konto_id = @KontoId
              AND zustand = @Zugesagt;
            """, new
        {
            BeitragId = beitragId,
            KontoId = kontoId,
            Zustand = ZusageRegeln.ZustandZurueckgezogen,
            Zugesagt = ZusageRegeln.ZustandZugesagt,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    public async Task<ZusageEintrag?> LesenAsync(Guid zusageId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<ZusageEintrag>(
            "SELECT * FROM zusage WHERE zusage_id = @Id;", new { Id = zusageId });
    }

    public async Task<ZusageEintrag?> LesenJeBeitragUndKontoAsync(Guid beitragId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<ZusageEintrag>(
            "SELECT * FROM zusage WHERE beitrag_id = @BeitragId AND konto_id = @KontoId;",
            new { BeitragId = beitragId, KontoId = kontoId });
    }

    /// <summary>
    /// Zusageliste eines Beitrags: aktive Zusagen, stabil sortiert
    /// (datastructure.md § 45: zugesagt_am aufsteigend, dann zusage_id).
    /// </summary>
    public async Task<IReadOnlyList<ZusageEintrag>> ZusagelisteAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<ZusageEintrag>(
            """
            SELECT * FROM zusage
            WHERE beitrag_id = @BeitragId
              AND zustand = 'zugesagt'
            ORDER BY zugesagt_am ASC, zusage_id ASC;
            """, new { BeitragId = beitragId });
        return liste.ToList();
    }
}
