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
