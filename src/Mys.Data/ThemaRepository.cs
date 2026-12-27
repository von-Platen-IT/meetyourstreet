using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Ein Thema (datastructure.md § 27; M14; E-MYS-73).</summary>
public sealed class ThemaEintrag
{
    public Guid ThemaId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameNormalisiert { get; set; } = string.Empty;
    public DateTimeOffset ErstelltAm { get; set; }
    public Guid? ErstelltVonKontoId { get; set; }
    public string Zustand { get; set; } = ThemaRegeln.ZustandAktiv;
}

/// <summary>
/// Eine Beitragszeile der Themenseite (E-MYS-74): nur veroeffentlichte Beitraege, ueber alle
/// Orte, mit Ortsname und Anzeigename, aber ohne Konto-Kennung.
/// </summary>
public sealed class ThemaBeitragEintrag
{
    public Guid BeitragId { get; set; }
    public string Art { get; set; } = string.Empty;
    public DateTimeOffset? VeroeffentlichtAm { get; set; }
    public string? Anzeigename { get; set; }
    public string? Ort { get; set; }
    public string? Text { get; set; }
}

/// <summary>
/// Datenzugriff fuer das freie Thema (datastructure.md § 27; M14; E-MYS-73, E-MYS-74).
/// Kein Schreibweg ausser Anlegen; kein RWI-Aufruf.
/// </summary>
public sealed class ThemaRepository
{
    private readonly MysDb _db;

    public ThemaRepository(MysDb db)
    {
        _db = db;
    }

    public async Task<ThemaEintrag?> FindeNachNameAsync(string nameNormalisiert)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<ThemaEintrag>(
            "SELECT * FROM thema WHERE name_normalisiert = @NameNormalisiert;",
            new { NameNormalisiert = nameNormalisiert });
    }

    /// <summary>
    /// Legt ein Thema an. Besteht der normalisierte Name bereits, wird nichts geschrieben und
    /// <see cref="Guid.Empty"/> geliefert (der Aufrufer liest das vorhandene Thema).
    /// </summary>
    public async Task<Guid> AnlegenAsync(ThemaEintrag eintrag)
    {
        if (string.IsNullOrWhiteSpace(eintrag.Name))
        {
            throw new ArgumentException("Name fehlt.", nameof(eintrag));
        }

        if (string.IsNullOrWhiteSpace(eintrag.NameNormalisiert))
        {
            throw new ArgumentException("Normalisierter Name fehlt.", nameof(eintrag));
        }

        if (eintrag.ErstelltAm == default)
        {
            eintrag.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        var id = await connection.ExecuteScalarAsync<Guid?>(
            """
            INSERT INTO thema (name, name_normalisiert, erstellt_am, erstellt_von_konto_id, zustand)
            VALUES (@Name, @NameNormalisiert, @ErstelltAm, @ErstelltVonKontoId, @Zustand)
            ON CONFLICT (name_normalisiert) DO NOTHING
            RETURNING thema_id;
            """, eintrag);
        return id ?? Guid.Empty;
    }

    public async Task<ThemaEintrag?> LesenAsync(Guid themaId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<ThemaEintrag>(
            "SELECT * FROM thema WHERE thema_id = @ThemaId;", new { ThemaId = themaId });
    }

    /// <summary>
    /// Veroeffentlichte Beitraege eines Themas ueber alle Orte, neueste zuerst
    /// (veroeffentlicht_am DESC, beitrag_id DESC; E-MYS-74). Kein Sitzungsfilter.
    /// </summary>
    public async Task<IReadOnlyList<ThemaBeitragEintrag>> BeitraegeAsync(Guid themaId)
    {
        using var connection = _db.Oeffne();
        var zeilen = await connection.QueryAsync<ThemaBeitragEintrag>(
            """
            SELECT b.beitrag_id, b.art, b.veroeffentlicht_am, k.anzeigename, o.name AS ort, b.text
            FROM beitrag b
            JOIN ort o ON o.ort_id = b.ort_id
            LEFT JOIN konto k ON k.konto_id = b.verfasser_konto_id
            WHERE b.thema_id = @ThemaId
              AND b.zustand = 'veroeffentlicht'
            ORDER BY b.veroeffentlicht_am DESC, b.beitrag_id DESC;
            """, new { ThemaId = themaId });
        return zeilen.AsList();
    }
}
