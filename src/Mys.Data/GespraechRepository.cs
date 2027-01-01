using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Einzelgespraech oder Gruppenraum (datastructure.md Teil 4 § 38).</summary>
public sealed class GespraechEintrag
{
    public Guid GespraechId { get; set; }
    public string Art { get; set; } = PrivatRegeln.GespraechArtEinzel;
    public Guid? KontaktanfrageId { get; set; }
    public Guid? InitiativeId { get; set; }
    public string Zustand { get; set; } = PrivatRegeln.GespraechAktiv;
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? BeendetAm { get; set; }
}

/// <summary>Eigenes aktives Gespraech samt letzter Sequenz und Lesestand (datastructure.md § 45).</summary>
public sealed class GespraechUebersichtEintrag
{
    public Guid GespraechId { get; set; }
    public string Art { get; set; } = PrivatRegeln.GespraechArtEinzel;
    public Guid? KontaktanfrageId { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public int LetzteSequenz { get; set; }
    public int Ungelesen { get; set; }
    public string? LetzteNachricht { get; set; }
    public DateTimeOffset? LetzteNachrichtAm { get; set; }
    public string? Titel { get; set; }
}

/// <summary>Teilnahme an einem Gespraech (datastructure.md Teil 4 § 38).</summary>
public sealed class GespraechTeilnehmerEintrag
{
    public Guid GespraechId { get; set; }
    public Guid KontoId { get; set; }
    public string Rolle { get; set; } = PrivatRegeln.RolleMitglied;
    public DateTimeOffset GueltigVon { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
    public DateTimeOffset? AusgetretenAm { get; set; }
}

public sealed class GespraechRepository
{
    private readonly MysDb _db;

    public GespraechRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(
        GespraechEintrag gespraech,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        if (!PrivatRegeln.IstGespraechArt(gespraech.Art))
        {
            throw new ArgumentException("Unbekannte Art.", nameof(gespraech));
        }

        if (!PrivatRegeln.IstGespraechZustand(gespraech.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(gespraech));
        }

        if (gespraech.ErstelltAm == default)
        {
            gespraech.ErstelltAm = DateTimeOffset.UtcNow;
        }

        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            return await conn.ExecuteScalarAsync<Guid>(
                """
                INSERT INTO gespraech (art, kontaktanfrage_id, initiative_id, zustand, erstellt_am, beendet_am)
                VALUES (@Art, @KontaktanfrageId, @InitiativeId, @Zustand, @ErstelltAm, @BeendetAm)
                RETURNING gespraech_id;
                """, gespraech, transaction);
        }
        finally
        {
            if (eigeneVerbindung)
            {
                conn.Dispose();
            }
        }
    }

    public async Task<GespraechEintrag?> LesenAsync(Guid gespraechId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE gespraech_id = @Id;",
            new { Id = gespraechId });
    }

    public async Task<GespraechEintrag?> ZuKontaktanfrageAsync(Guid kontaktanfrageId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE kontaktanfrage_id = @Id;",
            new { Id = kontaktanfrageId });
    }

    public async Task TeilnehmerAnlegenAsync(
        GespraechTeilnehmerEintrag teilnehmer,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        if (!PrivatRegeln.IstTeilnehmerRolle(teilnehmer.Rolle))
        {
            throw new ArgumentException("Unbekannte Rolle.", nameof(teilnehmer));
        }

        if (teilnehmer.GueltigVon == default)
        {
            teilnehmer.GueltigVon = DateTimeOffset.UtcNow;
        }

        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO gespraech_teilnehmer (gespraech_id, konto_id, rolle, gueltig_von, gueltig_bis, ausgetreten_am)
                VALUES (@GespraechId, @KontoId, @Rolle, @GueltigVon, @GueltigBis, @AusgetretenAm);
                """, teilnehmer, transaction);
        }
        finally
        {
            if (eigeneVerbindung)
            {
                conn.Dispose();
            }
        }
    }

    /// <summary>Aktive Teilnehmerkonten eines Gespraechs (gueltig_bis leer), fuer RWI-Widerruf.</summary>
    public async Task<IReadOnlyList<Guid>> AktiveTeilnehmerKontenAsync(Guid gespraechId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<Guid>(
            """
            SELECT konto_id FROM gespraech_teilnehmer
            WHERE gespraech_id = @GespraechId AND gueltig_bis IS NULL;
            """, new { GespraechId = gespraechId });
        return liste.ToList();
    }

    /// <summary>Aktive Teilnahme (gueltig_bis leer) eines Kontos an einem Gespraech.</summary>
    public async Task<GespraechTeilnehmerEintrag?> TeilnehmerLesenAsync(Guid gespraechId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<GespraechTeilnehmerEintrag>(
            """
            SELECT * FROM gespraech_teilnehmer
            WHERE gespraech_id = @GespraechId AND konto_id = @KontoId AND gueltig_bis IS NULL
            ORDER BY gueltig_von DESC
            LIMIT 1;
            """, new { GespraechId = gespraechId, KontoId = kontoId });
    }

    /// <summary>
    /// E-MYS-21, M27: Zugriff nur fuer einen aktiven Teilnehmer in einem aktiven Gespraech.
    /// Ein Dritter wird auch ueber eine bekannte Kennung abgewiesen.
    /// </summary>
    public async Task<bool> DarfZugreifenAsync(Guid gespraechId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1 FROM gespraech g
                JOIN gespraech_teilnehmer t ON t.gespraech_id = g.gespraech_id
                WHERE g.gespraech_id = @GespraechId
                  AND g.zustand = 'aktiv'
                  AND t.konto_id = @KontoId
                  AND t.gueltig_bis IS NULL
            );
            """, new { GespraechId = gespraechId, KontoId = kontoId });
    }

    /// <summary>
    /// Eigene aktive Gespraeche (aktive Teilnahme, gueltig_bis leer) samt letzter Sequenz,
    /// Lesestand, letzter Nachricht und Titel, stabil sortiert (erstellt_am absteigend, dann gespraech_id).
    /// </summary>
    public async Task<IReadOnlyList<GespraechUebersichtEintrag>> EigeneAktiveAsync(
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<GespraechUebersichtEintrag>(
            new CommandDefinition(
                """
                SELECT g.gespraech_id, g.art, g.kontaktanfrage_id, g.erstellt_am,
                       COALESCE((SELECT max(n.sequenz) FROM nachricht n
                                 WHERE n.gespraech_id = g.gespraech_id), 0) AS letzte_sequenz,
                       (SELECT count(*) FROM nachricht n
                        WHERE n.gespraech_id = g.gespraech_id
                          AND n.zustand <> 'geloescht'
                          AND n.absender_konto_id <> @Konto
                          AND n.gesendet_am > COALESCE(t.zuletzt_gelesen_am, '-infinity'::timestamptz)) AS ungelesen,
                       (SELECT CASE WHEN char_length(n.text) > 140
                                    THEN left(n.text, 140) || '…'
                                    ELSE n.text END
                        FROM nachricht n
                        WHERE n.gespraech_id = g.gespraech_id AND n.zustand <> 'geloescht'
                        ORDER BY n.sequenz DESC
                        LIMIT 1) AS letzte_nachricht,
                       (SELECT n.gesendet_am FROM nachricht n
                        WHERE n.gespraech_id = g.gespraech_id
                        ORDER BY n.sequenz DESC
                        LIMIT 1) AS letzte_nachricht_am,
                       CASE WHEN g.art = 'gruppe'
                            THEN (SELECT i.titel FROM initiative i
                                  WHERE i.initiative_id = g.initiative_id)
                            ELSE (SELECT k.anzeigename FROM kontaktanfrage ka
                                  JOIN konto k ON k.konto_id = CASE WHEN ka.von_konto_id = @Konto
                                                                     THEN ka.an_konto_id
                                                                     ELSE ka.von_konto_id END
                                  WHERE ka.kontaktanfrage_id = g.kontaktanfrage_id)
                       END AS titel
                FROM gespraech g
                JOIN gespraech_teilnehmer t ON t.gespraech_id = g.gespraech_id
                WHERE g.zustand = 'aktiv'
                  AND t.konto_id = @Konto
                  AND t.gueltig_bis IS NULL
                ORDER BY g.erstellt_am DESC, g.gespraech_id DESC;
                """,
                new { Konto = kontoId },
                cancellationToken: cancellationToken));
        return liste.ToList();
    }

    /// <summary>
    /// Setzt den Lesestand auf der aktiven Teilnahmezeile; nur vorwaerts, nie zurueck.
    /// Liefert false, wenn das Konto keine aktive Teilnahme hat (unbekannt und fremd gleich).
    /// </summary>
    public async Task<bool> GelesenMarkierenAsync(
        Guid gespraechId,
        Guid kontoId,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE gespraech_teilnehmer
                SET zuletzt_gelesen_am = GREATEST(COALESCE(zuletzt_gelesen_am, @Jetzt), @Jetzt)
                WHERE gespraech_id = @GespraechId AND konto_id = @KontoId AND gueltig_bis IS NULL;
                """,
                new { GespraechId = gespraechId, KontoId = kontoId, Jetzt = jetzt },
                cancellationToken: cancellationToken));
        return geaendert > 0;
    }

    public async Task<bool> TeilnehmerBeendenAsync(Guid gespraechId, Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE gespraech_teilnehmer
            SET gueltig_bis = @Jetzt, ausgetreten_am = @Jetzt
            WHERE gespraech_id = @GespraechId AND konto_id = @KontoId AND gueltig_bis IS NULL;
            """, new { GespraechId = gespraechId, KontoId = kontoId, Jetzt = jetzt });
        return geaendert > 0;
    }

    public async Task<bool> BeendenAsync(
        Guid gespraechId,
        DateTimeOffset jetzt,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            var geaendert = await conn.ExecuteAsync(
                """
                UPDATE gespraech
                SET zustand = @Zustand, beendet_am = @Jetzt
                WHERE gespraech_id = @GespraechId AND zustand = 'aktiv';
                """, new
            {
                GespraechId = gespraechId,
                Zustand = PrivatRegeln.GespraechBeendet,
                Jetzt = jetzt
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

    public async Task<int> TeilnehmerBeendenAlleAsync(
        Guid gespraechId,
        DateTimeOffset jetzt,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            return await conn.ExecuteAsync(
                """
                UPDATE gespraech_teilnehmer
                SET gueltig_bis = @Jetzt, ausgetreten_am = @Jetzt
                WHERE gespraech_id = @GespraechId AND gueltig_bis IS NULL;
                """, new { GespraechId = gespraechId, Jetzt = jetzt }, transaction);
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
