using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Meldung nach M25 (datastructure.md Teil 4 § 43; E-MYS-23).</summary>
public sealed class MeldungEintrag
{
    public Guid MeldungId { get; set; }
    public Guid MelderKontoId { get; set; }
    public string ZielArt { get; set; } = MeldeRegeln.ZielArtBeitrag;
    public Guid ZielId { get; set; }
    public string Grund { get; set; } = string.Empty;
    public string Zustand { get; set; } = MeldeRegeln.MeldungOffen;
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? BearbeitetAm { get; set; }
    public string? Entscheidung { get; set; }
    public Guid? EntschiedenVonKontoId { get; set; }
    public DateTimeOffset? EntschiedenAm { get; set; }
}

public sealed class MeldungRepository
{
    private readonly MysDb _db;

    public MeldungRepository(MysDb db)
    {
        _db = db;
    }

    public MysDb Db => _db;

    public async Task<Guid> AnlegenAsync(MeldungEintrag meldung)
    {
        if (meldung.MelderKontoId == Guid.Empty)
        {
            throw new ArgumentException("Melder ist Pflicht.", nameof(meldung));
        }

        if (!MeldeRegeln.IstZielArt(meldung.ZielArt))
        {
            throw new ArgumentException("Unbekannte Ziel-Art.", nameof(meldung));
        }

        if (meldung.ZielId == Guid.Empty)
        {
            throw new ArgumentException("Ziel ist Pflicht.", nameof(meldung));
        }

        if (string.IsNullOrWhiteSpace(meldung.Grund))
        {
            throw new ArgumentException("Grund ist Pflicht.", nameof(meldung));
        }

        if (!MeldeRegeln.IstMeldungZustand(meldung.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(meldung));
        }

        if (meldung.ErstelltAm == default)
        {
            meldung.ErstelltAm = DateTimeOffset.UtcNow;
        }

        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO meldung (melder_konto_id, ziel_art, ziel_id, grund, zustand,
                                 erstellt_am, bearbeitet_am, entscheidung,
                                 entschieden_von_konto_id, entschieden_am)
            VALUES (@MelderKontoId, @ZielArt, @ZielId, @Grund, @Zustand,
                    @ErstelltAm, @BearbeitetAm, @Entscheidung,
                    @EntschiedenVonKontoId, @EntschiedenAm)
            RETURNING meldung_id;
            """, meldung);
    }

    public async Task<MeldungEintrag?> LesenAsync(Guid meldungId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<MeldungEintrag>(
            "SELECT * FROM meldung WHERE meldung_id = @Id;",
            new { Id = meldungId });
    }

    /// <summary>Setzt den Zustand nur aus dem erwarteten Ausgangszustand (optimistisch).</summary>
    public async Task<bool> ZustandSetzenAsync(
        Guid meldungId,
        string vonZustand,
        string nachZustand,
        DateTimeOffset? bearbeitetAm,
        string? entscheidung,
        Guid? entschiedenVonKontoId,
        DateTimeOffset? entschiedenAm,
        NpgsqlConnection? connection = null,
        NpgsqlTransaction? transaction = null)
    {
        if (!MeldeRegeln.IstMeldungUebergangErlaubt(vonZustand, nachZustand))
        {
            throw new ArgumentException("Unzulaessiger Zustandsuebergang.", nameof(nachZustand));
        }

        var eigeneVerbindung = connection is null;
        var conn = connection ?? _db.Oeffne();
        try
        {
            var geaendert = await conn.ExecuteAsync(
                """
                UPDATE meldung
                SET zustand = @NachZustand,
                    bearbeitet_am = COALESCE(@BearbeitetAm, bearbeitet_am),
                    entscheidung = COALESCE(@Entscheidung, entscheidung),
                    entschieden_von_konto_id = COALESCE(@EntschiedenVonKontoId, entschieden_von_konto_id),
                    entschieden_am = COALESCE(@EntschiedenAm, entschieden_am)
                WHERE meldung_id = @Id
                  AND zustand = @VonZustand;
                """, new
            {
                Id = meldungId,
                VonZustand = vonZustand,
                NachZustand = nachZustand,
                BearbeitetAm = bearbeitetAm,
                Entscheidung = entscheidung,
                EntschiedenVonKontoId = entschiedenVonKontoId,
                EntschiedenAm = entschiedenAm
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
