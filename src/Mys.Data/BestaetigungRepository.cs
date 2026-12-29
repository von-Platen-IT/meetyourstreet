using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class BestaetigungRepository
{
    private readonly MysDb _db;

    public BestaetigungRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Legt eine Bestaetigung an. Ein neuer Token fuer denselben Zweck macht den alten ungueltig.
    /// Der Token wird nur als Hash gespeichert.
    /// </summary>
    public async Task<BestaetigungEintrag> AnlegenAsync(
        Guid kontoId,
        Guid? ortId,
        string zweck,
        string? weg,
        string? token,
        string? kennzeichen,
        DateTimeOffset gueltigBis,
        string? hinweis = null,
        DateTimeOffset? erstelltAm = null)
    {
        if (!KontoRegeln.IstZweck(zweck))
        {
            throw new ArgumentException("Unbekannter Zweck.", nameof(zweck));
        }

        if (zweck == KontoRegeln.ZweckOrtszugehoerigkeit && (ortId is null || ortId == Guid.Empty))
        {
            throw new ArgumentException("Ortsbestaetigung braucht ort_id.", nameof(ortId));
        }

        var jetzt = erstelltAm ?? DateTimeOffset.UtcNow;
        var tokenHash = token is null ? null : TokenHasher.Hashe(token);

        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        await connection.ExecuteAsync(
            """
            UPDATE konto_bestaetigung SET gueltig_bis = @Jetzt
            WHERE konto_id = @KontoId AND zweck = @Zweck
              AND verbraucht_am IS NULL AND gueltig_bis > @Jetzt;
            """, new { KontoId = kontoId, Zweck = zweck, Jetzt = jetzt }, tx);

        var id = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO konto_bestaetigung (konto_id, ort_id, zweck, weg, token_hash, kennzeichen,
                                            gueltig_bis, erstellt_am, hinweis)
            VALUES (@KontoId, @OrtId, @Zweck, @Weg, @TokenHash, @Kennzeichen,
                    @GueltigBis, @ErstelltAm, @Hinweis)
            RETURNING bestaetigung_id;
            """, new
            {
                KontoId = kontoId,
                OrtId = ortId,
                Zweck = zweck,
                Weg = weg,
                TokenHash = tokenHash,
                Kennzeichen = kennzeichen,
                GueltigBis = gueltigBis,
                ErstelltAm = jetzt,
                Hinweis = hinweis
            }, tx);

        tx.Commit();

        return new BestaetigungEintrag
        {
            BestaetigungId = id,
            KontoId = kontoId,
            OrtId = ortId,
            Zweck = zweck,
            Weg = weg,
            TokenHash = tokenHash,
            Kennzeichen = kennzeichen,
            GueltigBis = gueltigBis,
            ErstelltAm = jetzt,
            Hinweis = hinweis
        };
    }

    /// <summary>
    /// Verbraucht eine Bestaetigung ueber den Token. Abgelaufene, verbrauchte oder unbekannte
    /// Token liefern null; ein Token ist einmalig verwendbar.
    /// </summary>
    public async Task<BestaetigungEintrag?> VerbrauchenAsync(string token, DateTimeOffset? jetzt = null)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        var hash = TokenHasher.Hashe(token);
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<BestaetigungEintrag>(
            """
            UPDATE konto_bestaetigung SET verbraucht_am = @Jetzt
            WHERE token_hash = @TokenHash AND verbraucht_am IS NULL AND gueltig_bis > @Jetzt
            RETURNING *;
            """, new { TokenHash = hash, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
    }

    /// <summary>Verbraucht einen Token nur fuer den angegebenen Zweck.</summary>
    public async Task<BestaetigungEintrag?> VerbrauchenAsync(
        string token,
        string zweck,
        DateTimeOffset? jetzt = null)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        var hash = TokenHasher.Hashe(token);
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<BestaetigungEintrag>(
            """
            UPDATE konto_bestaetigung SET verbraucht_am = @Jetzt
            WHERE token_hash = @TokenHash AND zweck = @Zweck
              AND verbraucht_am IS NULL AND gueltig_bis > @Jetzt
            RETURNING *;
            """, new { TokenHash = hash, Zweck = zweck, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
    }

    public async Task<BestaetigungEintrag?> LadenAsync(Guid bestaetigungId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<BestaetigungEintrag>(
            "SELECT * FROM konto_bestaetigung WHERE bestaetigung_id = @BestaetigungId;",
            new { BestaetigungId = bestaetigungId });
    }

    /// <summary>
    /// Juengste unverbrauchte, nicht abgelaufene Bestaetigung des Kontos fuer den Zweck
    /// oder null (E-MYS-131).
    /// </summary>
    public async Task<BestaetigungEintrag?> OffeneFuerKontoUndZweckAsync(
        Guid kontoId,
        string zweck,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();
        var befehl = new CommandDefinition(
            """
            SELECT * FROM konto_bestaetigung
            WHERE konto_id = @KontoId AND zweck = @Zweck
              AND verbraucht_am IS NULL AND gueltig_bis > @Jetzt
            ORDER BY erstellt_am DESC
            LIMIT 1;
            """,
            new { KontoId = kontoId, Zweck = zweck, Jetzt = jetzt },
            cancellationToken: cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<BestaetigungEintrag>(befehl);
    }

    /// <summary>
    /// Verbraucht eine Ortsbestaetigung nur, wenn sie an die angegebene ort_id gebunden ist
    /// (Gegenbeispiel 9: Bestaetigung fuer Ort A gilt nicht fuer Ort B).
    /// </summary>
    public async Task<BestaetigungEintrag?> VerbrauchenFuerOrtAsync(
        Guid bestaetigungId,
        Guid ortId,
        DateTimeOffset? jetzt = null)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<BestaetigungEintrag>(
            """
            UPDATE konto_bestaetigung SET verbraucht_am = @Jetzt
            WHERE bestaetigung_id = @BestaetigungId AND ort_id = @OrtId
              AND zweck = 'ortszugehoerigkeit'
              AND verbraucht_am IS NULL AND gueltig_bis > @Jetzt
            RETURNING *;
            """, new { BestaetigungId = bestaetigungId, OrtId = ortId, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
    }
}
