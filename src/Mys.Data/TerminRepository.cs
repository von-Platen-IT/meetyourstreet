using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Termin des oeffentlichen Ortskalenders (datastructure.md Teil 3 § 29; M35).</summary>
public sealed record TerminEintrag
{
    public Guid TerminId { get; set; }
    public Guid BeitragId { get; set; }
    public Guid OrtId { get; set; }
    public string Titel { get; set; } = string.Empty;
    public string? Beschreibung { get; set; }
    public DateTimeOffset BeginnAm { get; set; }
    public DateTimeOffset EndeAm { get; set; }
    public string Zeitzone { get; set; } = string.Empty;
    public bool Ganztaegig { get; set; }
    public bool? Kostenlos { get; set; }
    public string? Veranstalter { get; set; }
    public string Sichtbarkeit { get; set; } = TerminRegeln.SichtbarkeitOeffentlich;
    public string Zustand { get; set; } = TerminRegeln.ZustandGeplant;
    public DateTimeOffset? AbgesagtAm { get; set; }
    public string? AbsageGrund { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset ZuletztGeaendertAm { get; set; }
}

/// <summary>
/// Datenzugriff fuer den oeffentlichen Ortskalender (datastructure.md Teil 3 § 29, § 31; M35).
/// </summary>
public sealed class TerminRepository
{
    private readonly MysDb _db;

    public TerminRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(TerminEintrag eintrag)
    {
        if (!TerminRegeln.IstTitelGueltig(eintrag.Titel))
        {
            throw new ArgumentException("Titel muss 1 bis 200 Zeichen haben.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZeitraumGueltig(eintrag.BeginnAm, eintrag.EndeAm))
        {
            throw new ArgumentException("Das Ende muss nach dem Beginn liegen.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZeitzoneGueltig(eintrag.Zeitzone))
        {
            throw new ArgumentException("Unbekannte Zeitzone.", nameof(eintrag));
        }

        if (!TerminRegeln.IstSichtbarkeitGueltig(eintrag.Sichtbarkeit))
        {
            throw new ArgumentException("Unbekannte Sichtbarkeit.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZustand(eintrag.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(eintrag));
        }

        if (eintrag.ErstelltAm == default)
        {
            eintrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        if (eintrag.ZuletztGeaendertAm == default)
        {
            eintrag.ZuletztGeaendertAm = eintrag.ErstelltAm;
        }

        eintrag.BeginnAm = Zeitpunkt.NachUtc(eintrag.BeginnAm);
        eintrag.EndeAm = Zeitpunkt.NachUtc(eintrag.EndeAm);
        eintrag.AbgesagtAm = Zeitpunkt.NachUtc(eintrag.AbgesagtAm);

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO termin (beitrag_id, ort_id, titel, beschreibung, beginn_am, ende_am,
                                zeitzone, ganztaegig, kostenlos, veranstalter, sichtbarkeit,
                                zustand, abgesagt_am, absage_grund, erstellt_am, zuletzt_geaendert_am)
            VALUES (@BeitragId, @OrtId, @Titel, @Beschreibung, @BeginnAm, @EndeAm,
                    @Zeitzone, @Ganztaegig, @Kostenlos, @Veranstalter, @Sichtbarkeit,
                    @Zustand, @AbgesagtAm, @AbsageGrund, @ErstelltAm, @ZuletztGeaendertAm)
            RETURNING termin_id;
            """, eintrag);
    }

    public async Task<Guid> AnlegenMitTransaktionAsync(
        TerminEintrag eintrag,
        NpgsqlConnection connection,
        NpgsqlTransaction transaction)
    {
        if (!TerminRegeln.IstTitelGueltig(eintrag.Titel))
        {
            throw new ArgumentException("Titel muss 1 bis 200 Zeichen haben.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZeitraumGueltig(eintrag.BeginnAm, eintrag.EndeAm))
        {
            throw new ArgumentException("Das Ende muss nach dem Beginn liegen.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZeitzoneGueltig(eintrag.Zeitzone))
        {
            throw new ArgumentException("Unbekannte Zeitzone.", nameof(eintrag));
        }

        if (!TerminRegeln.IstSichtbarkeitGueltig(eintrag.Sichtbarkeit))
        {
            throw new ArgumentException("Unbekannte Sichtbarkeit.", nameof(eintrag));
        }

        if (!TerminRegeln.IstZustand(eintrag.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(eintrag));
        }

        if (eintrag.ErstelltAm == default)
        {
            eintrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        if (eintrag.ZuletztGeaendertAm == default)
        {
            eintrag.ZuletztGeaendertAm = eintrag.ErstelltAm;
        }

        eintrag.BeginnAm = Zeitpunkt.NachUtc(eintrag.BeginnAm);
        eintrag.EndeAm = Zeitpunkt.NachUtc(eintrag.EndeAm);
        eintrag.AbgesagtAm = Zeitpunkt.NachUtc(eintrag.AbgesagtAm);

        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO termin (beitrag_id, ort_id, titel, beschreibung, beginn_am, ende_am,
                                zeitzone, ganztaegig, kostenlos, veranstalter, sichtbarkeit,
                                zustand, abgesagt_am, absage_grund, erstellt_am, zuletzt_geaendert_am)
            VALUES (@BeitragId, @OrtId, @Titel, @Beschreibung, @BeginnAm, @EndeAm,
                    @Zeitzone, @Ganztaegig, @Kostenlos, @Veranstalter, @Sichtbarkeit,
                    @Zustand, @AbgesagtAm, @AbsageGrund, @ErstelltAm, @ZuletztGeaendertAm)
            RETURNING termin_id;
            """, eintrag, transaction);
    }

    public async Task<TerminEintrag?> LesenAsync(Guid terminId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminEintrag>(
            "SELECT * FROM termin WHERE termin_id = @Id;", new { Id = terminId });
    }

    public async Task<TerminEintrag?> LesenJeBeitragAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminEintrag>(
            "SELECT * FROM termin WHERE beitrag_id = @BeitragId;", new { BeitragId = beitragId });
    }

    /// <summary>
    /// Oeffentliche Termine eines Ortes, die das Fenster ueberlappen
    /// (beginn_am kleiner bisUtc und ende_am groesser vonUtc), naechster Beginn zuerst
    /// (datastructure.md § 29, § 31: beginn_am aufsteigend, dann termin_id).
    /// Gelesen werden nur Termine veroeffentlichter, nicht ausgeblendeter Beitraege;
    /// Sperre und Reichweite wirken wie in <see cref="BeitragRepository.PinnwandAsync"/>
    /// (E-MYS-164).
    /// </summary>
    public async Task<IReadOnlyList<TerminEintrag>> ListeOeffentlicherAsync(
        Guid ortId,
        DateTimeOffset vonUtc,
        DateTimeOffset bisUtc,
        Guid? leserKontoId = null)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<TerminEintrag>(
            """
            SELECT t.* FROM termin t
            JOIN beitrag b ON b.beitrag_id = t.beitrag_id
            WHERE t.ort_id = @OrtId
              AND t.sichtbarkeit = 'oeffentlich'
              AND t.beginn_am < @BisUtc
              AND t.ende_am > @VonUtc
              AND b.zustand = 'veroeffentlicht'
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
              AND (CAST(@LeserKontoId AS uuid) IS NULL
                  OR b.kreis = 'nachbarschaft'
                  OR EXISTS (
                      SELECT 1 FROM konto k
                      WHERE k.konto_id = @LeserKontoId
                        AND (k.ort_id IS NULL OR k.ort_id = b.ort_id)
                  ))
            ORDER BY t.beginn_am ASC, t.termin_id ASC;
            """, new
        {
            OrtId = ortId,
            VonUtc = vonUtc,
            BisUtc = bisUtc,
            LeserKontoId = leserKontoId
        });
        return liste.ToList();
    }

    public async Task<bool> ZustandSetzenAsync(
        Guid terminId,
        string zustand,
        DateTimeOffset? abgesagtAm,
        string? absageGrund)
    {
        if (!TerminRegeln.IstZustand(zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(zustand));
        }

        var jetzt = DateTimeOffset.UtcNow;
        var abgesagt = zustand == TerminRegeln.ZustandAbgesagt
            ? abgesagtAm ?? jetzt
            : abgesagtAm;

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE termin
            SET zustand = @Zustand,
                abgesagt_am = @AbgesagtAm,
                absage_grund = @AbsageGrund,
                zuletzt_geaendert_am = @Jetzt
            WHERE termin_id = @TerminId;
            """, new
        {
            TerminId = terminId,
            Zustand = zustand,
            AbgesagtAm = Zeitpunkt.NachUtc(abgesagt),
            AbsageGrund = absageGrund,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    public async Task<bool> BearbeitenAsync(
        Guid terminId,
        string titel,
        string? beschreibung,
        DateTimeOffset beginnAm,
        DateTimeOffset endeAm,
        string zeitzone,
        bool ganztaegig,
        bool? kostenlos,
        string? veranstalter,
        string sichtbarkeit)
    {
        if (!TerminRegeln.IstTitelGueltig(titel))
        {
            throw new ArgumentException("Titel muss 1 bis 200 Zeichen haben.", nameof(titel));
        }

        if (!TerminRegeln.IstZeitraumGueltig(beginnAm, endeAm))
        {
            throw new ArgumentException("Das Ende muss nach dem Beginn liegen.", nameof(endeAm));
        }

        if (!TerminRegeln.IstZeitzoneGueltig(zeitzone))
        {
            throw new ArgumentException("Unbekannte Zeitzone.", nameof(zeitzone));
        }

        if (!TerminRegeln.IstSichtbarkeitGueltig(sichtbarkeit))
        {
            throw new ArgumentException("Unbekannte Sichtbarkeit.", nameof(sichtbarkeit));
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE termin
            SET titel = @Titel,
                beschreibung = @Beschreibung,
                beginn_am = @BeginnAm,
                ende_am = @EndeAm,
                zeitzone = @Zeitzone,
                ganztaegig = @Ganztaegig,
                kostenlos = @Kostenlos,
                veranstalter = @Veranstalter,
                sichtbarkeit = @Sichtbarkeit,
                zuletzt_geaendert_am = @Jetzt
            WHERE termin_id = @TerminId;
            """, new
        {
            TerminId = terminId,
            Titel = titel,
            Beschreibung = beschreibung,
            BeginnAm = Zeitpunkt.NachUtc(beginnAm),
            EndeAm = Zeitpunkt.NachUtc(endeAm),
            Zeitzone = zeitzone,
            Ganztaegig = ganztaegig,
            Kostenlos = kostenlos,
            Veranstalter = veranstalter,
            Sichtbarkeit = sichtbarkeit,
            Jetzt = DateTimeOffset.UtcNow
        });
        return geaendert > 0;
    }
}
