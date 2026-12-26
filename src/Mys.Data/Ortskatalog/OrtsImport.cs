using System.Diagnostics;
using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;
using NpgsqlTypes;

namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>
/// Import des Ortskatalogs aus geonames-dump und geonames-zip (datastructure.md § 7, § 9).
/// Ein Lauf ist atomar (eine Transaktion) und wiederholbar.
/// </summary>
public sealed class OrtsImport
{
    private const int StandardUmkreisM = 8000;
    private const int PlzSchwellenwertM = 2000;
    private const int MaxNachbarn = 20;

    private readonly string _connectionString;

    public OrtsImport(string connectionString)
    {
        // Grosse Mengen (Orte, Nachbarn) brauchen mehr als die Standard-30-Sekunden-Grenze.
        var builder = new NpgsqlConnectionStringBuilder(connectionString) { CommandTimeout = 0 };
        _connectionString = builder.ConnectionString;
    }

    public async Task<OrtsImportErgebnis> ImportiereAsync(
        string land,
        IReadOnlyList<DumpZeile> dumpZeilen,
        IReadOnlyList<ZipZeile> zipZeilen,
        string dumpFassung,
        string zipFassung,
        CancellationToken ct = default)
    {
        if (land.Length != 2 || land.Any(c => c is < 'A' or > 'Z'))
        {
            throw new ArgumentException("Land muss ein ISO-3166-1-alpha-2-Code in Grossbuchstaben sein.", nameof(land));
        }

        if (dumpZeilen.Any(z => z.GeonamesId.Length == 0 || z.Name.Length == 0))
        {
            throw new ArgumentException("Dump-Zeile ohne Pflichtfeld.", nameof(dumpZeilen));
        }

        if (zipZeilen.Any(z => !string.Equals(z.Land, land, StringComparison.Ordinal)))
        {
            throw new ArgumentException("Zip-Zeile mit abweichendem Land.", nameof(zipZeilen));
        }

        var uhr = Stopwatch.StartNew();
        var ergebnis = new OrtsImportErgebnis
        {
            Land = land,
            DumpZeilen = dumpZeilen.Count,
            ZipZeilen = zipZeilen.Count
        };

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);

        try
        {
            await TempTabellenAnlegenAsync(connection, tx, ct);

            var jetzt = DateTimeOffset.UtcNow;
            var ortVorher = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM ort WHERE land = @Land;", new { Land = land }, tx);
            var quelleVorher = await connection.ExecuteScalarAsync<long>(
                """
                SELECT count(*) FROM ort_quelle q
                JOIN ort o ON o.ort_id = q.ort_id
                WHERE o.land = @Land AND q.quelle = 'geonames-dump';
                """, new { Land = land }, tx);

            await DumpPhaseAsync(connection, tx, land, dumpZeilen, dumpFassung, jetzt, ergebnis, ct);

            var ortNachher = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM ort WHERE land = @Land;", new { Land = land }, tx);
            var quelleNachher = await connection.ExecuteScalarAsync<long>(
                """
                SELECT count(*) FROM ort_quelle q
                JOIN ort o ON o.ort_id = q.ort_id
                WHERE o.land = @Land AND q.quelle = 'geonames-dump';
                """, new { Land = land }, tx);
            ergebnis.NeueOrte = (int)(ortNachher - ortVorher);
            ergebnis.AktualisierteOrte = dumpZeilen.Count - ergebnis.NeueOrte - ergebnis.MehrdeutigeDumpZeilen;
            ergebnis.NeueOrtQuellen = (int)(quelleNachher - quelleVorher);

            await ZipPhaseAsync(connection, tx, land, zipZeilen, zipFassung, jetzt, ergebnis, ct);
            await NachbarPhaseAsync(connection, tx, land, dumpFassung, jetzt, ergebnis, ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        uhr.Stop();
        ergebnis.Dauer = uhr.Elapsed;
        return ergebnis;
    }

    private static async Task TempTabellenAnlegenAsync(NpgsqlConnection connection, NpgsqlTransaction tx, CancellationToken ct)
    {
        await connection.ExecuteAsync(
            """
            CREATE TEMP TABLE tmp_dump (
                geoname_id text NOT NULL,
                name text NOT NULL,
                name_norm text NOT NULL,
                feature_class text NOT NULL,
                feature_code text NOT NULL,
                admin1_code text,
                admin2_code text,
                admin3_code text,
                admin4_code text,
                lat double precision NOT NULL,
                lon double precision NOT NULL,
                raster text NOT NULL
            ) ON COMMIT DROP;
            CREATE TEMP TABLE tmp_skip (geoname_id text PRIMARY KEY) ON COMMIT DROP;
            CREATE TEMP TABLE tmp_zip_keys (quell_schluessel text PRIMARY KEY) ON COMMIT DROP;
            CREATE TEMP TABLE tmp_plz_auto (
                ort_id uuid NOT NULL,
                land text NOT NULL,
                plz text NOT NULL,
                quell_schluessel text NOT NULL,
                quell_fassung text NOT NULL,
                zuletzt_gesehen_am timestamptz NOT NULL
            ) ON COMMIT DROP;
            CREATE TEMP TABLE tmp_plz_offen (
                land text NOT NULL,
                plz text NOT NULL,
                quell_schluessel text NOT NULL,
                zuordnung_hinweis text,
                quell_fassung text NOT NULL,
                zuletzt_gesehen_am timestamptz NOT NULL
            ) ON COMMIT DROP;
            CREATE TEMP TABLE tmp_nachbar (
                ort_id uuid NOT NULL,
                nachbar_ort_id uuid NOT NULL,
                entfernung_m integer NOT NULL,
                rang integer NOT NULL
            ) ON COMMIT DROP;
            """, transaction: tx);
    }

    private static async Task DumpPhaseAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction tx,
        string land,
        IReadOnlyList<DumpZeile> dumpZeilen,
        string dumpFassung,
        DateTimeOffset jetzt,
        OrtsImportErgebnis ergebnis,
        CancellationToken ct)
    {
        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_dump (geoname_id, name, name_norm, feature_class, feature_code, admin1_code, admin2_code, admin3_code, admin4_code, lat, lon, raster) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var zeile in dumpZeilen)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(zeile.GeonamesId, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(zeile.Name, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(zeile.NameNormalisiert, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(zeile.FeatureClass, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(zeile.FeatureCode, NpgsqlDbType.Text, ct);
                await SchreibeTextOderNullAsync(writer, zeile.Admin1Code, ct);
                await SchreibeTextOderNullAsync(writer, zeile.Admin2Code, ct);
                await SchreibeTextOderNullAsync(writer, zeile.Admin3Code, ct);
                await SchreibeTextOderNullAsync(writer, zeile.Admin4Code, ct);
                await writer.WriteAsync(zeile.Lat, NpgsqlDbType.Double, ct);
                await writer.WriteAsync(zeile.Lon, NpgsqlDbType.Double, ct);
                await writer.WriteAsync(zeile.RasterZelle, NpgsqlDbType.Text, ct);
            }

            await writer.CompleteAsync(ct);
        }

        // 1. Vorhandene Orte ueber ort_quelle aktualisieren.
        await connection.ExecuteAsync(
            """
            UPDATE ort o SET
                geonames_id = d.geoname_id,
                name = d.name,
                name_normalisiert = d.name_norm,
                feature_class = d.feature_class,
                feature_code = d.feature_code,
                admin1_code = d.admin1_code,
                admin2_code = d.admin2_code,
                admin3_code = d.admin3_code,
                admin4_code = d.admin4_code,
                anker_lat = d.lat,
                anker_lon = d.lon,
                raster_zelle = d.raster,
                gueltig_bis = NULL,
                zuletzt_gesehen_am = @Jetzt
            FROM tmp_dump d
            JOIN ort_quelle q ON q.quelle = 'geonames-dump'
                AND q.quell_schluessel = 'geonames:' || d.geoname_id
                AND q.gueltig_bis IS NULL
            WHERE o.ort_id = q.ort_id AND o.land = @Land;
            """, new { Land = land, Jetzt = jetzt }, tx);

        await connection.ExecuteAsync(
            """
            UPDATE ort_quelle q SET
                zuletzt_gesehen_am = @Jetzt,
                quell_fassung = @Fassung,
                gueltig_bis = NULL
            FROM tmp_dump d, ort o
            WHERE q.quelle = 'geonames-dump'
                AND q.quell_schluessel = 'geonames:' || d.geoname_id
                AND q.gueltig_bis IS NULL
                AND o.ort_id = q.ort_id
                AND o.land = @Land;
            """, new { Land = land, Fassung = dumpFassung, Jetzt = jetzt }, tx);

        // 2. Nicht ueber ort_quelle gefundene Zeilen: bestehende Orte pruefen.
        //    Gibt es im Land noch keine Orte, sind alle ungepassten Zeilen neu.
        var vorhandeneOrte = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM ort WHERE land = @Land;", new { Land = land }, tx);

        if (vorhandeneOrte > 0)
        {
            var ungepasst = (await connection.QueryAsync<DumpZeile>(
                """
                SELECT d.geoname_id AS GeonamesId, d.name AS Name, d.name_norm AS NameNormalisiert,
                       d.feature_class AS FeatureClass, d.feature_code AS FeatureCode,
                       d.admin1_code AS Admin1Code, d.admin2_code AS Admin2Code,
                       d.admin3_code AS Admin3Code, d.admin4_code AS Admin4Code,
                       d.lat AS Lat, d.lon AS Lon, d.raster AS RasterZelle
                FROM tmp_dump d
                WHERE NOT EXISTS (
                    SELECT 1 FROM ort_quelle q
                    WHERE q.quelle = 'geonames-dump'
                      AND q.quell_schluessel = 'geonames:' || d.geoname_id
                      AND q.gueltig_bis IS NULL
                );
                """, transaction: tx)).AsList();

            foreach (var zeile in ungepasst)
            {
                Guid? zielOrtId = null;
                var mehrdeutig = false;

                var perGeonames = await connection.ExecuteScalarAsync<Guid?>(
                    "SELECT ort_id FROM ort WHERE geonames_id = @GeonamesId;",
                    new { zeile.GeonamesId }, tx);
                if (perGeonames is not null)
                {
                    zielOrtId = perGeonames;
                }
                else
                {
                    var kandidaten = (await connection.QueryAsync<OrtKandidat>(
                        """
                        SELECT ort_id AS OrtId, anker_lat AS AnkerLat, anker_lon AS AnkerLon
                        FROM ort
                        WHERE land = @Land
                          AND name_normalisiert = @NameNormalisiert
                          AND admin1_code IS NOT DISTINCT FROM @Admin1Code::text
                          AND admin2_code IS NOT DISTINCT FROM @Admin2Code::text
                          AND feature_class = @FeatureClass
                          AND feature_code = @FeatureCode
                          AND gueltig_bis IS NULL;
                        """, new
                        {
                            Land = land,
                            zeile.NameNormalisiert,
                            zeile.Admin1Code,
                            zeile.Admin2Code,
                            zeile.FeatureClass,
                            zeile.FeatureCode
                        }, tx)).AsList();

                    var passend = kandidaten
                        .Where(k => Entfernung.InMetern(k.AnkerLat, k.AnkerLon, zeile.Lat, zeile.Lon) <= PlzSchwellenwertM)
                        .ToList();

                    if (passend.Count == 1)
                    {
                        zielOrtId = passend[0].OrtId;
                    }
                    else if (passend.Count > 1)
                    {
                        mehrdeutig = true;
                    }
                }

                if (mehrdeutig)
                {
                    await connection.ExecuteAsync(
                        "INSERT INTO tmp_skip (geoname_id) VALUES (@GeonamesId) ON CONFLICT DO NOTHING;",
                        new { zeile.GeonamesId }, tx);
                    ergebnis.MehrdeutigeDumpZeilen++;
                }
                else if (zielOrtId is not null)
                {
                    await connection.ExecuteAsync(
                        """
                        INSERT INTO ort_quelle (ort_id, quelle, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
                        VALUES (@OrtId, 'geonames-dump', @Schluessel, @Fassung, @Jetzt, @Jetzt);
                        """, new
                        {
                            OrtId = zielOrtId.Value,
                            Schluessel = "geonames:" + zeile.GeonamesId,
                            Fassung = dumpFassung,
                            Jetzt = jetzt
                        }, tx);
                    await connection.ExecuteAsync(
                        """
                        UPDATE ort SET zuletzt_gesehen_am = @Jetzt, gueltig_bis = NULL,
                            geonames_id = COALESCE(geonames_id, @GeonamesId)
                        WHERE ort_id = @OrtId;
                        """, new { Jetzt = jetzt, zeile.GeonamesId, OrtId = zielOrtId.Value }, tx);
                }
            }
        }

        // 3. Neue Orte anlegen (nicht ueber ort_quelle gefunden, nicht mehrdeutig, keine gleiche geonames_id).
        await connection.ExecuteAsync(
            """
            INSERT INTO ort (geonames_id, land, name, name_normalisiert, feature_class, feature_code,
                             admin1_code, admin2_code, admin3_code, admin4_code,
                             anker_lat, anker_lon, raster_zelle, umkreis_m, gueltig_von, zuletzt_gesehen_am)
            SELECT d.geoname_id, @Land, d.name, d.name_norm, d.feature_class, d.feature_code,
                   d.admin1_code, d.admin2_code, d.admin3_code, d.admin4_code,
                   d.lat, d.lon, d.raster, @Umkreis, @Jetzt, @Jetzt
            FROM tmp_dump d
            WHERE NOT EXISTS (
                SELECT 1 FROM ort_quelle q
                WHERE q.quelle = 'geonames-dump'
                  AND q.quell_schluessel = 'geonames:' || d.geoname_id
                  AND q.gueltig_bis IS NULL
            )
              AND NOT EXISTS (SELECT 1 FROM tmp_skip s WHERE s.geoname_id = d.geoname_id)
              AND NOT EXISTS (SELECT 1 FROM ort o WHERE o.geonames_id = d.geoname_id);
            """, new { Land = land, Umkreis = StandardUmkreisM, Jetzt = jetzt }, tx);

        // 4. ort_quelle fuer neue Orte anlegen.
        await connection.ExecuteAsync(
            """
            INSERT INTO ort_quelle (ort_id, quelle, quell_schluessel, quell_fassung, gueltig_von, zuletzt_gesehen_am)
            SELECT o.ort_id, 'geonames-dump', 'geonames:' || d.geoname_id, @Fassung, @Jetzt, @Jetzt
            FROM tmp_dump d
            JOIN ort o ON o.geonames_id = d.geoname_id AND o.land = @Land
            WHERE NOT EXISTS (
                SELECT 1 FROM ort_quelle q
                WHERE q.quelle = 'geonames-dump'
                  AND q.quell_schluessel = 'geonames:' || d.geoname_id
                  AND q.gueltig_bis IS NULL
            );
            """, new { Land = land, Fassung = dumpFassung, Jetzt = jetzt }, tx);

        // 5. Deaktivierung nur fuer das importierte Land und die importierte Quelle.
        ergebnis.DeaktivierteOrte = await connection.ExecuteAsync(
            """
            UPDATE ort o SET gueltig_bis = @Jetzt
            WHERE o.land = @Land AND o.gueltig_bis IS NULL
              AND EXISTS (
                  SELECT 1 FROM ort_quelle q
                  WHERE q.ort_id = o.ort_id AND q.quelle = 'geonames-dump' AND q.gueltig_bis IS NULL
              )
              AND NOT EXISTS (SELECT 1 FROM tmp_dump d WHERE d.geoname_id = o.geonames_id);
            """, new { Land = land, Jetzt = jetzt }, tx);

        await connection.ExecuteAsync(
            """
            UPDATE ort_quelle q SET gueltig_bis = @Jetzt
            FROM ort o
            WHERE q.ort_id = o.ort_id AND o.land = @Land
              AND q.quelle = 'geonames-dump' AND q.gueltig_bis IS NULL
              AND NOT EXISTS (
                  SELECT 1 FROM tmp_dump d WHERE 'geonames:' || d.geoname_id = q.quell_schluessel
              );
            """, new { Land = land, Jetzt = jetzt }, tx);
    }

    private static async Task ZipPhaseAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction tx,
        string land,
        IReadOnlyList<ZipZeile> zipZeilen,
        string zipFassung,
        DateTimeOffset jetzt,
        OrtsImportErgebnis ergebnis,
        CancellationToken ct)
    {
        var verwaltung = Verwaltungscodes.Lade(land);
        var plzVorher = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM ort_plz WHERE land = @Land;", new { Land = land }, tx);

        var orte = (await connection.QueryAsync<OrtZipKnoten>(
            """
            SELECT ort_id AS OrtId, name_normalisiert AS NameNormalisiert,
                   admin1_code AS Admin1Code, admin2_code AS Admin2Code,
                   feature_class AS FeatureClass, feature_code AS FeatureCode,
                   anker_lat AS AnkerLat, anker_lon AS AnkerLon, hauptort_id AS HauptortId
            FROM ort
            WHERE land = @Land AND gueltig_bis IS NULL;
            """, new { Land = land }, tx)).AsList();

        var nachName = new Dictionary<(string Name, string? Admin1, string? Admin2), List<OrtZipKnoten>>();
        var nachId = new Dictionary<Guid, OrtZipKnoten>();
        foreach (var ort in orte)
        {
            var key = (ort.NameNormalisiert, ort.Admin1Code, ort.Admin2Code);
            if (!nachName.TryGetValue(key, out var liste))
            {
                liste = new List<OrtZipKnoten>();
                nachName[key] = liste;
            }

            liste.Add(ort);
            nachId[ort.OrtId] = ort;
        }

        var schluessel = new HashSet<string>(StringComparer.Ordinal);
        var auto = new Dictionary<(Guid OrtId, string Plz), PlzAutoZeile>();
        var offen = new Dictionary<(string Plz, string Schluessel), PlzOffenZeile>();
        var adminNamen = new Dictionary<(string Admin1, string? Admin2, string? Admin3), (string? Name1, string? Name2, string? Name3)>();

        foreach (var zeile in zipZeilen)
        {
            ct.ThrowIfCancellationRequested();
            var quellSchluessel = $"geonames-zip:{land}:{zeile.Plz}:{zeile.OrtNameNormalisiert}:{zeile.Admin1Code ?? string.Empty}:{zeile.Admin2Code ?? string.Empty}";
            schluessel.Add(quellSchluessel);

            string status;
            Guid? ortId = null;
            string? hinweis = null;

            if (verwaltung is null || !verwaltung.VersucheAdmin1(zeile.Admin1Code, out var dumpAdmin1) || dumpAdmin1 is null)
            {
                status = PlzZuordnung.StatusOffen;
                hinweis = $"Verwaltungscode unbekannt: {zeile.Admin1Code ?? "(leer)"}";
            }
            else
            {
                if (zeile.Admin1Name is not null || zeile.Admin2Name is not null || zeile.Admin3Name is not null)
                {
                    adminNamen[(dumpAdmin1, zeile.Admin2Code, zeile.Admin3Code)] = (zeile.Admin1Name, zeile.Admin2Name, zeile.Admin3Name);
                }

                var key = (zeile.OrtNameNormalisiert, (string?)dumpAdmin1, zeile.Admin2Code);
                var kandidaten = nachName.TryGetValue(key, out var liste) ? liste : new List<OrtZipKnoten>();
                var passend = kandidaten
                    .Where(k => PlzZuordnung.IstSiedlung(k.FeatureClass, k.FeatureCode)
                        && Entfernung.InMetern(k.AnkerLat, k.AnkerLon, zeile.Lat, zeile.Lon) <= PlzSchwellenwertM)
                    .ToList();

                if (passend.Count == 1)
                {
                    status = PlzZuordnung.StatusAutomatisch;
                    ortId = passend[0].OrtId;
                }
                else if (passend.Count > 1)
                {
                    status = PlzZuordnung.StatusOffen;
                    hinweis = $"Mehrdeutig: {passend.Count} Kandidaten";
                }
                else
                {
                    // Ortsteil ueber hauptort_id zum Hauptort fuehren.
                    var hauptorte = new HashSet<Guid>();
                    foreach (var ortsteil in kandidaten.Where(k => k.HauptortId is not null))
                    {
                        if (!nachId.TryGetValue(ortsteil.HauptortId!.Value, out var hauptort))
                        {
                            continue;
                        }

                        if (!PlzZuordnung.IstSiedlung(hauptort.FeatureClass, hauptort.FeatureCode))
                        {
                            continue;
                        }

                        if (!string.Equals(hauptort.Admin1Code, dumpAdmin1, StringComparison.Ordinal)
                            || !string.Equals(hauptort.Admin2Code, zeile.Admin2Code, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        if (Entfernung.InMetern(hauptort.AnkerLat, hauptort.AnkerLon, zeile.Lat, zeile.Lon) <= PlzSchwellenwertM)
                        {
                            hauptorte.Add(hauptort.OrtId);
                        }
                    }

                    if (hauptorte.Count == 1)
                    {
                        status = PlzZuordnung.StatusAutomatisch;
                        ortId = hauptorte.First();
                    }
                    else
                    {
                        status = PlzZuordnung.StatusOffen;
                        hinweis = hauptorte.Count > 1
                            ? $"Mehrdeutig ueber Ortsteil: {hauptorte.Count} Hauptorte"
                            : "Kein eindeutiger Ort";
                    }
                }
            }

            if (status == PlzZuordnung.StatusAutomatisch && ortId is not null)
            {
                auto[(ortId.Value, zeile.Plz)] = new PlzAutoZeile(ortId.Value, land, zeile.Plz, quellSchluessel, zipFassung, jetzt);
            }
            else
            {
                offen[(zeile.Plz, quellSchluessel)] = new PlzOffenZeile(land, zeile.Plz, quellSchluessel, hinweis, zipFassung, jetzt);
            }
        }

        // Schluessel fuer die Deaktivierung in die Temp-Tabelle schreiben.
        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_zip_keys (quell_schluessel) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var s in schluessel)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(s, NpgsqlDbType.Text, ct);
            }

            await writer.CompleteAsync(ct);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_plz_auto (ort_id, land, plz, quell_schluessel, quell_fassung, zuletzt_gesehen_am) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var a in auto.Values)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(a.OrtId, NpgsqlDbType.Uuid, ct);
                await writer.WriteAsync(a.Land, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(a.Plz, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(a.QuellSchluessel, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(a.QuellFassung, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(a.ZuletztGesehenAm, NpgsqlDbType.TimestampTz, ct);
            }

            await writer.CompleteAsync(ct);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_plz_offen (land, plz, quell_schluessel, zuordnung_hinweis, quell_fassung, zuletzt_gesehen_am) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var o in offen.Values)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(o.Land, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(o.Plz, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(o.QuellSchluessel, NpgsqlDbType.Text, ct);
                if (o.Hinweis is null)
                {
                    await writer.WriteNullAsync(ct);
                }
                else
                {
                    await writer.WriteAsync(o.Hinweis, NpgsqlDbType.Text, ct);
                }

                await writer.WriteAsync(o.QuellFassung, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(o.ZuletztGesehenAm, NpgsqlDbType.TimestampTz, ct);
            }

            await writer.CompleteAsync(ct);
        }

        // Eine vorhandene offene Zeile wird uebernommen, wenn sie jetzt eindeutig ist.
        await connection.ExecuteAsync(
            """
            UPDATE ort_plz p SET
                ort_id = a.ort_id,
                zuordnung_status = 'automatisch',
                zuordnung_hinweis = NULL,
                quell_fassung = a.quell_fassung,
                gueltig_bis = NULL,
                zuletzt_gesehen_am = a.zuletzt_gesehen_am
            FROM tmp_plz_auto a
            WHERE p.ort_id IS NULL
              AND p.land = a.land AND p.plz = a.plz AND p.quell_schluessel = a.quell_schluessel;
            """, transaction: tx);

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_plz (ort_id, land, plz, zuordnung_status, zuordnung_hinweis,
                                 quell_schluessel, quell_fassung, gueltig_von, gueltig_bis, zuletzt_gesehen_am)
            SELECT ort_id, land, plz, 'automatisch', NULL,
                   quell_schluessel, quell_fassung, zuletzt_gesehen_am, NULL, zuletzt_gesehen_am
            FROM tmp_plz_auto
            ON CONFLICT (ort_id, land, plz) WHERE ort_id IS NOT NULL DO UPDATE SET
                zuordnung_status = 'automatisch',
                zuordnung_hinweis = NULL,
                quell_schluessel = EXCLUDED.quell_schluessel,
                quell_fassung = EXCLUDED.quell_fassung,
                gueltig_bis = NULL,
                zuletzt_gesehen_am = EXCLUDED.zuletzt_gesehen_am;
            """, transaction: tx);

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_plz (ort_id, land, plz, zuordnung_status, zuordnung_hinweis,
                                 quell_schluessel, quell_fassung, gueltig_von, gueltig_bis, zuletzt_gesehen_am)
            SELECT NULL, land, plz, 'offen', zuordnung_hinweis,
                   quell_schluessel, quell_fassung, zuletzt_gesehen_am, NULL, zuletzt_gesehen_am
            FROM tmp_plz_offen
            ON CONFLICT (land, plz, quell_schluessel) WHERE ort_id IS NULL DO UPDATE SET
                zuordnung_hinweis = EXCLUDED.zuordnung_hinweis,
                quell_fassung = EXCLUDED.quell_fassung,
                gueltig_bis = NULL,
                zuletzt_gesehen_am = EXCLUDED.zuletzt_gesehen_am;
            """, transaction: tx);

        ergebnis.DeaktivierteOrtPlz = await connection.ExecuteAsync(
            """
            UPDATE ort_plz p SET gueltig_bis = @Jetzt
            WHERE p.land = @Land
              AND p.quell_schluessel LIKE 'geonames-zip:%'
              AND p.gueltig_bis IS NULL
              AND NOT EXISTS (SELECT 1 FROM tmp_zip_keys k WHERE k.quell_schluessel = p.quell_schluessel);
            """, new { Land = land, Jetzt = jetzt }, tx);

        var plzNachher = await connection.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM ort_plz WHERE land = @Land;", new { Land = land }, tx);
        ergebnis.AutomatischeOrtPlz = auto.Count;
        ergebnis.OffeneOrtPlz = offen.Count;
        ergebnis.NeueOrtPlz = (int)(plzNachher - plzVorher);
        ergebnis.AktualisierteOrtPlz = Math.Max(0, auto.Count + offen.Count - ergebnis.NeueOrtPlz);

        // Verwaltungsnamen aus der PLZ-Quelle ergaenzen (soweit vorhanden).
        foreach (var eintrag in adminNamen)
        {
            await connection.ExecuteAsync(
                """
                UPDATE ort SET admin1_name = @Name1, admin2_name = @Name2, admin3_name = @Name3
                WHERE land = @Land
                  AND admin1_code = @Admin1
                  AND admin2_code IS NOT DISTINCT FROM @Admin2::text
                  AND admin3_code IS NOT DISTINCT FROM @Admin3::text
                  AND (admin1_name IS DISTINCT FROM @Name1
                    OR admin2_name IS DISTINCT FROM @Name2
                    OR admin3_name IS DISTINCT FROM @Name3);
                """, new
                {
                    Land = land,
                    Admin1 = eintrag.Key.Admin1,
                    Admin2 = eintrag.Key.Admin2,
                    Admin3 = eintrag.Key.Admin3,
                    Name1 = eintrag.Value.Name1,
                    Name2 = eintrag.Value.Name2,
                    Name3 = eintrag.Value.Name3
                }, tx);
        }
    }

    private static async Task NachbarPhaseAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction tx,
        string land,
        string dumpFassung,
        DateTimeOffset jetzt,
        OrtsImportErgebnis ergebnis,
        CancellationToken ct)
    {
        var orte = (await connection.QueryAsync<OrtKnoten>(
            """
            SELECT ort_id AS OrtId, anker_lat AS AnkerLat, anker_lon AS AnkerLon,
                   raster_zelle AS RasterZelle, umkreis_m AS UmkreisM, land AS Land
            FROM ort
            WHERE gueltig_bis IS NULL;
            """, transaction: tx)).AsList();

        var zellen = new Dictionary<int, List<OrtKnoten>>();
        foreach (var ort in orte)
        {
            if (!int.TryParse(ort.RasterZelle, out var zelle))
            {
                continue;
            }

            if (!zellen.TryGetValue(zelle, out var liste))
            {
                liste = new List<OrtKnoten>();
                zellen[zelle] = liste;
            }

            liste.Add(ort);
        }

        await connection.ExecuteAsync(
            "DELETE FROM ort_nachbar WHERE ort_id IN (SELECT ort_id FROM ort WHERE land = @Land);",
            new { Land = land }, tx);
        await connection.ExecuteAsync(
            "DELETE FROM ort_nachbar WHERE nachbar_ort_id IN (SELECT ort_id FROM ort WHERE gueltig_bis IS NOT NULL);",
            transaction: tx);

        await using (var writer = await connection.BeginBinaryImportAsync(
            "COPY tmp_nachbar (ort_id, nachbar_ort_id, entfernung_m, rang) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (var ort in orte)
            {
                ct.ThrowIfCancellationRequested();
                if (!string.Equals(ort.Land, land, StringComparison.Ordinal))
                {
                    continue;
                }

                var radius = ort.UmkreisM;
                var latRad = ort.AnkerLat * Math.PI / 180.0;
                var dLat = radius / 111320.0 + 0.01;
                var dLon = radius / (111320.0 * Math.Max(Math.Cos(latRad), 0.01)) + 0.01;

                var latMin = ZelleLat(ort.AnkerLat - dLat);
                var latMax = ZelleLat(ort.AnkerLat + dLat);
                var lonMin = ZelleLon(ort.AnkerLon - dLon);
                var lonMax = ZelleLon(ort.AnkerLon + dLon);

                var treffer = new List<(int Entfernung, Guid NachbarId)>();
                for (var latZelle = latMin; latZelle <= latMax; latZelle++)
                {
                    for (var lonZelle = lonMin; lonZelle <= lonMax; lonZelle++)
                    {
                        var zelle = (latZelle << Rasterzelle.Zellbits) | lonZelle;
                        if (!zellen.TryGetValue(zelle, out var kandidaten))
                        {
                            continue;
                        }

                        foreach (var kandidat in kandidaten)
                        {
                            if (kandidat.OrtId == ort.OrtId)
                            {
                                continue;
                            }

                            if (Math.Abs(kandidat.AnkerLat - ort.AnkerLat) > dLat
                                || Math.Abs(kandidat.AnkerLon - ort.AnkerLon) > dLon)
                            {
                                continue;
                            }

                            var entfernung = Entfernung.InMetern(ort.AnkerLat, ort.AnkerLon, kandidat.AnkerLat, kandidat.AnkerLon);
                            if (entfernung <= radius)
                            {
                                treffer.Add((entfernung, kandidat.OrtId));
                            }
                        }
                    }
                }

                treffer.Sort(static (a, b) =>
                {
                    var vergleich = a.Entfernung.CompareTo(b.Entfernung);
                    return vergleich != 0 ? vergleich : a.NachbarId.CompareTo(b.NachbarId);
                });

                var anzahl = Math.Min(MaxNachbarn, treffer.Count);
                for (var i = 0; i < anzahl; i++)
                {
                    await writer.StartRowAsync(ct);
                    await writer.WriteAsync(ort.OrtId, NpgsqlDbType.Uuid, ct);
                    await writer.WriteAsync(treffer[i].NachbarId, NpgsqlDbType.Uuid, ct);
                    await writer.WriteAsync(treffer[i].Entfernung, NpgsqlDbType.Integer, ct);
                    await writer.WriteAsync(i + 1, NpgsqlDbType.Integer, ct);
                }
            }

            await writer.CompleteAsync(ct);
        }

        ergebnis.NachbarZeilen = await connection.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM tmp_nachbar;", transaction: tx);

        await connection.ExecuteAsync(
            """
            INSERT INTO ort_nachbar (ort_id, nachbar_ort_id, entfernung_m, rang, berechnet_am, quell_fassung)
            SELECT ort_id, nachbar_ort_id, entfernung_m, rang, @Jetzt, @Fassung
            FROM tmp_nachbar;
            """, new { Jetzt = jetzt, Fassung = dumpFassung }, tx);
    }

    private static async Task SchreibeTextOderNullAsync(NpgsqlBinaryImporter writer, string? wert, CancellationToken ct)
    {
        if (wert is null)
        {
            await writer.WriteNullAsync(ct);
        }
        else
        {
            await writer.WriteAsync(wert, NpgsqlDbType.Text, ct);
        }
    }

    private static int ZelleLat(double lat)
    {
        return Math.Clamp((int)Math.Round((lat + 90.0) / 180.0 * 65535.0, MidpointRounding.AwayFromZero), 0, 65535) >> 4;
    }

    private static int ZelleLon(double lon)
    {
        return Math.Clamp((int)Math.Round((lon + 180.0) / 360.0 * 65535.0, MidpointRounding.AwayFromZero), 0, 65535) >> 4;
    }

    private sealed class OrtKandidat
    {
        public Guid OrtId { get; set; }
        public double AnkerLat { get; set; }
        public double AnkerLon { get; set; }
    }

    private sealed class OrtZipKnoten
    {
        public Guid OrtId { get; set; }
        public string NameNormalisiert { get; set; } = string.Empty;
        public string? Admin1Code { get; set; }
        public string? Admin2Code { get; set; }
        public string FeatureClass { get; set; } = string.Empty;
        public string FeatureCode { get; set; } = string.Empty;
        public double AnkerLat { get; set; }
        public double AnkerLon { get; set; }
        public Guid? HauptortId { get; set; }
    }

    private sealed record PlzAutoZeile(
        Guid OrtId,
        string Land,
        string Plz,
        string QuellSchluessel,
        string QuellFassung,
        DateTimeOffset ZuletztGesehenAm);

    private sealed record PlzOffenZeile(
        string Land,
        string Plz,
        string QuellSchluessel,
        string? Hinweis,
        string QuellFassung,
        DateTimeOffset ZuletztGesehenAm);

    private sealed class OrtKnoten
    {
        public Guid OrtId { get; set; }
        public double AnkerLat { get; set; }
        public double AnkerLon { get; set; }
        public string RasterZelle { get; set; } = string.Empty;
        public int UmkreisM { get; set; }
        public string Land { get; set; } = string.Empty;
    }
}
