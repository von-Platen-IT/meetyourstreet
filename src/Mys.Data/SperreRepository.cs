using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Sperre nach M25 (datastructure.md Teil 4 § 43; E-MYS-24).</summary>
public sealed class SperreEintrag
{
    public Guid SperreId { get; set; }
    public Guid SperrerKontoId { get; set; }
    public Guid GesperrtesKontoId { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
    public DateTimeOffset? AufgehobenAm { get; set; }
}

public sealed class SperreRepository
{
    private readonly MysDb _db;

    public SperreRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(SperreEintrag sperre)
    {
        if (sperre.SperrerKontoId == Guid.Empty || sperre.GesperrtesKontoId == Guid.Empty)
        {
            throw new ArgumentException("Sperrer und gesperrtes Konto sind Pflicht.", nameof(sperre));
        }

        if (sperre.SperrerKontoId == sperre.GesperrtesKontoId)
        {
            throw new ArgumentException("Selbstsperre ist unzulaessig.", nameof(sperre));
        }

        if (sperre.ErstelltAm == default)
        {
            sperre.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO sperre (sperrer_konto_id, gesperrtes_konto_id, erstellt_am, gueltig_bis, aufgehoben_am)
            VALUES (@SperrerKontoId, @GesperrtesKontoId, @ErstelltAm, @GueltigBis, @AufgehobenAm)
            RETURNING sperre_id;
            """, sperre);
    }

    public async Task<SperreEintrag?> LesenAsync(Guid sperreId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<SperreEintrag>(
            "SELECT * FROM sperre WHERE sperre_id = @Id;",
            new { Id = sperreId });
    }

    /// <summary>Aktive Sperre derselben Richtung, falls vorhanden.</summary>
    public async Task<SperreEintrag?> AktiveSperreAsync(Guid sperrerKontoId, Guid gesperrtesKontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<SperreEintrag>(
            """
            SELECT * FROM sperre
            WHERE sperrer_konto_id = @Sperrer
              AND gesperrtes_konto_id = @Gesperrt
              AND gueltig_bis IS NULL;
            """, new { Sperrer = sperrerKontoId, Gesperrt = gesperrtesKontoId });
    }

    /// <summary>
    /// E-MYS-24: Eine aktive Sperre in eine Richtung blockiert beide Richtungen.
    /// </summary>
    public async Task<bool> IstBlockiertAsync(Guid vonKontoId, Guid anKontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1 FROM sperre
                WHERE gueltig_bis IS NULL
                  AND ((sperrer_konto_id = @Von AND gesperrtes_konto_id = @An)
                    OR (sperrer_konto_id = @An AND gesperrtes_konto_id = @Von))
            );
            """, new { Von = vonKontoId, An = anKontoId });
    }

    /// <summary>
    /// Eigene aktive Sperren, absteigend nach erstellt_am (WP-12-26).
    /// Aktiv heisst: nicht aufgehoben und gueltig_bis leer oder in der Zukunft.
    /// </summary>
    public async Task<IReadOnlyList<SperreEintrag>> EigeneAktiveAsync(
        Guid sperrerKontoId,
        DateTimeOffset? jetzt = null)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<SperreEintrag>(
            """
            SELECT * FROM sperre
            WHERE sperrer_konto_id = @Sperrer
              AND aufgehoben_am IS NULL
              AND (gueltig_bis IS NULL OR gueltig_bis > @Jetzt)
            ORDER BY erstellt_am DESC, sperre_id DESC;
            """, new { Sperrer = sperrerKontoId, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
        return liste.ToList();
    }

    /// <summary>Hebt eine aktive Sperre auf: setzt gueltig_bis und aufgehoben_am.</summary>
    public async Task<bool> AufhebenAsync(Guid sperreId, DateTimeOffset zeitpunkt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE sperre
            SET gueltig_bis = @Zeitpunkt,
                aufgehoben_am = @Zeitpunkt
            WHERE sperre_id = @Id
              AND gueltig_bis IS NULL;
            """, new { Id = sperreId, Zeitpunkt = zeitpunkt });
        return geaendert > 0;
    }
}
