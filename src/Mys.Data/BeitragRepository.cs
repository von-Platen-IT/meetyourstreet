using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Konflikt beim Anlegen: abweichender Inhalt oder fremdes Konto zum Idempotenzschluessel (409).</summary>
public sealed class BeitragKonfliktException : Exception
{
    public BeitragKonfliktException(string message) : base(message)
    {
    }
}

/// <summary>
/// Verlauf eines Aushangs (E-MYS-55): der Verlaufskopf und die uebrigen veroeffentlichten
/// Beitraege des Verlaufs, chronologisch aufsteigend nach (veroeffentlicht_am, beitrag_id).
/// </summary>
public sealed record BeitragVerlauf(
    BeitragEintrag Kopf,
    IReadOnlyList<BeitragEintrag> Antworten);

public sealed class BeitragRepository
{
    private readonly MysDb _db;

    public BeitragRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Sichert einen Beitrag dauerhaft (E29, datastructure.md § 26).
    /// Derselbe idempotenz_schluessel mit demselben Konto und demselben Inhalt liefert denselben Beitrag;
    /// abweichender Inhalt oder ein anderes Konto ist ein Konflikt.
    /// </summary>
    public async Task<Guid> SichernAsync(BeitragEintrag beitrag)
    {
        if (!BeitragRegeln.IstZustand(beitrag.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(beitrag));
        }

        if (!BeitragRegeln.IstVeroeffentlichungsStatus(beitrag.VeroeffentlichungsStatus))
        {
            throw new ArgumentException("Unbekannter Veroeffentlichungsstatus.", nameof(beitrag));
        }

        if (!BeitragRegeln.IstWiderrufStatus(beitrag.WiderrufStatus))
        {
            throw new ArgumentException("Unbekannter Widerrufsstatus.", nameof(beitrag));
        }

        if (string.IsNullOrWhiteSpace(beitrag.Art))
        {
            throw new ArgumentException("Art fehlt.", nameof(beitrag));
        }

        if (!BeitragRegeln.IstTreffpunktart(beitrag.Treffpunktart))
        {
            throw new ArgumentException("Unbekannte Treffpunktart.", nameof(beitrag));
        }

        if (beitrag.OrtId == Guid.Empty)
        {
            throw new ArgumentException("Ort fehlt.", nameof(beitrag));
        }

        if (BeitragRegeln.BrauchtInhalt(beitrag.Zustand))
        {
            if (beitrag.VerfasserKontoId is null || beitrag.VerfasserKontoId == Guid.Empty)
            {
                throw new ArgumentException("Verfasser fehlt.", nameof(beitrag));
            }

            if (!BeitragRegeln.IstTextGueltig(beitrag.Text))
            {
                throw new ArgumentException("Text muss 10 bis 2000 Zeichen lang sein (M06).", nameof(beitrag));
            }

            if (string.IsNullOrWhiteSpace(beitrag.IdempotenzSchluessel))
            {
                throw new ArgumentException("Idempotenzschluessel fehlt.", nameof(beitrag));
            }
        }

        if (beitrag.ErstelltAm == default)
        {
            beitrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        if (beitrag.ZuletztGeaendertAm == default)
        {
            beitrag.ZuletztGeaendertAm = beitrag.ErstelltAm;
        }

        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        if (string.IsNullOrWhiteSpace(beitrag.Kreis))
        {
            beitrag.Kreis = await KreisAusVoreinstellungAsync(connection, tx, beitrag.VerfasserKontoId);
        }

        if (!string.IsNullOrWhiteSpace(beitrag.IdempotenzSchluessel))
        {
            var vorhanden = await connection.QuerySingleOrDefaultAsync<BeitragEintrag>(
                """
                SELECT * FROM beitrag
                WHERE idempotenz_schluessel = @IdempotenzSchluessel
                  AND zustand NOT IN ('widerrufen', 'geloescht');
                """, new { beitrag.IdempotenzSchluessel }, tx);

            if (vorhanden is not null)
            {
                if (vorhanden.VerfasserKontoId != beitrag.VerfasserKontoId)
                {
                    throw new BeitragKonfliktException("Idempotenzschluessel ist bereits vergeben.");
                }

                if (vorhanden.OrtId != beitrag.OrtId
                    || vorhanden.Art != beitrag.Art
                    || vorhanden.OrtNennung != beitrag.OrtNennung
                    || vorhanden.GeoLat != beitrag.GeoLat
                    || vorhanden.GeoLon != beitrag.GeoLon
                    || vorhanden.ZeitpunktAm != beitrag.ZeitpunktAm
                    || vorhanden.Text != beitrag.Text
                    || vorhanden.ElternbeitragId != beitrag.ElternbeitragId
                    || vorhanden.GruppeId != beitrag.GruppeId
                    || vorhanden.Treffpunktart != beitrag.Treffpunktart)
                {
                    throw new BeitragKonfliktException("Idempotenzschluessel mit abweichendem Inhalt.");
                }

                tx.Commit();
                return vorhanden.BeitragId;
            }

            // IDEMPOTENZ-01: befristeter Nachweis nach Entfernen der Verfasserzuordnung.
            var geschuetzt = await connection.ExecuteScalarAsync<bool>(
                """
                SELECT EXISTS (
                    SELECT 1 FROM anlege_schutz
                    WHERE idempotenz_schluessel = @IdempotenzSchluessel
                      AND gueltig_bis > @Jetzt
                );
                """, new { beitrag.IdempotenzSchluessel, Jetzt = DateTimeOffset.UtcNow }, tx);

            if (geschuetzt)
            {
                throw new BeitragKonfliktException("Idempotenzschluessel ist bereits vergeben.");
            }
        }

        var beitragId = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO beitrag (verfasser_konto_id, ort_id, art, kreis, treffpunktart, ort_nennung, geo_lat, geo_lon,
                                 zeitpunkt_am, text, elternbeitrag_id, gruppe_id,
                                 zustand, veroeffentlichungs_status, veroeffentlicht_am, bearbeitet_am,
                                 widerrufen_am, geloescht_am, rwi_kennung, rwi_adresse,
                                 rwi_veroeffentlicht_am, rwi_widerrufen_am, widerruf_status,
                                 idempotenz_schluessel, erstellt_am, zuletzt_geaendert_am)
            VALUES (@VerfasserKontoId, @OrtId, @Art, @Kreis, @Treffpunktart, @OrtNennung, @GeoLat, @GeoLon,
                    @ZeitpunktAm, @Text, @ElternbeitragId, @GruppeId,
                    @Zustand, @VeroeffentlichungsStatus, @VeroeffentlichtAm, @BearbeitetAm,
                    @WiderrufenAm, @GeloeschtAm, @RwiKennung, @RwiAdresse,
                    @RwiVeroeffentlichtAm, @RwiWiderrufenAm, @WiderrufStatus,
                    @IdempotenzSchluessel, @ErstelltAm, @ZuletztGeaendertAm)
            RETURNING beitrag_id;
            """, beitrag, tx);

        await HashtagsSchreibenAsync(connection, tx, beitragId, beitrag.Text);
        tx.Commit();
        return beitragId;
    }

    /// <summary>
    /// Schreibt die Hashtag-Zeilen eines Beitrags (E-MYS-184, datastructure.md § 59.2):
    /// fehlende Katalogzeilen werden angelegt, vorhandene wiederverwendet; Quelle ist stets
    /// <c>user</c> (KI ist Platzhalter). Laeuft in der Transaktion des Aufrufers.
    /// </summary>
    private static async Task HashtagsSchreibenAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction tx,
        Guid beitragId,
        string? text)
    {
        var tags = HashtagRegeln.AusText(text);
        foreach (var tag in tags)
        {
            var hashtagId = await connection.ExecuteScalarAsync<Guid>(
                """
                WITH eingefuegt AS (
                    INSERT INTO hashtag (tag, angelegt_am)
                    VALUES (@Tag, @Jetzt)
                    ON CONFLICT (tag) DO NOTHING
                    RETURNING hashtag_id
                )
                SELECT hashtag_id FROM eingefuegt
                UNION ALL
                SELECT hashtag_id FROM hashtag WHERE tag = @Tag
                LIMIT 1;
                """, new { Tag = tag, Jetzt = DateTimeOffset.UtcNow }, tx);

            await connection.ExecuteAsync(
                """
                INSERT INTO beitrag_hashtag (beitrag_id, hashtag_id, quelle)
                VALUES (@BeitragId, @HashtagId, 'user')
                ON CONFLICT (beitrag_id, hashtag_id) DO NOTHING;
                """, new { BeitragId = beitragId, HashtagId = hashtagId }, tx);
        }
    }

    /// <summary>
    /// Herkunft der Reichweite (E-MYS-158): der Empfaengerkreis aus den Konto-Voreinstellungen
    /// des Verfassers; fehlt die Voreinstellung oder der Verfasser, gilt 'nachbarschaft'.
    /// </summary>
    private static async Task<string> KreisAusVoreinstellungAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction tx,
        Guid? verfasserKontoId)
    {
        if (verfasserKontoId is null || verfasserKontoId == Guid.Empty)
        {
            return "nachbarschaft";
        }

        var kreis = await connection.ExecuteScalarAsync<string?>(
            "SELECT empfaengerkreis FROM konto_voreinstellung WHERE konto_id = @KontoId;",
            new { KontoId = verfasserKontoId.Value }, tx);
        return string.IsNullOrWhiteSpace(kreis) ? "nachbarschaft" : kreis;
    }

    /// <summary>
    /// Schreibt die erfolgreiche Indexierung fort (E-MYS-13). Nur aus nicht_indexiert/fehlgeschlagen;
    /// bei widerrufen/geloescht bleibt der Beitrag unveraendert (verspaeteter Erfolg verworfen, § 32).
    /// </summary>
    public async Task<bool> IndexierungFortschreibenAsync(
        Guid beitragId,
        string rwiKennung,
        string rwiAdresse,
        DateTimeOffset rwiVeroeffentlichtAm,
        DateTimeOffset jetzt)
    {
        if (string.IsNullOrWhiteSpace(rwiKennung))
        {
            throw new ArgumentException("rwi_kennung fehlt.", nameof(rwiKennung));
        }

        if (string.IsNullOrWhiteSpace(rwiAdresse))
        {
            throw new ArgumentException("rwi_adresse fehlt.", nameof(rwiAdresse));
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET veroeffentlichungs_status = @Status,
                rwi_kennung = @RwiKennung,
                rwi_adresse = @RwiAdresse,
                rwi_veroeffentlicht_am = @RwiVeroeffentlichtAm,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND veroeffentlichungs_status IN ('nicht_indexiert', 'fehlgeschlagen')
              AND zustand NOT IN ('widerrufen', 'geloescht');
            """, new
        {
            BeitragId = beitragId,
            Status = BeitragRegeln.VeroeffentlichungsStatusIndexiert,
            RwiKennung = rwiKennung,
            RwiAdresse = rwiAdresse,
            RwiVeroeffentlichtAm = rwiVeroeffentlichtAm,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    /// <summary>
    /// Schreibt eine fehlgeschlagene Indexierung fort (E-MYS-13). Nur aus nicht_indexiert/fehlgeschlagen;
    /// bei widerrufen/geloescht keine Aenderung.
    /// </summary>
    public async Task<bool> IndexierungFehlgeschlagenAsync(Guid beitragId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET veroeffentlichungs_status = @Status,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND veroeffentlichungs_status IN ('nicht_indexiert', 'fehlgeschlagen')
              AND zustand NOT IN ('widerrufen', 'geloescht');
            """, new
        {
            BeitragId = beitragId,
            Status = BeitragRegeln.VeroeffentlichungsStatusFehlgeschlagen,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    /// <summary>
    /// Veroeffentlicht einen indexierten Beitrag in mys (E29, datastructure.md § 30-32).
    /// Nur aus entwurf/unveroeffentlicht mit veroeffentlichungs_status = indexiert; bei
    /// widerrufen/geloescht keine Aenderung. Ein bereits veroeffentlichter Beitrag bleibt unveraendert.
    /// </summary>
    public async Task<bool> VeroeffentlichenAsync(
        Guid beitragId,
        DateTimeOffset veroeffentlichtAm,
        DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET zustand = @Zustand,
                veroeffentlichungs_status = @Status,
                veroeffentlicht_am = @VeroeffentlichtAm,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND veroeffentlichungs_status = @Indexiert
              AND zustand IN ('entwurf', 'unveroeffentlicht');
            """, new
        {
            BeitragId = beitragId,
            Zustand = BeitragRegeln.ZustandVeroeffentlicht,
            Status = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht,
            Indexiert = BeitragRegeln.VeroeffentlichungsStatusIndexiert,
            VeroeffentlichtAm = veroeffentlichtAm,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    /// <summary>
    /// Schreibt das Widerrufsergebnis fort (E-MYS-16, datastructure.md § 30-32).
    /// Bei bestaetigt werden widerruf_status = bestaetigt und rwi_widerrufen_am gesetzt;
    /// bei fehlgeschlagen/nicht_erforderlich nur widerruf_status. Ein bereits bestaetigter
    /// Widerruf bleibt unveraendert (idempotent).
    /// </summary>
    public async Task<bool> WiderrufFortschreibenAsync(Guid beitragId, string widerrufStatus, DateTimeOffset jetzt)
    {
        if (!BeitragRegeln.IstWiderrufStatus(widerrufStatus))
        {
            throw new ArgumentException("Unbekannter Widerrufsstatus.", nameof(widerrufStatus));
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET widerruf_status = @WiderrufStatus,
                rwi_widerrufen_am = CASE WHEN @WiderrufStatus = @Bestaetigt THEN @Jetzt ELSE rwi_widerrufen_am END,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND widerruf_status <> @Bestaetigt;
            """, new
        {
            BeitragId = beitragId,
            WiderrufStatus = widerrufStatus,
            Bestaetigt = BeitragRegeln.WiderrufStatusBestaetigt,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    public async Task<BeitragEintrag?> LesenAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<BeitragEintrag>(
            "SELECT * FROM beitrag WHERE beitrag_id = @BeitragId;", new { BeitragId = beitragId });
    }

    /// <summary>
    /// Liest die Hashtags eines Beitrags aufsteigend (MYS-13-02A, datastructure.md § 59.2).
    /// <see cref="LesenAsync"/> arbeitet mit <c>SELECT *</c>; dort bleibt <c>Hashtags</c> leer.
    /// </summary>
    public async Task<IReadOnlyList<string>> HashtagsLesenAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        var tags = await connection.QueryAsync<string>(
            """
            SELECT h.tag
            FROM beitrag_hashtag bh
            JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
            WHERE bh.beitrag_id = @BeitragId
            ORDER BY h.tag ASC;
            """, new { BeitragId = beitragId });
        return tags.AsList();
    }

    /// <summary>
    /// Liest den ganzen Verlauf eines Aushangs (E-MYS-55, M07/M08): geht ueber
    /// <c>elternbeitrag_id</c> bis zum obersten Vorfahren (Verlaufskopf) hoch und liefert den
    /// Kopf samt allen veroeffentlichten Nachfahren, chronologisch aufsteigend nach
    /// (veroeffentlicht_am, beitrag_id). Moderations- und Sperrfilter wie in
    /// <see cref="PinnwandAsync"/>; ausgeblendete Zwischenknoten werden weiter durchlaufen,
    /// damit Antworten unter einer entfernten Antwort erhalten bleiben. Ist der Kopf nicht
    /// veroeffentlicht, ausgeblendet oder unbekannt, ist das Ergebnis <c>null</c>.
    /// </summary>
    public async Task<BeitragVerlauf?> VerlaufAsync(Guid beitragId, Guid? leserKontoId = null)
    {
        using var connection = _db.Oeffne();

        var kopfId = await connection.QuerySingleOrDefaultAsync<Guid?>(
            """
            WITH RECURSIVE kette AS (
                SELECT beitrag_id, elternbeitrag_id, 0 AS tiefe
                FROM beitrag
                WHERE beitrag_id = @BeitragId
                UNION ALL
                SELECT b.beitrag_id, b.elternbeitrag_id, k.tiefe + 1
                FROM beitrag b
                JOIN kette k ON b.beitrag_id = k.elternbeitrag_id
                WHERE k.tiefe < 1000
            )
            SELECT beitrag_id FROM kette ORDER BY tiefe DESC LIMIT 1;
            """, new { BeitragId = beitragId });

        if (kopfId is null)
        {
            return null;
        }

        var zeilen = await connection.QueryAsync<BeitragEintrag>(
            """
            WITH RECURSIVE verlauf AS (
                SELECT b.* FROM beitrag b WHERE b.beitrag_id = @KopfId
                UNION ALL
                SELECT b.* FROM beitrag b
                JOIN verlauf v ON b.elternbeitrag_id = v.beitrag_id
            )
            SELECT verlauf.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = verlauf.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = verlauf.beitrag_id) AS hashtags
            FROM verlauf
            WHERE zustand = 'veroeffentlicht'
              AND NOT EXISTS (
                  SELECT 1 FROM moderationsentscheidung me
                  JOIN meldung m ON m.meldung_id = me.meldung_id
                  WHERE me.entscheidung = 'ausblenden'
                    AND me.gueltig_bis IS NULL
                    AND m.ziel_art = 'beitrag'
                    AND m.ziel_id = verlauf.beitrag_id
              )
              AND (CAST(@LeserKontoId AS uuid) IS NULL OR NOT EXISTS (
                  SELECT 1 FROM sperre s
                  WHERE s.sperrer_konto_id = @LeserKontoId
                    AND s.gesperrtes_konto_id = verlauf.verfasser_konto_id
                    AND s.gueltig_bis IS NULL
              ))
            ORDER BY veroeffentlicht_am ASC, beitrag_id ASC;
            """, new { KopfId = kopfId.Value, LeserKontoId = leserKontoId });

        var liste = zeilen.AsList();
        var kopf = liste.FirstOrDefault(z => z.BeitragId == kopfId.Value);
        if (kopf is null)
        {
            return null;
        }

        var antworten = liste.Where(z => z.BeitragId != kopfId.Value).ToList();
        return new BeitragVerlauf(kopf, antworten);
    }

    /// <summary>
    /// Offene Veroeffentlichungen fuer den Abgleichlauf (datastructure.md § 32, E-MYS-17):
    /// zustand unveroeffentlicht/veroeffentlicht mit offenem veroeffentlichungs_status,
    /// aelteste zuerst. Entwurf, widerrufen und geloescht sind ausgeschlossen.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> OffeneVeroeffentlichungenAsync(int limit)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var ids = await connection.QueryAsync<Guid>(
            """
            SELECT beitrag_id FROM beitrag
            WHERE zustand IN ('unveroeffentlicht', 'veroeffentlicht')
              AND veroeffentlichungs_status IN ('nicht_indexiert', 'indexiert', 'fehlgeschlagen')
            ORDER BY zuletzt_geaendert_am ASC, beitrag_id ASC
            LIMIT @Limit;
            """, new { Limit = limit });
        return ids.AsList();
    }

    /// <summary>
    /// Ausstehende Widerrufe fuer den Abgleichlauf (datastructure.md § 32, E-MYS-18):
    /// widerruf_status ausstehend/fehlgeschlagen, auch ohne verfasser_konto_id,
    /// aelteste zuerst.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> AusstehendeWiderrufeAsync(int limit)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var ids = await connection.QueryAsync<Guid>(
            """
            SELECT beitrag_id FROM beitrag
            WHERE widerruf_status IN ('ausstehend', 'fehlgeschlagen')
            ORDER BY zuletzt_geaendert_am ASC, beitrag_id ASC
            LIMIT @Limit;
            """, new { Limit = limit });
        return ids.AsList();
    }

    /// <summary>
    /// Pinnwand eines Ortes: nur veroeffentlichte Beitraege, neueste zuerst (M05).
    /// Keyset-Pagination ueber (veroeffentlicht_am, beitrag_id), kein Offset.
    /// Ausblenden im gemeinsamen Raum (M25, M26; E-MYS-26): ein Beitrag fehlt, wenn die
    /// lesende Person den Verfasser blockiert hat oder eine aktive Moderationsentscheidung
    /// ausblenden vorliegt. Gäste (leserKontoId = null) erhalten nur die moderative Ausblendung.
    /// Filter (M12, M13; E-MYS-52): <paramref name="arten"/> schraenkt auf die genannten Arten
    /// ein (leer/null = alle), <paramref name="von"/> ist einschliesslich, <paramref name="bis"/>
    /// ausschliesslich (halboffen). Alle Filter wirken als UND.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> PinnwandAsync(
        Guid ortId,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        int limit,
        Guid? leserKontoId = null,
        IReadOnlyList<string>? arten = null,
        DateTimeOffset? von = null,
        DateTimeOffset? bis = null)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var artenArray = arten is { Count: > 0 } ? arten.ToArray() : null;

        using var connection = _db.Oeffne();

        if (vorVeroeffentlichtAm is null || vorBeitragId is null)
        {
            var erste = await connection.QueryAsync<BeitragEintrag>(
                """
                SELECT b.*,
                       (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                       (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                        FROM beitrag_hashtag bh
                        JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                        WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
                FROM beitrag b
                WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht'
                  AND b.gruppe_id IS NULL
                  AND (CAST(@Arten AS text[]) IS NULL OR b.art = ANY(@Arten))
                  AND (CAST(@Von AS timestamptz) IS NULL OR b.veroeffentlicht_am >= @Von)
                  AND (CAST(@Bis AS timestamptz) IS NULL OR b.veroeffentlicht_am < @Bis)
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
                  -- Reichweite (E-MYS-158): angemeldetes Konto sieht in einem fremden Ort nur
                  -- nachbarschaft-Beitraege; eigener Heimatort, Konten ohne ort_id und Gaeste
                  -- bleiben ungefiltert. Kein Zugriffsschutz — die Adresse bleibt offen.
                  AND (CAST(@LeserKontoId AS uuid) IS NULL
                      OR b.kreis = 'nachbarschaft'
                      OR EXISTS (
                          SELECT 1 FROM konto k
                          WHERE k.konto_id = @LeserKontoId
                            AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                      ))
                ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
                LIMIT @Limit;
                """, new
            {
                OrtId = ortId,
                Limit = limit,
                LeserKontoId = leserKontoId,
                Arten = artenArray,
                Von = von,
                Bis = bis
            });
            return erste.AsList();
        }

        var naechste = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht'
              AND b.gruppe_id IS NULL
              AND (b.veroeffentlicht_am, b.beitrag_id) < (@VorAm, @VorId)
              AND (CAST(@Arten AS text[]) IS NULL OR b.art = ANY(@Arten))
              AND (CAST(@Von AS timestamptz) IS NULL OR b.veroeffentlicht_am >= @Von)
              AND (CAST(@Bis AS timestamptz) IS NULL OR b.veroeffentlicht_am < @Bis)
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
              -- Reichweite (E-MYS-158): angemeldetes Konto sieht in einem fremden Ort nur
              -- nachbarschaft-Beitraege; eigener Heimatort, Konten ohne ort_id und Gaeste
              -- bleiben ungefiltert. Kein Zugriffsschutz — die Adresse bleibt offen.
              AND (CAST(@LeserKontoId AS uuid) IS NULL
                  OR b.kreis = 'nachbarschaft'
                  OR EXISTS (
                      SELECT 1 FROM konto k
                      WHERE k.konto_id = @LeserKontoId
                        AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                  ))
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
            LIMIT @Limit;
            """, new
            {
                OrtId = ortId,
                VorAm = vorVeroeffentlichtAm,
                VorId = vorBeitragId,
                Limit = limit,
                LeserKontoId = leserKontoId,
                Arten = artenArray,
                Von = von,
                Bis = bis
            });
        return naechste.AsList();
    }

    /// <summary>
    /// Relevanzliste des Ortstreffpunkts (MYS-13-05, E-MYS-181, uistructure.md A14): dieselben
    /// Filter und Sichtbarkeitsregeln wie <see cref="PinnwandAsync"/>, aber vier feste Stufen:
    /// (1) Beitraege der letzten 24 Stunden zuerst, (2) Lesungen absteigend, (3) Verbundenheit
    /// des Verfassers absteigend (<c>LEFT JOIN konto_verbundenheit</c>, <c>COALESCE(…, 0)</c>),
    /// (4) <c>veroeffentlicht_am</c> absteigend, zuletzt <c>beitrag_id</c> absteigend. Keine
    /// Zufallskomponente, keine Gewichtung. Seitenweise ueber <c>LIMIT</c>/<c>OFFSET</c>
    /// (<paramref name="offset"/> = Zeilenoffset der Seite); der Aufrufer liest <c>limit + 1</c>
    /// Zeilen fuer <c>hatMehr</c>.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> RelevanzAsync(
        Guid ortId,
        int offset,
        int limit,
        Guid? leserKontoId = null,
        IReadOnlyList<string>? arten = null,
        DateTimeOffset? von = null,
        DateTimeOffset? bis = null,
        DateTimeOffset? jetzt = null)
    {
        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var artenArray = arten is { Count: > 0 } ? arten.ToArray() : null;
        var jetztWert = jetzt ?? DateTimeOffset.UtcNow;

        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            LEFT JOIN konto_verbundenheit kv ON kv.konto_id = b.verfasser_konto_id
            WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht'
              AND b.gruppe_id IS NULL
              AND (CAST(@Arten AS text[]) IS NULL OR b.art = ANY(@Arten))
              AND (CAST(@Von AS timestamptz) IS NULL OR b.veroeffentlicht_am >= @Von)
              AND (CAST(@Bis AS timestamptz) IS NULL OR b.veroeffentlicht_am < @Bis)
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
              -- Reichweite (E-MYS-158): wie in PinnwandAsync.
              AND (CAST(@LeserKontoId AS uuid) IS NULL
                  OR b.kreis = 'nachbarschaft'
                  OR EXISTS (
                      SELECT 1 FROM konto k
                      WHERE k.konto_id = @LeserKontoId
                        AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                  ))
            ORDER BY (b.veroeffentlicht_am >= @Jetzt - interval '24 hours') DESC,
                     lesungen DESC,
                     COALESCE(kv.verbindungen, 0) DESC,
                     b.veroeffentlicht_am DESC,
                     b.beitrag_id DESC
            LIMIT @Limit OFFSET @Offset;
            """, new
        {
            OrtId = ortId,
            Limit = limit,
            Offset = offset,
            LeserKontoId = leserKontoId,
            Arten = artenArray,
            Von = von,
            Bis = bis,
            Jetzt = jetztWert
        });
        return zeilen.AsList();
    }

    /// <summary>
    /// Stichwortsuche in der eigenen Ablage (M18, README § 7.2; E-MYS-90): nur veroeffentlichte
    /// Beitraege des Ortes, Teilzeichenkette im Text ohne Beachtung der Gross-/Kleinschreibung,
    /// neueste zuerst (dieselbe feste Sortierung wie die Pinnwand), hoechstens <paramref name="limit"/>
    /// Treffer. <paramref name="von"/> ist einschliesslich, <paramref name="bis"/> ausschliesslich
    /// (wie die Pinnwand). Moderations- und Sperrfilter wie in <see cref="PinnwandAsync"/>.
    /// Kein RWI-Aufruf, kein Entwurf, kein widerrufener oder geloeschter Beitrag.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> SucheAsync(
        Guid ortId,
        string suchbegriff,
        DateTimeOffset? von,
        DateTimeOffset? bis,
        int limit,
        Guid? leserKontoId = null)
    {
        if (string.IsNullOrWhiteSpace(suchbegriff))
        {
            throw new ArgumentException("Suchbegriff fehlt.", nameof(suchbegriff));
        }

        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var muster = "%"
            + suchbegriff.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")
            + "%";

        using var connection = _db.Oeffne();
        var treffer = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            WHERE b.ort_id = @OrtId AND b.zustand = 'veroeffentlicht'
              AND b.gruppe_id IS NULL
              AND b.text ILIKE @Muster ESCAPE '\'
              AND (CAST(@Von AS timestamptz) IS NULL OR b.veroeffentlicht_am >= @Von)
              AND (CAST(@Bis AS timestamptz) IS NULL OR b.veroeffentlicht_am < @Bis)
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
              -- Reichweite (E-MYS-158): angemeldetes Konto sieht in einem fremden Ort nur
              -- nachbarschaft-Beitraege; eigener Heimatort, Konten ohne ort_id und Gaeste
              -- bleiben ungefiltert. Kein Zugriffsschutz — die Adresse bleibt offen.
              AND (CAST(@LeserKontoId AS uuid) IS NULL
                  OR b.kreis = 'nachbarschaft'
                  OR EXISTS (
                      SELECT 1 FROM konto k
                      WHERE k.konto_id = @LeserKontoId
                        AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                  ))
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
            LIMIT @Limit;
            """, new
        {
            OrtId = ortId,
            Muster = muster,
            Von = von,
            Bis = bis,
            Limit = limit,
            LeserKontoId = leserKontoId
        });
        return treffer.AsList();
    }

    /// <summary>
    /// Thementreffpunkt (MYS-13-03, E-MYS-184, uistructure.md A15): veroeffentlichte Beitraege
    /// mit dem normierten Tag <paramref name="tag"/>, neueste zuerst (dieselbe feste Sortierung
    /// wie die Pinnwand). <paramref name="ortId"/> ist der Ortsfilter; <c>null</c> bedeutet
    /// ortsuebergreifend (dann entfaellt auch die Reichweitenpruefung E-MYS-158). Ausblendung
    /// und Sperre gelten immer. Keyset ueber (veroeffentlicht_am, beitrag_id), kein Offset.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> ThemenAsync(
        string tag,
        Guid? ortId,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        int limit,
        Guid? leserKontoId = null)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            throw new ArgumentException("Tag fehlt.", nameof(tag));
        }

        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var treffer = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h2.tag ORDER BY h2.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh2
                    JOIN hashtag h2 ON h2.hashtag_id = bh2.hashtag_id
                    WHERE bh2.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            JOIN beitrag_hashtag bh ON bh.beitrag_id = b.beitrag_id
            JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
            WHERE h.tag = @Tag
              AND b.zustand = 'veroeffentlicht'
              AND b.gruppe_id IS NULL
              AND (CAST(@OrtId AS uuid) IS NULL OR b.ort_id = @OrtId)
              AND (CAST(@VorAm AS timestamptz) IS NULL
                   OR (b.veroeffentlicht_am, b.beitrag_id) < (@VorAm, @VorId))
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
              -- Reichweite (E-MYS-158) nur bei gesetztem Ortsfilter: angemeldetes Konto sieht
              -- in einem fremden Ort nur nachbarschaft-Beitraege; eigener Heimatort, Konten
              -- ohne ort_id und Gaeste bleiben ungefiltert.
              AND (CAST(@OrtId AS uuid) IS NULL
                  OR CAST(@LeserKontoId AS uuid) IS NULL
                  OR b.kreis = 'nachbarschaft'
                  OR EXISTS (
                      SELECT 1 FROM konto k
                      WHERE k.konto_id = @LeserKontoId
                        AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                  ))
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
            LIMIT @Limit;
            """, new
        {
            Tag = tag,
            OrtId = ortId,
            VorAm = vorVeroeffentlichtAm,
            VorId = vorBeitragId,
            Limit = limit,
            LeserKontoId = leserKontoId
        });
        return treffer.AsList();
    }

    /// <summary>
    /// Persoenlicher Treffpunkt (MYS-13-04, E-MYS-182/183, uistructure.md A13): veroeffentlichte
    /// Beitraege des Kontos <paramref name="kontoId"/> mit <c>treffpunktart = 'persoenlich_und_ort'</c>
    /// (Verlautbarungen <c>nur_ort</c> erscheinen hier nicht), neueste zuerst. Ausblendung und
    /// Sperre gelten immer; keine Reichweitenpruefung (E-MYS-158), weil A13 keinen Ortsbezug des
    /// Lesers hat. Keyset ueber (veroeffentlicht_am, beitrag_id), kein Offset.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> PersonenBeitraegeAsync(
        Guid kontoId,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        int limit,
        Guid? leserKontoId = null)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var treffer = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            WHERE b.verfasser_konto_id = @KontoId
              AND b.zustand = 'veroeffentlicht'
              AND b.gruppe_id IS NULL
              AND b.treffpunktart = 'persoenlich_und_ort'
              AND (CAST(@VorAm AS timestamptz) IS NULL
                   OR (b.veroeffentlicht_am, b.beitrag_id) < (@VorAm, @VorId))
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
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
            LIMIT @Limit;
            """, new
        {
            KontoId = kontoId,
            VorAm = vorVeroeffentlichtAm,
            VorId = vorBeitragId,
            Limit = limit,
            LeserKontoId = leserKontoId
        });
        return treffer.AsList();
    }

    /// <summary>
    /// Gruppentreffpunkt (MYS-13-06, uistructure.md A16): veroeffentlichte Beitraege der Gruppe
    /// <paramref name="gruppeId"/>, dieselbe Zeilenform und derselbe Keyset-Weg wie
    /// <see cref="PinnwandAsync"/> (neueste zuerst, Ausblendung und Sperre wie dort). Keine
    /// Reichweitenpruefung (E-MYS-158), weil der Gruppenbeitrag nur im Gruppentreffpunkt erscheint.
    /// </summary>
    public async Task<IReadOnlyList<BeitragEintrag>> GruppenBeitraegeAsync(
        Guid gruppeId,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        int limit,
        Guid? leserKontoId = null)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var treffer = await connection.QueryAsync<BeitragEintrag>(
            """
            SELECT b.*,
                   (SELECT COUNT(*) FROM beitrag_lesung bl WHERE bl.beitrag_id = b.beitrag_id) AS lesungen,
                   (SELECT COALESCE(array_agg(h.tag ORDER BY h.tag), ARRAY[]::text[])
                    FROM beitrag_hashtag bh
                    JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
                    WHERE bh.beitrag_id = b.beitrag_id) AS hashtags
            FROM beitrag b
            WHERE b.gruppe_id = @GruppeId
              AND b.zustand = 'veroeffentlicht'
              AND (CAST(@VorAm AS timestamptz) IS NULL
                   OR (b.veroeffentlicht_am, b.beitrag_id) < (@VorAm, @VorId))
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
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC
            LIMIT @Limit;
            """, new
        {
            GruppeId = gruppeId,
            VorAm = vorVeroeffentlichtAm,
            VorId = vorBeitragId,
            Limit = limit,
            LeserKontoId = leserKontoId
        });
        return treffer.AsList();
    }

    /// <summary>
    /// Setzt den Zustand nach den Uebergaengen aus datastructure.md § 30.
    /// Bei widerrufen/geloescht werden Text und Verfasserzuordnung geleert (M09, ZM5).
    /// </summary>
    public async Task ZustandSetzenAsync(Guid beitragId, string neuerZustand, DateTimeOffset jetzt)
    {
        if (!BeitragRegeln.IstZustand(neuerZustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(neuerZustand));
        }

        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        var beitrag = await connection.QuerySingleOrDefaultAsync<BeitragEintrag>(
            "SELECT * FROM beitrag WHERE beitrag_id = @BeitragId FOR UPDATE;",
            new { BeitragId = beitragId }, tx);

        if (beitrag is null)
        {
            throw new InvalidOperationException("Beitrag nicht gefunden.");
        }

        if (!BeitragRegeln.IstUebergangErlaubt(beitrag.Zustand, neuerZustand))
        {
            throw new InvalidOperationException(
                $"Unerlaubter Zustandsuebergang von '{beitrag.Zustand}' nach '{neuerZustand}'.");
        }

        var text = beitrag.Text;
        var verfasser = beitrag.VerfasserKontoId;
        var widerrufenAm = beitrag.WiderrufenAm;
        var geloeschtAm = beitrag.GeloeschtAm;
        var veroeffentlichtAm = beitrag.VeroeffentlichtAm;
        var veroeffentlichungsStatus = beitrag.VeroeffentlichungsStatus;
        var widerrufStatus = beitrag.WiderrufStatus;
        var idempotenz = beitrag.IdempotenzSchluessel;

        if (neuerZustand == BeitragRegeln.ZustandVeroeffentlicht)
        {
            veroeffentlichtAm ??= jetzt;
            veroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht;
        }
        else if (neuerZustand == BeitragRegeln.ZustandWiderrufen)
        {
            text = null;
            verfasser = null;
            widerrufenAm = jetzt;
            widerrufStatus = BeitragRegeln.WiderrufStatusAusstehend;
            idempotenz = null;
        }
        else if (neuerZustand == BeitragRegeln.ZustandGeloescht)
        {
            text = null;
            verfasser = null;
            geloeschtAm = jetzt;
            idempotenz = null;
            if (!string.IsNullOrEmpty(beitrag.RwiKennung)
                && widerrufStatus == BeitragRegeln.WiderrufStatusNichtErforderlich)
            {
                widerrufStatus = BeitragRegeln.WiderrufStatusAusstehend;
            }
        }

        await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET zustand = @Zustand,
                text = @Text,
                verfasser_konto_id = @VerfasserKontoId,
                widerrufen_am = @WiderrufenAm,
                geloescht_am = @GeloeschtAm,
                veroeffentlicht_am = @VeroeffentlichtAm,
                veroeffentlichungs_status = @VeroeffentlichungsStatus,
                widerruf_status = @WiderrufStatus,
                idempotenz_schluessel = @IdempotenzSchluessel,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId;
            """, new
        {
            BeitragId = beitragId,
            Zustand = neuerZustand,
            Text = text,
            VerfasserKontoId = verfasser,
            WiderrufenAm = widerrufenAm,
            GeloeschtAm = geloeschtAm,
            VeroeffentlichtAm = veroeffentlichtAm,
            VeroeffentlichungsStatus = veroeffentlichungsStatus,
            WiderrufStatus = widerrufStatus,
            IdempotenzSchluessel = idempotenz,
            Jetzt = jetzt
        }, tx);

        tx.Commit();
    }

    /// <summary>
    /// Loescht einen Beitrag (M09, ZM5, IDEMPOTENZ-01): Widerruf mit Entfernen von Text und
    /// Verfasserzuordnung, befristeter Idempotenz-Nachweis in anlege_schutz (24 Stunden).
    /// In einer Transaktion. Bereits widerrufen/geloescht bleibt unveraendert (idempotent).
    /// </summary>
    public async Task<bool> LoeschenAsync(Guid beitragId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        var beitrag = await connection.QuerySingleOrDefaultAsync<BeitragEintrag>(
            "SELECT * FROM beitrag WHERE beitrag_id = @BeitragId FOR UPDATE;",
            new { BeitragId = beitragId }, tx);

        if (beitrag is null)
        {
            return false;
        }

        if (beitrag.Zustand is BeitragRegeln.ZustandWiderrufen or BeitragRegeln.ZustandGeloescht)
        {
            tx.Commit();
            return true;
        }

        if (!string.IsNullOrWhiteSpace(beitrag.IdempotenzSchluessel))
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO anlege_schutz (idempotenz_schluessel, gueltig_bis)
                VALUES (@Schluessel, @GueltigBis)
                ON CONFLICT (idempotenz_schluessel)
                DO UPDATE SET gueltig_bis = EXCLUDED.gueltig_bis;
                """, new
            {
                Schluessel = beitrag.IdempotenzSchluessel,
                GueltigBis = jetzt.AddHours(24)
            }, tx);
        }

        var widerrufStatus = string.IsNullOrWhiteSpace(beitrag.RwiKennung)
            ? BeitragRegeln.WiderrufStatusNichtErforderlich
            : BeitragRegeln.WiderrufStatusAusstehend;

        // E-MYS-164: das Loeschen nimmt den Termin mit (Titel und Beschreibung verschwinden).
        await connection.ExecuteAsync(
            "DELETE FROM termin WHERE beitrag_id = @BeitragId;",
            new { BeitragId = beitragId }, tx);

        await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET zustand = @Zustand,
                text = NULL,
                verfasser_konto_id = NULL,
                widerrufen_am = @Jetzt,
                widerruf_status = @WiderrufStatus,
                idempotenz_schluessel = NULL,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId;
            """, new
        {
            BeitragId = beitragId,
            Zustand = BeitragRegeln.ZustandWiderrufen,
            Jetzt = jetzt,
            WiderrufStatus = widerrufStatus
        }, tx);

        tx.Commit();
        return true;
    }

    /// <summary>
    /// Aendert Text, Art, Ortsangabe und Zeit eines eigenen, nicht widerrufenen/geloeschten
    /// Beitrags (E-MYS-40, E-MYS-139). Setzt bearbeitet_am und zuletzt_geaendert_am.
    /// Rueckgabe true, wenn eine Zeile geaendert wurde.
    /// </summary>
    public async Task<bool> BearbeitenAsync(
        Guid beitragId,
        Guid verfasserKontoId,
        string text,
        string art,
        string? ortNennung,
        double? geoLat,
        double? geoLon,
        DateTimeOffset? zeitpunktAm,
        DateTimeOffset jetzt,
        string? kreis = null)
    {
        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE beitrag
            SET text = @Text,
                art = @Art,
                ort_nennung = @OrtNennung,
                geo_lat = @GeoLat,
                geo_lon = @GeoLon,
                zeitpunkt_am = @ZeitpunktAm,
                kreis = COALESCE(@Kreis, kreis),
                bearbeitet_am = @Jetzt,
                zuletzt_geaendert_am = @Jetzt
            WHERE beitrag_id = @BeitragId
              AND verfasser_konto_id = @VerfasserKontoId
              AND zustand NOT IN ('widerrufen', 'geloescht');
            """, new
        {
            BeitragId = beitragId,
            VerfasserKontoId = verfasserKontoId,
            Text = text,
            Art = art,
            OrtNennung = ortNennung,
            GeoLat = geoLat,
            GeoLon = geoLon,
            ZeitpunktAm = zeitpunktAm,
            Jetzt = jetzt,
            Kreis = kreis
        }, tx);

        if (geaendert > 0)
        {
            // Hashtag-Zeilen neu schreiben (E-MYS-184): alte Zeilen loeschen, neue einfuegen.
            // Der Katalog in hashtag bleibt stehen.
            await connection.ExecuteAsync(
                "DELETE FROM beitrag_hashtag WHERE beitrag_id = @BeitragId;",
                new { BeitragId = beitragId }, tx);
            await HashtagsSchreibenAsync(connection, tx, beitragId, text);
        }

        tx.Commit();
        return geaendert > 0;
    }

    /// <summary>
    /// Vermerkt eine Lesung (E-MYS-180, datastructure.md § 59.3): je Konto und Beitrag eine
    /// Zeile, Wiederholung ohne zweite Zeile. Der eigene Beitrag wird vom Aufrufer abgefangen.
    /// </summary>
    public async Task LesungVermerkenAsync(Guid beitragId, Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            INSERT INTO beitrag_lesung (beitrag_id, konto_id, gelesen_am)
            VALUES (@BeitragId, @KontoId, @Jetzt)
            ON CONFLICT (beitrag_id, konto_id) DO NOTHING;
            """, new { BeitragId = beitragId, KontoId = kontoId, Jetzt = jetzt });
    }

    /// <summary>
    /// Entfernt abgelaufene Idempotenz-Nachweise (gueltig_bis kleiner oder gleich jetzt, IDEMPOTENZ-01).
    /// </summary>
    public async Task<int> AnlegeSchutzBereinigenAsync(DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteAsync(
            "DELETE FROM anlege_schutz WHERE gueltig_bis <= @Jetzt;",
            new { Jetzt = jetzt });
    }
}
