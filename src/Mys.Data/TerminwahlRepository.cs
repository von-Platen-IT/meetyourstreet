using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Datenzugriff fuer die interne Terminwahl (datastructure.md Teil 4 § 42, § 45; M36).
/// Stimmen bleiben intern; keine automatische Veroeffentlichung.
/// </summary>
public sealed class TerminwahlRepository
{
    private readonly MysDb _db;

    public TerminwahlRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> WahlAnlegenAsync(TerminwahlEintrag eintrag)
    {
        if (eintrag.Zustand is not (TerminwahlRegeln.ZustandOffen
            or TerminwahlRegeln.ZustandBestaetigt
            or TerminwahlRegeln.ZustandVerworfen))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(eintrag));
        }

        if (eintrag.ErstelltAm == default)
        {
            eintrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO terminwahl (initiative_id, zustand, erstellt_am, bestaetigt_am,
                                    gewaehlter_vorschlag_id)
            VALUES (@InitiativeId, @Zustand, @ErstelltAm, @BestaetigtAm, @GewaehlterVorschlagId)
            RETURNING terminwahl_id;
            """, eintrag);
    }

    public async Task<TerminwahlEintrag?> WahlLesenAsync(Guid terminwahlId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminwahlEintrag>(
            "SELECT * FROM terminwahl WHERE terminwahl_id = @Id;", new { Id = terminwahlId });
    }

    /// <summary>
    /// Juengste Wahl einer Initiative (erstellt_am absteigend, dann terminwahl_id absteigend)
    /// oder leer (datastructure.md § 45).
    /// </summary>
    public async Task<TerminwahlEintrag?> WahlZurInitiativeAsync(Guid initiativeId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminwahlEintrag>(
            """
            SELECT * FROM terminwahl
            WHERE initiative_id = @InitiativeId
            ORDER BY erstellt_am DESC, terminwahl_id DESC
            LIMIT 1;
            """, new { InitiativeId = initiativeId });
    }

    public async Task<Guid> VorschlagAnlegenAsync(TerminwahlVorschlagEintrag eintrag)
    {
        if (!TerminwahlRegeln.IstVorschlagGueltig(eintrag.Zeitzone, eintrag.BeginnAm, eintrag.EndeAm))
        {
            throw new ArgumentException("Ungueltiger Vorschlag.", nameof(eintrag));
        }

        if (eintrag.ErstelltAm == default)
        {
            eintrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        eintrag.BeginnAm = Zeitpunkt.NachUtc(eintrag.BeginnAm);
        eintrag.EndeAm = Zeitpunkt.NachUtc(eintrag.EndeAm);

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO terminwahl_vorschlag (terminwahl_id, beginn_am, ende_am, zeitzone, erstellt_am)
            VALUES (@TerminwahlId, @BeginnAm, @EndeAm, @Zeitzone, @ErstelltAm)
            RETURNING vorschlag_id;
            """, eintrag);
    }

    /// <summary>Vorschlaege einer Wahl, beginn_am aufsteigend, dann vorschlag_id aufsteigend.</summary>
    public async Task<IReadOnlyList<TerminwahlVorschlagEintrag>> VorschlaegeAsync(Guid terminwahlId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<TerminwahlVorschlagEintrag>(
            """
            SELECT * FROM terminwahl_vorschlag
            WHERE terminwahl_id = @TerminwahlId
            ORDER BY beginn_am ASC, vorschlag_id ASC;
            """, new { TerminwahlId = terminwahlId });
        return liste.ToList();
    }

    public async Task<TerminwahlVorschlagEintrag?> VorschlagLesenAsync(Guid vorschlagId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminwahlVorschlagEintrag>(
            "SELECT * FROM terminwahl_vorschlag WHERE vorschlag_id = @Id;", new { Id = vorschlagId });
    }

    /// <summary>
    /// Setzt die eigene Stimme je (vorschlag_id, konto_id). Eine erneute Stimme
    /// ueberschreibt die bisherige; gestimmt_am bleibt, geaendert_am wird gesetzt.
    /// </summary>
    public async Task<bool> StimmeSetzenAsync(
        Guid vorschlagId,
        Guid kontoId,
        string stimme,
        DateTimeOffset jetzt)
    {
        if (!TerminwahlRegeln.IstStimmeGueltig(stimme))
        {
            throw new ArgumentException("Unbekannte Stimme.", nameof(stimme));
        }

        using var connection = _db.Oeffne();
        var betroffen = await connection.ExecuteAsync(
            """
            INSERT INTO terminwahl_stimme (vorschlag_id, konto_id, stimme, gestimmt_am, geaendert_am)
            VALUES (@VorschlagId, @KontoId, @Stimme, @Jetzt, NULL)
            ON CONFLICT (vorschlag_id, konto_id)
            DO UPDATE SET stimme = EXCLUDED.stimme, geaendert_am = @Jetzt;
            """, new
        {
            VorschlagId = vorschlagId,
            KontoId = kontoId,
            Stimme = stimme,
            Jetzt = jetzt
        });
        return betroffen > 0;
    }

    /// <summary>Interne Summen je Vorschlag (ja/nein gezaehlt); nur fuer Mitglieder.</summary>
    public async Task<IReadOnlyList<TerminwahlSummeEintrag>> SummenAsync(Guid terminwahlId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<TerminwahlSummeEintrag>(
            """
            SELECT v.vorschlag_id,
                   count(*) FILTER (WHERE s.stimme = 'ja')::int AS ja,
                   count(*) FILTER (WHERE s.stimme = 'nein')::int AS nein
            FROM terminwahl_vorschlag v
            LEFT JOIN terminwahl_stimme s ON s.vorschlag_id = v.vorschlag_id
            WHERE v.terminwahl_id = @TerminwahlId
            GROUP BY v.vorschlag_id
            ORDER BY v.vorschlag_id ASC;
            """, new { TerminwahlId = terminwahlId });
        return liste.ToList();
    }

    /// <summary>Setzt die offene Wahl auf bestaetigt mit gewaehltem Vorschlag.</summary>
    public async Task<bool> BestaetigenAsync(Guid terminwahlId, Guid vorschlagId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE terminwahl
            SET zustand = @Zustand,
                bestaetigt_am = @Jetzt,
                gewaehlter_vorschlag_id = @VorschlagId
            WHERE terminwahl_id = @TerminwahlId AND zustand = @Offen;
            """, new
        {
            TerminwahlId = terminwahlId,
            VorschlagId = vorschlagId,
            Jetzt = jetzt,
            Zustand = TerminwahlRegeln.ZustandBestaetigt,
            Offen = TerminwahlRegeln.ZustandOffen
        });
        return geaendert > 0;
    }

    /// <summary>Setzt die offene Wahl auf verworfen.</summary>
    public async Task<bool> VerwerfenAsync(Guid terminwahlId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE terminwahl
            SET zustand = @Zustand
            WHERE terminwahl_id = @TerminwahlId AND zustand = @Offen;
            """, new
        {
            TerminwahlId = terminwahlId,
            Zustand = TerminwahlRegeln.ZustandVerworfen,
            Offen = TerminwahlRegeln.ZustandOffen
        });
        return geaendert > 0;
    }

    /// <summary>
    /// Legt die getrennte Freigabe an. Bei bereits vorhandenem termin_id (Unique) wird
    /// nicht eingefuegt, sondern die vorhandene Zeile zurueckgegeben; der Vorgang bleibt
    /// idempotent.
    /// </summary>
    public async Task<Guid> FreigabeAnlegenAsync(TerminwahlFreigabeEintrag eintrag)
    {
        if (eintrag.FreigegebenAm == default)
        {
            eintrag.FreigegebenAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        var neu = await connection.ExecuteScalarAsync<Guid?>(
            """
            INSERT INTO termin_freigabe (terminwahl_id, termin_id, freigegeben_am,
                                         freigegeben_von_konto_id, vorschau_bestaetigt_am)
            VALUES (@TerminwahlId, @TerminId, @FreigegebenAm,
                    @FreigegebenVonKontoId, @VorschauBestaetigtAm)
            ON CONFLICT (termin_id) DO NOTHING
            RETURNING freigabe_id;
            """, eintrag);
        if (neu is not null)
        {
            return neu.Value;
        }

        var vorhanden = await connection.ExecuteScalarAsync<Guid>(
            "SELECT freigabe_id FROM termin_freigabe WHERE termin_id = @TerminId;",
            new { eintrag.TerminId });
        return vorhanden;
    }

    /// <summary>Erste Freigabe zur Wahl (nach freigegeben_am), oder leer.</summary>
    public async Task<TerminwahlFreigabeEintrag?> FreigabeZurWahlAsync(Guid terminwahlId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminwahlFreigabeEintrag>(
            """
            SELECT * FROM termin_freigabe
            WHERE terminwahl_id = @TerminwahlId
            ORDER BY freigegeben_am ASC, freigabe_id ASC
            LIMIT 1;
            """, new { TerminwahlId = terminwahlId });
    }

    /// <summary>Freigabe zum Termin, oder leer.</summary>
    public async Task<TerminwahlFreigabeEintrag?> FreigabeZurTerminAsync(Guid terminId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<TerminwahlFreigabeEintrag>(
            "SELECT * FROM termin_freigabe WHERE termin_id = @TerminId;",
            new { TerminId = terminId });
    }
}
