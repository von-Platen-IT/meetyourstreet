using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Kontaktanfrage nach M23 (datastructure.md Teil 4 § 37).</summary>
public sealed class KontaktanfrageEintrag
{
    public Guid KontaktanfrageId { get; set; }
    public Guid VonKontoId { get; set; }
    public Guid AnKontoId { get; set; }
    public Guid? BezugBeitragId { get; set; }
    public string Zustand { get; set; } = PrivatRegeln.KontaktanfrageOffen;
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? BeantwortetAm { get; set; }
    public DateTimeOffset? BeendetAm { get; set; }
    public string? Hinweis { get; set; }
}

/// <summary>Ein Kontakt aus einer beidseitig angenommenen Kontaktanfrage (MYS-13-07, § 60).</summary>
public sealed class KontaktEintrag
{
    public Guid KontoId { get; set; }
    public string? Anzeigename { get; set; }
    public string? OrtName { get; set; }
    public Guid? GespraechId { get; set; }
    public bool Gesperrt { get; set; }
    public bool GesperrtVonGegenueber { get; set; }
}

public sealed class KontaktanfrageRepository
{
    private readonly MysDb _db;

    public KontaktanfrageRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(KontaktanfrageEintrag anfrage)
    {
        if (!PrivatRegeln.IstKontaktanfrageZustand(anfrage.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(anfrage));
        }

        if (anfrage.VonKontoId == Guid.Empty || anfrage.AnKontoId == Guid.Empty)
        {
            throw new ArgumentException("Absender und Empfaenger sind Pflicht.", nameof(anfrage));
        }

        if (anfrage.VonKontoId == anfrage.AnKontoId)
        {
            throw new ArgumentException("Absender und Empfaenger sind verschieden.", nameof(anfrage));
        }

        if (anfrage.ErstelltAm == default)
        {
            anfrage.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO kontaktanfrage (von_konto_id, an_konto_id, bezug_beitrag_id, zustand,
                                        erstellt_am, beantwortet_am, beendet_am, hinweis)
            VALUES (@VonKontoId, @AnKontoId, @BezugBeitragId, @Zustand,
                    @ErstelltAm, @BeantwortetAm, @BeendetAm, @Hinweis)
            RETURNING kontaktanfrage_id;
            """, anfrage);
    }

    public async Task<KontaktanfrageEintrag?> LesenAsync(Guid kontaktanfrageId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<KontaktanfrageEintrag>(
            "SELECT * FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
            new { Id = kontaktanfrageId });
    }

    /// <summary>
    /// Eigene offene Kontaktanfragen (eingehend und ausgehend), stabil sortiert
    /// (datastructure.md § 45: erstellt_am absteigend, dann kontaktanfrage_id).
    /// </summary>
    public async Task<IReadOnlyList<KontaktanfrageEintrag>> EigeneOffeneAsync(Guid kontoId)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<KontaktanfrageEintrag>(
            """
            SELECT * FROM kontaktanfrage
            WHERE zustand = 'offen'
              AND (von_konto_id = @Konto OR an_konto_id = @Konto)
            ORDER BY erstellt_am DESC, kontaktanfrage_id DESC;
            """, new { Konto = kontoId });
        return liste.ToList();
    }

    /// <summary>
    /// Kontaktliste (MYS-13-07, datastructure.md § 60): angenommene Kontaktanfragen in beiden
    /// Richtungen, je Zeile das Gegenüber, Ort, vorhandenes Einzelgespraech und Sperrzustand.
    /// Sortiert nach Anzeigename, dann Konto-Kennung; liefert bis <paramref name="limit"/> Zeilen.
    /// </summary>
    public async Task<IReadOnlyList<KontaktEintrag>> KontakteAsync(Guid kontoId, int limit)
    {
        using var connection = _db.Oeffne();
        var liste = await connection.QueryAsync<KontaktEintrag>(
            """
            SELECT k.konto_id, k.anzeigename, o.name AS ort_name,
                   (SELECT g.gespraech_id FROM gespraech g
                    WHERE g.kontaktanfrage_id = ka.kontaktanfrage_id
                      AND g.zustand <> 'geloescht'
                    LIMIT 1) AS gespraech_id,
                   EXISTS (SELECT 1 FROM sperre s
                           WHERE s.sperrer_konto_id = @Konto
                             AND s.gesperrtes_konto_id = k.konto_id
                             AND s.gueltig_bis IS NULL) AS gesperrt,
                   EXISTS (SELECT 1 FROM sperre s
                           WHERE s.sperrer_konto_id = k.konto_id
                             AND s.gesperrtes_konto_id = @Konto
                             AND s.gueltig_bis IS NULL) AS gesperrt_von_gegenueber
            FROM kontaktanfrage ka
            JOIN konto k ON k.konto_id = ka.an_konto_id
            LEFT JOIN ort o ON o.ort_id = k.ort_id
            WHERE ka.zustand = 'angenommen' AND ka.von_konto_id = @Konto
            UNION ALL
            SELECT k.konto_id, k.anzeigename, o.name AS ort_name,
                   (SELECT g.gespraech_id FROM gespraech g
                    WHERE g.kontaktanfrage_id = ka.kontaktanfrage_id
                      AND g.zustand <> 'geloescht'
                    LIMIT 1) AS gespraech_id,
                   EXISTS (SELECT 1 FROM sperre s
                           WHERE s.sperrer_konto_id = @Konto
                             AND s.gesperrtes_konto_id = k.konto_id
                             AND s.gueltig_bis IS NULL) AS gesperrt,
                   EXISTS (SELECT 1 FROM sperre s
                           WHERE s.sperrer_konto_id = k.konto_id
                             AND s.gesperrtes_konto_id = @Konto
                             AND s.gueltig_bis IS NULL) AS gesperrt_von_gegenueber
            FROM kontaktanfrage ka
            JOIN konto k ON k.konto_id = ka.von_konto_id
            LEFT JOIN ort o ON o.ort_id = k.ort_id
            WHERE ka.zustand = 'angenommen' AND ka.an_konto_id = @Konto
            ORDER BY anzeigename, konto_id
            LIMIT @Limit;
            """, new { Konto = kontoId, Limit = limit });
        return liste.ToList();
    }

    /// <summary>
    /// Angenommene Kontaktanfrage zwischen zwei Konten in beliebiger Richtung, neueste zuerst.
    /// </summary>
    public async Task<KontaktanfrageEintrag?> AngenommeneZwischenAsync(Guid kontoA, Guid kontoB)
    {
        using var connection = _db.Oeffne();
        return await connection.QueryFirstOrDefaultAsync<KontaktanfrageEintrag>(
            """
            SELECT * FROM kontaktanfrage
            WHERE zustand = 'angenommen'
              AND ((von_konto_id = @A AND an_konto_id = @B)
                OR (von_konto_id = @B AND an_konto_id = @A))
            ORDER BY erstellt_am DESC, kontaktanfrage_id DESC
            LIMIT 1;
            """, new { A = kontoA, B = kontoB });
    }

    /// <summary>Offene Anfrage je (von, an, bezug); leerer Bezug wird wie ein Wert behandelt.</summary>
    public async Task<KontaktanfrageEintrag?> OffeneAnfrageAsync(Guid vonKontoId, Guid anKontoId, Guid? bezugBeitragId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<KontaktanfrageEintrag>(
            """
            SELECT * FROM kontaktanfrage
            WHERE von_konto_id = @Von
              AND an_konto_id = @An
              AND COALESCE(bezug_beitrag_id, '00000000-0000-0000-0000-000000000000'::uuid)
                  = COALESCE(@Bezug, '00000000-0000-0000-0000-000000000000'::uuid)
              AND zustand = 'offen';
            """, new { Von = vonKontoId, An = anKontoId, Bezug = bezugBeitragId });
    }

    /// <summary>
    /// E-MYS-20: Nach Ablehnung oder Ruecknahme ist eine erneute Anfrage desselben Absenders an
    /// denselben Empfaenger gesperrt, solange keine spaetere Anfrage in Gegenrichtung vorliegt.
    /// </summary>
    public async Task<bool> IstErneuteAnfrageBlockiertAsync(Guid vonKontoId, Guid anKontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1 FROM kontaktanfrage
                WHERE von_konto_id = @Von
                  AND an_konto_id = @An
                  AND zustand IN ('abgelehnt', 'zurueckgezogen')
                  AND erstellt_am > COALESCE(
                      (SELECT max(erstellt_am) FROM kontaktanfrage
                       WHERE von_konto_id = @An AND an_konto_id = @Von),
                      '-infinity'::timestamptz)
            );
            """, new { Von = vonKontoId, An = anKontoId });
    }

    /// <summary>Setzt den Zustand nur aus dem erwarteten Ausgangszustand (optimistisch).</summary>
    public async Task<bool> ZustandSetzenAsync(
        Guid kontaktanfrageId,
        string vonZustand,
        string nachZustand,
        DateTimeOffset? beantwortetAm,
        DateTimeOffset? beendetAm,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        if (!PrivatRegeln.IstKontaktanfrageUebergangErlaubt(vonZustand, nachZustand))
        {
            throw new ArgumentException("Unzulaessiger Zustandsuebergang.", nameof(nachZustand));
        }

        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            var geaendert = await conn.ExecuteAsync(
                """
                UPDATE kontaktanfrage
                SET zustand = @NachZustand,
                    beantwortet_am = COALESCE(@BeantwortetAm, beantwortet_am),
                    beendet_am = COALESCE(@BeendetAm, beendet_am)
                WHERE kontaktanfrage_id = @Id
                  AND zustand = @VonZustand;
                """, new
            {
                Id = kontaktanfrageId,
                VonZustand = vonZustand,
                NachZustand = nachZustand,
                BeantwortetAm = beantwortetAm,
                BeendetAm = beendetAm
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
}
