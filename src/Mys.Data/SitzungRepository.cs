using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class SitzungRepository
{
    private readonly MysDb _db;

    public SitzungRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>Legt eine Sitzung an; gespeichert wird nur der Hash des Sitzungsschluessels.</summary>
    public async Task<SitzungEintrag> AnlegenAsync(
        Guid kontoId,
        string schluessel,
        string? geraetKennung,
        DateTimeOffset gueltigBis,
        DateTimeOffset? erstelltAm = null)
    {
        if (string.IsNullOrEmpty(schluessel))
        {
            throw new ArgumentException("Sitzungsschluessel darf nicht leer sein.", nameof(schluessel));
        }

        var jetzt = erstelltAm ?? DateTimeOffset.UtcNow;
        var hash = TokenHasher.Hashe(schluessel);

        using var connection = _db.Oeffne();
        var sitzungId = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO sitzung (konto_id, schluessel_hash, geraet_kennung, erstellt_am, zuletzt_gesehen_am, gueltig_bis)
            VALUES (@KontoId, @SchluesselHash, @GeraetKennung, @ErstelltAm, @ErstelltAm, @GueltigBis)
            RETURNING sitzung_id;
            """, new
            {
                KontoId = kontoId,
                SchluesselHash = hash,
                GeraetKennung = geraetKennung,
                ErstelltAm = jetzt,
                GueltigBis = gueltigBis
            });

        return new SitzungEintrag
        {
            SitzungId = sitzungId,
            KontoId = kontoId,
            SchluesselHash = hash,
            GeraetKennung = geraetKennung,
            ErstelltAm = jetzt,
            ZuletztGesehenAm = jetzt,
            GueltigBis = gueltigBis
        };
    }

    public async Task<SitzungEintrag?> LadenNachSchluesselAsync(string schluessel)
    {
        if (string.IsNullOrEmpty(schluessel))
        {
            return null;
        }

        var hash = TokenHasher.Hashe(schluessel);
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<SitzungEintrag>(
            "SELECT * FROM sitzung WHERE schluessel_hash = @SchluesselHash;",
            new { SchluesselHash = hash });
    }

    /// <summary>Widerruft gezielt eine Sitzung; andere Sitzungen bleiben unberuehrt.</summary>
    public async Task<bool> WiderrufenAsync(Guid sitzungId, string grund, DateTimeOffset? jetzt = null)
    {
        if (string.IsNullOrWhiteSpace(grund))
        {
            throw new ArgumentException("Widerrufsgrund fehlt.", nameof(grund));
        }

        using var connection = _db.Oeffne();
        var betroffen = await connection.ExecuteAsync(
            """
            UPDATE sitzung SET widerrufen_am = @Jetzt, widerrufen_grund = @Grund
            WHERE sitzung_id = @SitzungId AND widerrufen_am IS NULL;
            """, new { SitzungId = sitzungId, Grund = grund, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
        return betroffen > 0;
    }

    /// <summary>Widerruft alle noch offenen Sitzungen eines Kontos (z. B. Passwort-Reset, Sperre).</summary>
    public async Task<int> AlleWiderrufenAsync(Guid kontoId, string grund, DateTimeOffset? jetzt = null)
    {
        if (string.IsNullOrWhiteSpace(grund))
        {
            throw new ArgumentException("Widerrufsgrund fehlt.", nameof(grund));
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteAsync(
            """
            UPDATE sitzung SET widerrufen_am = @Jetzt, widerrufen_grund = @Grund
            WHERE konto_id = @KontoId AND widerrufen_am IS NULL;
            """, new { KontoId = kontoId, Grund = grund, Jetzt = jetzt ?? DateTimeOffset.UtcNow });
    }

    public async Task<IReadOnlyList<SitzungEintrag>> ListeJeKontoAsync(Guid kontoId)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<SitzungEintrag>(
            """
            SELECT * FROM sitzung
            WHERE konto_id = @KontoId
            ORDER BY erstellt_am DESC, sitzung_id;
            """, new { KontoId = kontoId });
        return rows.AsList();
    }
}
