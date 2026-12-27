using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data.Umzug;

/// <summary>
/// Lesezugriff auf die Weiterleitungstabelle (datastructure.md § 50). Geschrieben wird sie
/// ausschliesslich im Umzugslauf (Schritt 5), damit der Umzug atomar bleibt.
/// </summary>
public sealed class WeiterleitungRepository
{
    private readonly MysDb _db;

    public WeiterleitungRepository(MysDb db)
    {
        _db = db;
    }

    public async Task<WeiterleitungEintrag?> FindeNachAlterAdresseAsync(string alteAdresse)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<WeiterleitungEintrag>(
            """
            SELECT alte_adresse AS AlteAdresse,
                   neue_adresse AS NeueAdresse,
                   neue_kennung AS NeueKennung,
                   beitrag_id AS BeitragId,
                   angelegt_am AS AngelegtAm
            FROM weiterleitung
            WHERE alte_adresse = @alteAdresse;
            """,
            new { alteAdresse });
    }

    public async Task<IReadOnlyList<WeiterleitungEintrag>> LesenAsync()
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<WeiterleitungEintrag>(
            """
            SELECT alte_adresse AS AlteAdresse,
                   neue_adresse AS NeueAdresse,
                   neue_kennung AS NeueKennung,
                   beitrag_id AS BeitragId,
                   angelegt_am AS AngelegtAm
            FROM weiterleitung
            ORDER BY alte_adresse;
            """);
        return rows.AsList();
    }

    public async Task<int> AnzahlAsync()
    {
        using var connection = _db.Oeffne();
        return await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM weiterleitung;");
    }
}
