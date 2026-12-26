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

    public async Task<IReadOnlyList<OrtEintrag>> SucheNachLandUndNameAsync(string land, string nameNormalisiert)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtEintrag>(
            "SELECT * FROM ort WHERE land = @Land AND name_normalisiert = @NameNormalisiert ORDER BY name, ort_id;",
            new { Land = land, NameNormalisiert = nameNormalisiert });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<OrtEintrag>> SucheNachLandUndPlzAsync(string land, string plz)
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtEintrag>(
            """
            SELECT o.* FROM ort o
            JOIN ort_plz p ON p.ort_id = o.ort_id
            WHERE p.land = @Land AND p.plz = @Plz
            ORDER BY o.name, o.ort_id;
            """, new { Land = land, Plz = plz });
        return rows.AsList();
    }

    public async Task<IReadOnlyList<OrtNachbarEintrag>> NachbarnAsync(Guid ortId, int limit)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OrtNachbarEintrag>(
            """
            SELECT n.nachbar_ort_id AS OrtId, o.land, o.name, n.entfernung_m, n.rang
            FROM ort_nachbar n
            JOIN ort o ON o.ort_id = n.nachbar_ort_id
            WHERE n.ort_id = @OrtId
            ORDER BY n.rang
            LIMIT @Limit;
            """, new { OrtId = ortId, Limit = limit });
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
