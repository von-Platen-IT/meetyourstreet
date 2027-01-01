using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Faehigkeit oder Leihangebot (datastructure.md § 58; M40, E-MYS-175).</summary>
public sealed class LeihangebotEintrag
{
    public Guid LeihangebotId { get; set; }
    public Guid BeitragId { get; set; }
    public Guid AnbietendeKontoId { get; set; }
    public string Art { get; set; } = LeihangebotAblaeufe.ArtFaehigkeit;
    public string Gegenstand { get; set; } = string.Empty;
    public string Stand { get; set; } = LeihangebotAblaeufe.StandAngeboten;
    public DateTimeOffset AngebotenAm { get; set; }
    public DateTimeOffset? ZurueckgezogenAm { get; set; }
}

/// <summary>
/// Zeile der offenen Liste: ohne fremde Konto-Kennung, mit Anzeigename
/// (Rueckfall „Unbekannt" wie bei den Blockierungen).
/// </summary>
public sealed class LeihangebotListenEintrag
{
    public Guid LeihangebotId { get; set; }
    public Guid BeitragId { get; set; }
    public string Art { get; set; } = string.Empty;
    public string Gegenstand { get; set; } = string.Empty;
    public DateTimeOffset AngebotenAm { get; set; }
    public string Anzeigename { get; set; } = "Unbekannt";
}

public sealed class LeihangebotRepository
{
    private readonly MysDb _db;

    public LeihangebotRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    /// <summary>
    /// Legt ein Leihangebot an; ein zweiter Aufruf zum selben Beitrag liefert die
    /// bestehende Zeile (ON CONFLICT (beitrag_id) DO NOTHING).
    /// </summary>
    public async Task<(LeihangebotEintrag Eintrag, bool Neu)> AnlegenAsync(LeihangebotEintrag eintrag)
    {
        if (eintrag.BeitragId == Guid.Empty)
        {
            throw new ArgumentException("Beitrag fehlt.", nameof(eintrag));
        }

        if (eintrag.AnbietendeKontoId == Guid.Empty)
        {
            throw new ArgumentException("Anbietende Person fehlt.", nameof(eintrag));
        }

        if (!LeihangebotAblaeufe.IstArt(eintrag.Art))
        {
            throw new ArgumentException("Unbekannte Art.", nameof(eintrag));
        }

        if (eintrag.AngebotenAm == default)
        {
            eintrag.AngebotenAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        var neu = await connection.QuerySingleOrDefaultAsync<LeihangebotEintrag>(
            """
            INSERT INTO leihangebot (beitrag_id, anbietende_konto_id, art, gegenstand,
                                     stand, angeboten_am, zurueckgezogen_am)
            VALUES (@BeitragId, @AnbietendeKontoId, @Art, @Gegenstand,
                    @Stand, @AngebotenAm, NULL)
            ON CONFLICT (beitrag_id) DO NOTHING
            RETURNING *;
            """, eintrag);
        if (neu is not null)
        {
            return (neu, true);
        }

        var bestehend = await connection.QuerySingleAsync<LeihangebotEintrag>(
            "SELECT * FROM leihangebot WHERE beitrag_id = @BeitragId;",
            new { eintrag.BeitragId });
        return (bestehend, false);
    }

    public async Task<LeihangebotEintrag?> LesenAsync(Guid leihangebotId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<LeihangebotEintrag>(
            "SELECT * FROM leihangebot WHERE leihangebot_id = @Id;",
            new { Id = leihangebotId });
    }

    /// <summary>
    /// Liest das offene Angebot zu einem Beitrag (hoechstens eines je Beitrag).
    /// Zurueckgezogene Angebote liefern <c>null</c>.
    /// </summary>
    public async Task<LeihangebotEintrag?> LesenJeBeitragAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<LeihangebotEintrag>(
            """
            SELECT * FROM leihangebot
            WHERE beitrag_id = @BeitragId
              AND stand = @Stand;
            """,
            new { BeitragId = beitragId, Stand = LeihangebotAblaeufe.StandAngeboten });
    }

    /// <summary>
    /// Zieht ein eigenes Angebot zurueck: nur eigenes, nur aus `angeboten`; idempotent.
    /// </summary>
    public async Task<bool> ZurueckziehenAsync(
        Guid leihangebotId,
        Guid kontoId,
        DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE leihangebot
            SET stand = @NachStand,
                zurueckgezogen_am = @Jetzt
            WHERE leihangebot_id = @Id
              AND anbietende_konto_id = @KontoId
              AND stand = @VonStand;
            """, new
        {
            Id = leihangebotId,
            KontoId = kontoId,
            VonStand = LeihangebotAblaeufe.StandAngeboten,
            NachStand = LeihangebotAblaeufe.StandZurueckgezogen,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    /// <summary>
    /// Offene Liste: nur `stand = 'angeboten'` aus veroeffentlichten Beitraegen, neueste zuerst.
    /// Ausblendung (aktive Moderationsentscheidung `ausblenden`) und Sperre (blockierter
    /// Verfasser, Sicht des aufrufenden Kontos) wie in der Pinnwand (E-MYS-158).
    /// </summary>
    public async Task<IReadOnlyList<LeihangebotListenEintrag>> OffeneListeAsync(
        string? art,
        Guid? ortId,
        string? suche,
        Guid? leserKontoId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<LeihangebotListenEintrag>(
            """
            SELECT l.leihangebot_id, l.beitrag_id, l.art, l.gegenstand, l.angeboten_am,
                   COALESCE(k.anzeigename, 'Unbekannt') AS anzeigename
            FROM leihangebot l
            JOIN beitrag b ON b.beitrag_id = l.beitrag_id
            JOIN konto k ON k.konto_id = l.anbietende_konto_id
            WHERE l.stand = 'angeboten'
              AND b.zustand = 'veroeffentlicht'
              AND (CAST(@Art AS text) IS NULL OR l.art = @Art)
              AND (CAST(@OrtId AS uuid) IS NULL OR b.ort_id = @OrtId)
              AND (CAST(@Suche AS text) IS NULL OR l.gegenstand ILIKE '%' || @Suche || '%')
              AND NOT EXISTS (
                  SELECT 1 FROM moderationsentscheidung me
                  JOIN meldung m ON m.meldung_id = me.meldung_id
                  WHERE me.entscheidung = 'ausblenden'
                    AND me.gueltig_bis IS NULL
                    AND m.ziel_art = 'beitrag'
                    AND m.ziel_id = b.beitrag_id
              )
              AND (CAST(@LeserKontoId AS uuid) IS NULL OR NOT EXISTS (
                  SELECT 1 FROM sperre s
                  WHERE s.sperrer_konto_id = @LeserKontoId
                    AND s.gesperrtes_konto_id = b.verfasser_konto_id
                    AND s.gueltig_bis IS NULL
              ))
            ORDER BY l.angeboten_am DESC, l.leihangebot_id DESC;
            """, new
        {
            Art = art,
            OrtId = ortId,
            Suche = suche,
            LeserKontoId = leserKontoId
        });
        return liste.ToList();
    }
}
