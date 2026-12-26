using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Datenzugriff fuer Initiative und Mitgliedschaft (datastructure.md Teil 4 § 40; M33, M37).
/// </summary>
public sealed class InitiativeRepository
{
    private readonly MysDb _db;
    private readonly GespraechRepository _gespraeche;

    public InitiativeRepository(MysDb db, GespraechRepository gespraeche)
    {
        _db = db;
        _gespraeche = gespraeche;
    }

    public MysDb Db => _db;

    /// <summary>
    /// Legt Initiative, Leitung-Mitgliedschaft und Gruppenraum in einer Transaktion an.
    /// </summary>
    public async Task<Guid> AnlegenAsync(
        InitiativeEintrag initiative,
        InitiativeMitgliedEintrag leitung,
        GespraechEintrag gruppenraum,
        GespraechTeilnehmerEintrag leitungTeilnehmer)
    {
        if (!InitiativeRegeln.IstZustand(initiative.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(initiative));
        }

        if (!InitiativeRegeln.TitelZielGueltig(initiative.Titel, initiative.Ziel))
        {
            throw new ArgumentException("Titel und Ziel duerfen nicht leer sein.", nameof(initiative));
        }

        if (!InitiativeRegeln.IstRolle(leitung.Rolle))
        {
            throw new ArgumentException("Unbekannte Rolle.", nameof(leitung));
        }

        if (initiative.ErstelltAm == default)
        {
            initiative.ErstelltAm = DateTimeOffset.UtcNow;
        }

        if (leitung.GueltigVon == default)
        {
            leitung.GueltigVon = initiative.ErstelltAm;
        }

        if (leitung.BeitrittAm == default)
        {
            leitung.BeitrittAm = leitung.GueltigVon;
        }

        using var connection = _db.Oeffne();
        using var transaction = connection.BeginTransaction();

        var initiativeId = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO initiative (ursprung_beitrag_id, titel, ziel, zustand, leitung_konto_id,
                                   erstellt_am, abgeschlossen_am, geschlossen_am, ergebnis_beitrag_id)
            VALUES (@UrsprungBeitragId, @Titel, @Ziel, @Zustand, @LeitungKontoId,
                    @ErstelltAm, @AbgeschlossenAm, @GeschlossenAm, @ErgebnisBeitragId)
            RETURNING initiative_id;
            """, initiative, transaction);

        leitung.InitiativeId = initiativeId;
        await connection.ExecuteAsync(
            """
            INSERT INTO initiative_mitglied (initiative_id, konto_id, rolle, gueltig_von, gueltig_bis,
                                             ausgetreten_am, beitritt_am)
            VALUES (@InitiativeId, @KontoId, @Rolle, @GueltigVon, @GueltigBis,
                    @AusgetretenAm, @BeitrittAm);
            """, leitung, transaction);

        gruppenraum.InitiativeId = initiativeId;
        var gespraechId = await _gespraeche.AnlegenAsync(gruppenraum, connection, transaction);

        leitungTeilnehmer.GespraechId = gespraechId;
        await _gespraeche.TeilnehmerAnlegenAsync(leitungTeilnehmer, connection, transaction);

        transaction.Commit();
        return initiativeId;
    }

    public async Task<InitiativeEintrag?> LesenAsync(Guid initiativeId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE initiative_id = @Id;", new { Id = initiativeId });
    }

    public async Task<InitiativeEintrag?> ZuUrsprungsbeitragAsync(Guid beitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<InitiativeEintrag>(
            "SELECT * FROM initiative WHERE ursprung_beitrag_id = @Id;", new { Id = beitragId });
    }

    /// <summary>
    /// Aktive und abgeschlossene Initiativen, stabil sortiert
    /// (datastructure.md § 45: erstellt_am absteigend, dann initiative_id).
    /// </summary>
    public async Task<IReadOnlyList<InitiativeEintrag>> ListeAktiverAsync()
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<InitiativeEintrag>(
            """
            SELECT * FROM initiative
            WHERE zustand IN ('aktiv', 'abgeschlossen')
            ORDER BY erstellt_am DESC, initiative_id DESC;
            """);
        return liste.ToList();
    }

    /// <summary>
    /// Legt eine neue Mitgliedschaftszeile mit neuer gueltig_von an; eine zweite aktive
    /// Zeile je (initiative_id, konto_id) wird abgewiesen.
    /// </summary>
    public async Task<bool> MitgliedAnlegenAsync(InitiativeMitgliedEintrag mitglied)
    {
        if (!InitiativeRegeln.IstRolle(mitglied.Rolle))
        {
            throw new ArgumentException("Unbekannte Rolle.", nameof(mitglied));
        }

        if (mitglied.GueltigVon == default)
        {
            mitglied.GueltigVon = DateTimeOffset.UtcNow;
        }

        if (mitglied.BeitrittAm == default)
        {
            mitglied.BeitrittAm = mitglied.GueltigVon;
        }

        using var connection = _db.Oeffne();
        var eingefuegt = await connection.ExecuteAsync(
            """
            INSERT INTO initiative_mitglied (initiative_id, konto_id, rolle, gueltig_von, gueltig_bis,
                                             ausgetreten_am, beitritt_am)
            VALUES (@InitiativeId, @KontoId, @Rolle, @GueltigVon, @GueltigBis,
                    @AusgetretenAm, @BeitrittAm)
            ON CONFLICT (initiative_id, konto_id) WHERE gueltig_bis IS NULL DO NOTHING;
            """, mitglied);
        return eingefuegt > 0;
    }

    public async Task<InitiativeMitgliedEintrag?> AktivesMitgliedAsync(Guid initiativeId, Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<InitiativeMitgliedEintrag>(
            """
            SELECT * FROM initiative_mitglied
            WHERE initiative_id = @InitiativeId AND konto_id = @KontoId AND gueltig_bis IS NULL
            ORDER BY gueltig_von DESC
            LIMIT 1;
            """, new { InitiativeId = initiativeId, KontoId = kontoId });
    }

    public async Task<InitiativeMitgliedEintrag?> MitgliedLesenAsync(
        Guid initiativeId,
        Guid kontoId,
        DateTimeOffset gueltigVon)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<InitiativeMitgliedEintrag>(
            """
            SELECT * FROM initiative_mitglied
            WHERE initiative_id = @InitiativeId AND konto_id = @KontoId AND gueltig_von = @GueltigVon;
            """, new { InitiativeId = initiativeId, KontoId = kontoId, GueltigVon = gueltigVon });
    }

    /// <summary>
    /// Aktive Mitglieder einer Initiative, stabil sortiert
    /// (datastructure.md § 45: beitritt_am aufsteigend, dann konto_id).
    /// </summary>
    public async Task<IReadOnlyList<InitiativeMitgliedEintrag>> MitgliederAsync(Guid initiativeId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<InitiativeMitgliedEintrag>(
            """
            SELECT * FROM initiative_mitglied
            WHERE initiative_id = @InitiativeId AND gueltig_bis IS NULL
            ORDER BY beitritt_am ASC, konto_id ASC;
            """, new { InitiativeId = initiativeId });
        return liste.ToList();
    }

    /// <summary>Setzt gueltig_bis und ausgetreten_am auf die aktive Zeile.</summary>
    public async Task<bool> AustrittAsync(Guid initiativeId, Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE initiative_mitglied
            SET gueltig_bis = @Jetzt, ausgetreten_am = @Jetzt
            WHERE initiative_id = @InitiativeId AND konto_id = @KontoId AND gueltig_bis IS NULL;
            """, new { InitiativeId = initiativeId, KontoId = kontoId, Jetzt = jetzt });
        return geaendert > 0;
    }

    public async Task<bool> ZustandSetzenAsync(
        Guid initiativeId,
        string zustand,
        DateTimeOffset? abgeschlossenAm,
        DateTimeOffset? geschlossenAm,
        Guid? ergebnisBeitragId)
    {
        if (!InitiativeRegeln.IstZustand(zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(zustand));
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE initiative
            SET zustand = @Zustand,
                abgeschlossen_am = @AbgeschlossenAm,
                geschlossen_am = @GeschlossenAm,
                ergebnis_beitrag_id = COALESCE(@ErgebnisBeitragId, ergebnis_beitrag_id)
            WHERE initiative_id = @InitiativeId;
            """, new
        {
            InitiativeId = initiativeId,
            Zustand = zustand,
            AbgeschlossenAm = abgeschlossenAm,
            GeschlossenAm = geschlossenAm,
            ErgebnisBeitragId = ergebnisBeitragId
        });
        return geaendert > 0;
    }

    public async Task<bool> TitelZielSetzenAsync(Guid initiativeId, string titel, string ziel)
    {
        if (!InitiativeRegeln.TitelZielGueltig(titel, ziel))
        {
            throw new ArgumentException("Titel und Ziel duerfen nicht leer sein.");
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE initiative SET titel = @Titel, ziel = @Ziel
            WHERE initiative_id = @InitiativeId;
            """, new { InitiativeId = initiativeId, Titel = titel, Ziel = ziel });
        return geaendert > 0;
    }

    /// <summary>Setzt die Leitung nur auf ein aktives Mitglied (M33).</summary>
    public async Task<bool> LeitungSetzenAsync(Guid initiativeId, Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        using var transaction = connection.BeginTransaction();

        var aktiv = await connection.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1 FROM initiative_mitglied
                WHERE initiative_id = @InitiativeId AND konto_id = @KontoId AND gueltig_bis IS NULL
            );
            """, new { InitiativeId = initiativeId, KontoId = kontoId }, transaction);
        if (!aktiv)
        {
            transaction.Rollback();
            return false;
        }

        await connection.ExecuteAsync(
            """
            UPDATE initiative_mitglied
            SET rolle = @Leitung
            WHERE initiative_id = @InitiativeId AND konto_id = @KontoId AND gueltig_bis IS NULL;
            """, new
        {
            InitiativeId = initiativeId,
            KontoId = kontoId,
            Leitung = InitiativeRegeln.RolleLeitung
        }, transaction);

        await connection.ExecuteAsync(
            """
            UPDATE initiative SET leitung_konto_id = @KontoId
            WHERE initiative_id = @InitiativeId;
            """, new { InitiativeId = initiativeId, KontoId = kontoId }, transaction);

        transaction.Commit();
        return true;
    }

    public async Task<int> AlleMitgliedschaftenBeendenAsync(Guid initiativeId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteAsync(
            """
            UPDATE initiative_mitglied
            SET gueltig_bis = @Jetzt, ausgetreten_am = @Jetzt
            WHERE initiative_id = @InitiativeId AND gueltig_bis IS NULL;
            """, new { InitiativeId = initiativeId, Jetzt = jetzt });
    }

    public async Task<bool> ErgebnisBeitragSetzenAsync(Guid initiativeId, Guid beitragId)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE initiative SET ergebnis_beitrag_id = @BeitragId
            WHERE initiative_id = @InitiativeId;
            """, new { InitiativeId = initiativeId, BeitragId = beitragId });
        return geaendert > 0;
    }

    public async Task<GespraechEintrag?> GruppenraumAsync(Guid initiativeId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<GespraechEintrag>(
            "SELECT * FROM gespraech WHERE initiative_id = @Id;", new { Id = initiativeId });
    }
}
