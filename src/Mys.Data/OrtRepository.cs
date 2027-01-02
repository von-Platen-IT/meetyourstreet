using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class OrtRepository
{
    private readonly MysDb _db;

    public OrtRepository(MysDb db)
    {
        _db = db;
    }

    public async Task<Guid> AnlegenAsync(OrtEintrag ort)
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO ort (geonames_id, land, name, name_normalisiert, feature_class, feature_code,
                             admin1_code, admin1_name, admin2_code, admin2_name, admin3_code, admin3_name,
                             admin4_code, admin4_name, hauptort_id, anker_lat, anker_lon, raster_zelle,
                             umkreis_m, gueltig_von, gueltig_bis, zuletzt_gesehen_am)
            VALUES (@GeonamesId, @Land, @Name, @NameNormalisiert, @FeatureClass, @FeatureCode,
                    @Admin1Code, @Admin1Name, @Admin2Code, @Admin2Name, @Admin3Code, @Admin3Name,
                    @Admin4Code, @Admin4Name, @HauptortId, @AnkerLat, @AnkerLon, @RasterZelle,
                    @UmkreisM, @GueltigVon, @GueltigBis, @ZuletztGesehenAm)
            RETURNING ort_id;
            """, ort);
    }

    public async Task<OrtEintrag?> LesenAsync(Guid ortId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<OrtEintrag>(
            "SELECT * FROM ort WHERE ort_id = @OrtId;", new { OrtId = ortId });
    }

    public async Task<IReadOnlyList<OrtSuchEintrag>> SucheNachLandUndNameAsync(string land, string nameNormalisiert)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtSuchEintrag>(
            """
            SELECT o.ort_id, o.land, o.name,
                   COALESCE(NULLIF(TRIM(o.admin3_name), ''), NULLIF(TRIM(o.admin2_name), '')) AS landkreis,
                   NULLIF(TRIM(o.admin1_name), '') AS region,
                   COALESCE(array_agg(p.plz ORDER BY p.plz) FILTER (WHERE p.plz IS NOT NULL), '{}') AS plz
            FROM ort o
            LEFT JOIN ort_plz p ON p.ort_id = o.ort_id
            WHERE o.land = @Land AND o.name_normalisiert = @NameNormalisiert
              AND o.feature_class = 'P'
            GROUP BY o.ort_id, o.land, o.name, o.admin3_name, o.admin2_name, o.admin1_name
            ORDER BY o.name, o.ort_id;
            """, new { Land = land, NameNormalisiert = nameNormalisiert });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<OrtSuchEintrag>> SucheNachLandUndPlzAsync(string land, string plz)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtSuchEintrag>(
            """
            SELECT o.ort_id, o.land, o.name,
                   COALESCE(NULLIF(TRIM(o.admin3_name), ''), NULLIF(TRIM(o.admin2_name), '')) AS landkreis,
                   NULLIF(TRIM(o.admin1_name), '') AS region,
                   COALESCE(array_agg(p2.plz ORDER BY p2.plz) FILTER (WHERE p2.plz IS NOT NULL), '{}') AS plz
            FROM ort o
            JOIN ort_plz p ON p.ort_id = o.ort_id
            LEFT JOIN ort_plz p2 ON p2.ort_id = o.ort_id
            WHERE p.land = @Land AND p.plz = @Plz
            GROUP BY o.ort_id, o.land, o.name, o.admin3_name, o.admin2_name, o.admin1_name
            ORDER BY o.name, o.ort_id;
            """, new { Land = land, Plz = plz });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<OrtNachbarEintrag>> NachbarnAsync(
        Guid ortId,
        int limit,
        int? maxEntfernungM = null)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtNachbarEintrag>(
            """
            SELECT n.nachbar_ort_id AS ort_id, o.land, o.name, n.entfernung_m, n.rang,
                   COALESCE(NULLIF(TRIM(o.admin3_name), ''), NULLIF(TRIM(o.admin2_name), '')) AS landkreis,
                   NULLIF(TRIM(o.admin1_name), '') AS region,
                   COALESCE(array_agg(p.plz ORDER BY p.plz) FILTER (WHERE p.plz IS NOT NULL), '{}') AS plz
            FROM ort_nachbar n
            JOIN ort o ON o.ort_id = n.nachbar_ort_id
            LEFT JOIN ort_plz p ON p.ort_id = o.ort_id
            WHERE n.ort_id = @OrtId
              AND (@MaxEntfernungM IS NULL OR n.entfernung_m <= @MaxEntfernungM)
            GROUP BY n.nachbar_ort_id, o.land, o.name, n.entfernung_m, n.rang, o.admin3_name, o.admin2_name, o.admin1_name
            ORDER BY n.rang
            LIMIT @Limit;
            """, new { OrtId = ortId, Limit = limit, MaxEntfernungM = maxEntfernungM });
        return rows.AsList();
    }

    public async Task GueltigkeitAktualisierenAsync(Guid ortId, DateTimeOffset? gueltigBis, DateTimeOffset zuletztGesehenAm)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            "UPDATE ort SET gueltig_bis = @GueltigBis, zuletzt_gesehen_am = @ZuletztGesehenAm WHERE ort_id = @OrtId;",
            new { OrtId = ortId, GueltigBis = gueltigBis, ZuletztGesehenAm = zuletztGesehenAm });
    }
}
