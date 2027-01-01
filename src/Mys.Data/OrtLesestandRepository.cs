using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Eigener Lesestand je Konto und Ort (M24, Stufe 2, E-MYS-173; datastructure.md § 56).
/// Der Lesestand dient nur dem lesenden Konto und wird nie einem anderen gezeigt.
/// </summary>
public sealed class OrtLesestandRepository
{
    private readonly MysDb _db;

    public OrtLesestandRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    /// <summary>
    /// Anzahl der unveroeffentlichten Beitraege des Ortes seit dem eigenen Lesestand
    /// (ohne Lesestand: alle) und der gespeicherte Lesestand (null, wenn keiner besteht).
    /// Gezaehlt werden nur veroeffentlichte Beitraege, die der Leser auch sehen darf:
    /// Ausblendung, Sperre und Reichweite wie in BeitragRepository.PinnwandAsync
    /// (E-MYS-158). Ohne diese drei Filter waere die Zahl eine Falschauskunft.
    /// </summary>
    public async Task<(int Anzahl, DateTimeOffset? Seit)> UngelesenAsync(
        Guid kontoId,
        Guid ortId,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();

        var seitRoh = await connection.QuerySingleOrDefaultAsync<DateTime?>(
            new CommandDefinition(
                """
                SELECT zuletzt_gelesen_am FROM ort_lesestand
                WHERE konto_id = @KontoId AND ort_id = @OrtId;
                """,
                new { KontoId = kontoId, OrtId = ortId },
                cancellationToken: cancellationToken));
        DateTimeOffset? seit = seitRoh is null
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(seitRoh.Value, DateTimeKind.Utc));

        var anzahl = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                """
                SELECT count(*) FROM beitrag b
                WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht'
                  AND b.veroeffentlicht_am > COALESCE(@Seit, '-infinity'::timestamptz)
                  AND NOT EXISTS (
                      SELECT 1 FROM moderationsentscheidung me
                      JOIN meldung m ON m.meldung_id = me.meldung_id
                      WHERE me.entscheidung = 'ausblenden'
                        AND me.gueltig_bis IS NULL
                        AND m.ziel_art = 'beitrag'
                        AND m.ziel_id = b.beitrag_id
                  )
                  AND NOT EXISTS (
                      SELECT 1 FROM sperre s
                      WHERE s.sperrer_konto_id = @LeserKontoId
                        AND s.gesperrtes_konto_id = b.verfasser_konto_id
                        AND s.gueltig_bis IS NULL
                  )
                  -- Reichweite (E-MYS-158): angemeldetes Konto sieht in einem fremden Ort nur
                  -- nachbarschaft-Beitraege; eigener Heimatort und Konten ohne ort_id bleiben
                  -- ungefiltert.
                  AND (b.kreis = 'nachbarschaft'
                      OR EXISTS (
                          SELECT 1 FROM konto k
                          WHERE k.konto_id = @LeserKontoId
                            AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                      ));
                """,
                new { OrtId = ortId, LeserKontoId = kontoId, Seit = seit },
                cancellationToken: cancellationToken));

        return (anzahl, seit);
    }

    /// <summary>
    /// Setzt den eigenen Lesestand des Ortes auf <paramref name="jetzt"/>, nie zurueck
    /// (GREATEST). Liefert false, wenn der Ort unbekannt ist.
    /// </summary>
    public async Task<bool> AlsGelesenAsync(
        Guid kontoId,
        Guid ortId,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();

        var ortBekannt = await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                "SELECT EXISTS (SELECT 1 FROM ort WHERE ort_id = @OrtId);",
                new { OrtId = ortId },
                cancellationToken: cancellationToken));
        if (!ortBekannt)
        {
            return false;
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                """
                INSERT INTO ort_lesestand (konto_id, ort_id, zuletzt_gelesen_am)
                VALUES (@KontoId, @OrtId, @Jetzt)
                ON CONFLICT (konto_id, ort_id) DO UPDATE
                SET zuletzt_gelesen_am = GREATEST(ort_lesestand.zuletzt_gelesen_am, EXCLUDED.zuletzt_gelesen_am);
                """,
                new { KontoId = kontoId, OrtId = ortId, Jetzt = jetzt },
                cancellationToken: cancellationToken));

        return true;
    }
}
