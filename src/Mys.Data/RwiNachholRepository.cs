using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Ein Eintrag der Nachhol-Liste <c>rwi_nachhol</c> (datastructure.md § 52).</summary>
public sealed class RwiNachholEintrag
{
    public long Id { get; set; }
    public string Richtung { get; set; } = string.Empty;
    public Guid VerhaeltnisGuid { get; set; }
    public Guid KnotenGuid { get; set; }
    public string? Rolle { get; set; }
    public string VerhaeltnisArt { get; set; } = string.Empty;
    public string Bezug { get; set; } = string.Empty;
    public string? Bezeichnung { get; set; }
    public Guid? TraegerGuid { get; set; }
    public Guid? ElternGuid { get; set; }
    public int Versuche { get; set; }
    public DateTimeOffset AngelegtAm { get; set; }
    public DateTimeOffset? ZuletztVersuchtAm { get; set; }
    public DateTimeOffset? ErledigtAm { get; set; }
}

/// <summary>
/// Nachhol-Liste für RWI-Verhältnisse bei Ausfall (MYS-12-06A, datastructure.md § 52).
/// </summary>
public sealed class RwiNachholRepository
{
    private readonly MysDb _db;

    public RwiNachholRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Trägt eine offene Handlung ein. Derselbe offene Eintrag (Richtung, Verhältnis, Knoten)
    /// wird nicht doppelt angelegt (eindeutiger Teilindex).
    /// </summary>
    public async Task EintragenAsync(RwiNachholEintrag eintrag)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            INSERT INTO rwi_nachhol
                (richtung, verhaeltnis_guid, knoten_guid, rolle, verhaeltnis_art, bezug,
                 bezeichnung, traeger_guid, eltern_guid, versuche, angelegt_am)
            VALUES
                (@Richtung, @VerhaeltnisGuid, @KnotenGuid, @Rolle, @VerhaeltnisArt, @Bezug,
                 @Bezeichnung, @TraegerGuid, @ElternGuid, 0, @AngelegtAm)
            ON CONFLICT (richtung, verhaeltnis_guid, knoten_guid) WHERE erledigt_am IS NULL
            DO NOTHING;
            """,
            eintrag);
    }

    /// <summary>Liest offene Einträge in Anlagereihenfolge.</summary>
    public async Task<IReadOnlyList<RwiNachholEintrag>> OffeneLesenAsync(int hoechstens)
    {
        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<RwiNachholEintrag>(
            """
            SELECT * FROM rwi_nachhol
            WHERE erledigt_am IS NULL
            ORDER BY angelegt_am, id
            LIMIT @hoechstens;
            """,
            new { hoechstens });
        return zeilen.ToList();
    }

    /// <summary>
    /// Schreibt einen Versuch fort: <c>versuche + 1</c>, <c>zuletzt_versucht_am</c> und bei
    /// Erfolg <c>erledigt_am</c>.
    /// </summary>
    public async Task VersuchenAsync(long id, bool erledigt, bool fehler)
    {
        using var connection = _db.Oeffne();
        var jetzt = DateTimeOffset.UtcNow;
        await connection.ExecuteAsync(
            """
            UPDATE rwi_nachhol
            SET versuche = versuche + 1,
                zuletzt_versucht_am = @jetzt,
                erledigt_am = CASE WHEN @erledigt THEN @jetzt ELSE erledigt_am END
            WHERE id = @id;
            """,
            new { id, jetzt, erledigt });
    }
}
