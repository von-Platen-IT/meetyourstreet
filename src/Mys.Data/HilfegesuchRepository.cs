using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Stand eines Hilfegesuchs (datastructure.md Teil 3 § 28; M34).</summary>
public sealed class HilfegesuchEintrag
{
    public Guid HilfegesuchId { get; set; }
    public Guid BeitragId { get; set; }
    public Guid SuchendeKontoId { get; set; }
    public string Stand { get; set; } = HilfeRegeln.StandGesucht;
    public DateTimeOffset EroeffnetAm { get; set; }
    public DateTimeOffset StandGeaendertAm { get; set; }
    public DateTimeOffset? GeschlossenAm { get; set; }
    public DateTimeOffset? WiedereroeffnetAm { get; set; }
    public string? Hinweis { get; set; }
}

public sealed class HilfegesuchRepository
{
    private readonly MysDb _db;

    public HilfegesuchRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(HilfegesuchEintrag hilfegesuch)
    {
        if (!HilfeRegeln.IstStand(hilfegesuch.Stand))
        {
            throw new ArgumentException("Unbekannter Stand.", nameof(hilfegesuch));
        }

        if (hilfegesuch.BeitragId == Guid.Empty)
        {
            throw new ArgumentException("Beitrag fehlt.", nameof(hilfegesuch));
        }

        if (hilfegesuch.SuchendeKontoId == Guid.Empty)
        {
            throw new ArgumentException("Suchende Person fehlt.", nameof(hilfegesuch));
        }

        if (hilfegesuch.EroeffnetAm == default)
        {
            hilfegesuch.EroeffnetAm = DateTimeOffset.UtcNow;
        }

        if (hilfegesuch.StandGeaendertAm == default)
        {
            hilfegesuch.StandGeaendertAm = hilfegesuch.EroeffnetAm;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO hilfegesuch (beitrag_id, suchende_konto_id, stand, eroeffnet_am,
                                     stand_geaendert_am, geschlossen_am, wiedereroeffnet_am, hinweis)
            VALUES (@BeitragId, @SuchendeKontoId, @Stand, @EroeffnetAm,
                    @StandGeaendertAm, @GeschlossenAm, @WiedereroeffnetAm, @Hinweis)
            RETURNING hilfegesuch_id;
            """, hilfegesuch);
    }

    public async Task<HilfegesuchEintrag?> LesenAsync(Guid hilfegesuchId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<HilfegesuchEintrag>(
            "SELECT * FROM hilfegesuch WHERE hilfegesuch_id = @Id;",
            new { Id = hilfegesuchId });
    }

    public async Task<HilfegesuchEintrag?> LesenJeBeitragAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<HilfegesuchEintrag>(
            "SELECT * FROM hilfegesuch WHERE beitrag_id = @BeitragId;",
            new { BeitragId = beitragId });
    }

    /// <summary>
    /// Offene Liste: nur `stand = 'gesucht'`, neueste zuerst
    /// (datastructure.md § 31: eroeffnet_am absteigend, dann hilfegesuch_id absteigend).
    /// </summary>
    public async Task<IReadOnlyList<HilfegesuchEintrag>> OffeneListeAsync()
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<HilfegesuchEintrag>(
            """
            SELECT * FROM hilfegesuch
            WHERE stand = 'gesucht'
            ORDER BY eroeffnet_am DESC, hilfegesuch_id DESC;
            """);
        return liste.ToList();
    }

    /// <summary>Setzt den Stand nur aus dem erwarteten Ausgangsstand (optimistisch).</summary>
    public async Task<bool> StandSetzenAsync(
        Guid hilfegesuchId,
        string vonStand,
        string nachStand,
        DateTimeOffset standGeaendertAm,
        DateTimeOffset? geschlossenAm,
        DateTimeOffset? wiedereroeffnetAm,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        if (!HilfeRegeln.IstUebergangErlaubt(vonStand, nachStand))
        {
            throw new ArgumentException("Unzulaessiger Standsuebergang.", nameof(nachStand));
        }

        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            var geaendert = await conn.ExecuteAsync(
                """
                UPDATE hilfegesuch
                SET stand = @NachStand,
                    stand_geaendert_am = @StandGeaendertAm,
                    geschlossen_am = COALESCE(@GeschlossenAm, geschlossen_am),
                    wiedereroeffnet_am = COALESCE(@WiedereroeffnetAm, wiedereroeffnet_am)
                WHERE hilfegesuch_id = @Id
                  AND stand = @VonStand;
                """, new
            {
                Id = hilfegesuchId,
                VonStand = vonStand,
                NachStand = nachStand,
                StandGeaendertAm = standGeaendertAm,
                GeschlossenAm = geschlossenAm,
                WiedereroeffnetAm = wiedereroeffnetAm
            }, transaction);
            return geaendert > 0;
        }
        finally
        {
            if (eigeneVerbindung)
            {
                conn.Dispose();
            }
        }
    }
}
