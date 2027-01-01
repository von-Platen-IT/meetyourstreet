using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Ein Eintrag der Nachhol-Liste <c>rwi_knoten_nachhol</c> (datastructure.md § 59.5, MYS-13-02A).</summary>
public sealed class RwiKnotenNachholEintrag
{
    public long Id { get; set; }
    public Guid KnotenGuid { get; set; }
    public string Quelle { get; set; } = string.Empty;
    public string Schluessel { get; set; } = string.Empty;
    public string Sichtbarkeit { get; set; } = string.Empty;
    public int Versuche { get; set; }
    public DateTimeOffset AngelegtAm { get; set; }
    public DateTimeOffset? ZuletztVersuchtAm { get; set; }
    public DateTimeOffset? ErledigtAm { get; set; }
}

/// <summary>
/// Nachhol-Liste für anwendungsinterne RWI-Knoten bei Ausfall (MYS-13-02A, datastructure.md § 59.5).
/// Eigene Tabelle, weil <c>rwi_nachhol</c> Verhältnisart und Bezug verlangt (E-MYS-188).
/// </summary>
public sealed class RwiKnotenNachholRepository
{
    private readonly MysDb _db;

    public RwiKnotenNachholRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Trägt eine offene Handlung ein. Derselbe offene Knoten wird nicht doppelt angelegt
    /// (eindeutiger Teilindex).
    /// </summary>
    public async Task EintragenAsync(RwiKnotenNachholEintrag eintrag)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            INSERT INTO rwi_knoten_nachhol
                (knoten_guid, quelle, schluessel, sichtbarkeit, versuche, angelegt_am)
            VALUES
                (@KnotenGuid, @Quelle, @Schluessel, @Sichtbarkeit, 0, @AngelegtAm)
            ON CONFLICT (knoten_guid) WHERE erledigt_am IS NULL
            DO NOTHING;
            """,
            eintrag);
    }

    /// <summary>Liest offene Einträge in Anlagereihenfolge.</summary>
    public async Task<IReadOnlyList<RwiKnotenNachholEintrag>> OffeneLesenAsync(int hoechstens)
    {
        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<RwiKnotenNachholEintrag>(
            """
            SELECT * FROM rwi_knoten_nachhol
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
            UPDATE rwi_knoten_nachhol
            SET versuche = versuche + 1,
                zuletzt_versucht_am = @jetzt,
                erledigt_am = CASE WHEN @erledigt THEN @jetzt ELSE erledigt_am END
            WHERE id = @id;
            """,
            new { id, jetzt, erledigt });
    }
}
