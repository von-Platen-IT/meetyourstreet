using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Konflikt beim Anlegen: öffentlicher Gruppenname bereits vergeben (409).</summary>
public sealed class GruppeKonfliktException : Exception
{
    public GruppeKonfliktException(string message) : base(message)
    {
    }
}

/// <summary>
/// Datenhaltung der Gruppen (MYS-13-06, datastructure.md § 59.4, E-MYS-185).
/// </summary>
public sealed class GruppeRepository
{
    private readonly MysDb _db;

    public GruppeRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Legt eine Gruppe an und trägt den Ersteller sofort als Mitglied mit Rolle
    /// <c>ersteller</c> ein. Ein doppelter öffentlicher Name wirft
    /// <see cref="GruppeKonfliktException"/> (Teilindex <c>ux_gruppe_name_norm</c>).
    /// </summary>
    public async Task<Guid> AnlegenAsync(GruppeEintrag gruppe)
    {
        if (!GruppenRegeln.IstSichtbarkeit(gruppe.Sichtbarkeit))
        {
            throw new ArgumentException("Unbekannte Sichtbarkeit.", nameof(gruppe));
        }

        if (!GruppenRegeln.IstNameGueltig(gruppe.Name))
        {
            throw new ArgumentException("Name muss 3 bis 80 Zeichen lang sein.", nameof(gruppe));
        }

        if (gruppe.ErstellerKontoId == Guid.Empty || gruppe.OrtId == Guid.Empty)
        {
            throw new ArgumentException("Ersteller und Ort sind Pflicht.", nameof(gruppe));
        }

        if (gruppe.AngelegtAm == default)
        {
            gruppe.AngelegtAm = DateTimeOffset.UtcNow;
        }

        gruppe.Name = gruppe.Name.Trim();
        gruppe.NameNorm = GruppenRegeln.NormalisiereName(gruppe.Name);

        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        if (GruppenRegeln.IstOeffentlich(gruppe.Sichtbarkeit))
        {
            var vorhanden = await connection.ExecuteScalarAsync<long>(
                """
                SELECT count(*) FROM gruppe
                WHERE name_norm = @NameNorm
                  AND sichtbarkeit <> 'privat'
                  AND geloescht_am IS NULL;
                """, new { gruppe.NameNorm }, tx);
            if (vorhanden > 0)
            {
                throw new GruppeKonfliktException("Oeffentlicher Gruppenname bereits vergeben.");
            }
        }

        Guid gruppeId;
        try
        {
            gruppeId = await connection.ExecuteScalarAsync<Guid>(
                """
                INSERT INTO gruppe (name, name_norm, sichtbarkeit, ersteller_konto_id, ort_id, angelegt_am)
                VALUES (@Name, @NameNorm, @Sichtbarkeit, @ErstellerKontoId, @OrtId, @AngelegtAm)
                RETURNING gruppe_id;
                """, gruppe, tx);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "23505")
        {
            throw new GruppeKonfliktException("Oeffentlicher Gruppenname bereits vergeben.");
        }

        await connection.ExecuteAsync(
            """
            INSERT INTO gruppe_mitglied (gruppe_id, konto_id, rolle, beitritt_am)
            VALUES (@GruppeId, @KontoId, @Rolle, @BeitrittAm);
            """, new
        {
            GruppeId = gruppeId,
            KontoId = gruppe.ErstellerKontoId,
            Rolle = GruppenRegeln.RolleErsteller,
            BeitrittAm = gruppe.AngelegtAm
        }, tx);

        tx.Commit();
        return gruppeId;
    }

    public async Task<GruppeEintrag?> LesenAsync(Guid gruppeId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<GruppeEintrag>(
            "SELECT * FROM gruppe WHERE gruppe_id = @GruppeId AND geloescht_am IS NULL;",
            new { GruppeId = gruppeId });
    }

    /// <summary>
    /// Öffentliche Gruppen des Ortes plus alle Gruppen, in denen der Anrufer Mitglied ist.
    /// Private Gruppen Fremder erscheinen nicht.
    /// </summary>
    public async Task<IReadOnlyList<GruppeZeile>> ListeAsync(Guid ortId, Guid? kontoId)
    {
        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<GruppeZeile>(
            """
            SELECT g.gruppe_id AS GruppeId,
                   g.name AS Name,
                   g.sichtbarkeit AS Sichtbarkeit,
                   g.ort_id AS OrtId,
                   (SELECT COUNT(*) FROM gruppe_mitglied gm WHERE gm.gruppe_id = g.gruppe_id)::int AS Mitgliederzahl,
                   (CAST(@KontoId AS uuid) IS NOT NULL AND EXISTS (
                       SELECT 1 FROM gruppe_mitglied gm2
                       WHERE gm2.gruppe_id = g.gruppe_id AND gm2.konto_id = @KontoId)) AS Mitglied
            FROM gruppe g
            WHERE g.geloescht_am IS NULL
              AND g.ort_id = @OrtId
              AND (g.sichtbarkeit <> 'privat'
                   OR (CAST(@KontoId AS uuid) IS NOT NULL AND EXISTS (
                       SELECT 1 FROM gruppe_mitglied gm3
                       WHERE gm3.gruppe_id = g.gruppe_id AND gm3.konto_id = @KontoId)))
            ORDER BY g.name ASC, g.gruppe_id ASC;
            """, new { OrtId = ortId, KontoId = kontoId });
        return zeilen.AsList();
    }

    public async Task<int> MitgliederzahlAsync(Guid gruppeId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM gruppe_mitglied WHERE gruppe_id = @GruppeId;",
            new { GruppeId = gruppeId });
    }

    public async Task<bool> IstMitgliedAsync(Guid gruppeId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM gruppe_mitglied WHERE gruppe_id = @GruppeId AND konto_id = @KontoId);",
            new { GruppeId = gruppeId, KontoId = kontoId });
    }

    public async Task<string?> RolleAsync(Guid gruppeId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<string?>(
            "SELECT rolle FROM gruppe_mitglied WHERE gruppe_id = @GruppeId AND konto_id = @KontoId;",
            new { GruppeId = gruppeId, KontoId = kontoId });
    }

    /// <summary>Trägt ein Mitglied ein; Rückgabe true, wenn neu (nicht bereits Mitglied).</summary>
    public async Task<bool> MitgliedAnlegenAsync(Guid gruppeId, Guid kontoId, string rolle, DateTimeOffset beitrittAm)
    {
        if (!GruppenRegeln.IstRolle(rolle))
        {
            throw new ArgumentException("Unbekannte Rolle.", nameof(rolle));
        }

        using var connection = _db.Oeffne();
        var eingefuegt = await connection.ExecuteAsync(
            """
            INSERT INTO gruppe_mitglied (gruppe_id, konto_id, rolle, beitritt_am)
            VALUES (@GruppeId, @KontoId, @Rolle, @BeitrittAm)
            ON CONFLICT (gruppe_id, konto_id) DO NOTHING;
            """, new { GruppeId = gruppeId, KontoId = kontoId, Rolle = rolle, BeitrittAm = beitrittAm });
        return eingefuegt > 0;
    }

    /// <summary>Entfernt ein Mitglied; Rückgabe true, wenn eine Zeile entfernt wurde.</summary>
    public async Task<bool> MitgliedEntfernenAsync(Guid gruppeId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        var entfernt = await connection.ExecuteAsync(
            "DELETE FROM gruppe_mitglied WHERE gruppe_id = @GruppeId AND konto_id = @KontoId;",
            new { GruppeId = gruppeId, KontoId = kontoId });
        return entfernt > 0;
    }

    /// <summary>Mitgliederliste mit Anzeigename, ohne E-Mail und ohne Ortsangabe.</summary>
    public async Task<IReadOnlyList<GruppeMitgliedZeile>> MitgliederAsync(Guid gruppeId)
    {
        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<GruppeMitgliedZeile>(
            """
            SELECT gm.konto_id AS KontoId,
                   k.anzeigename AS Anzeigename,
                   gm.rolle AS Rolle,
                   gm.beitritt_am AS BeitrittAm
            FROM gruppe_mitglied gm
            LEFT JOIN konto k ON k.konto_id = gm.konto_id
            WHERE gm.gruppe_id = @GruppeId
            ORDER BY gm.beitritt_am ASC, gm.konto_id ASC;
            """, new { GruppeId = gruppeId });
        return zeilen.AsList();
    }
}
