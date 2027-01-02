using Dapper;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Ergebnis einer Bezugsart im Bestandsnachzug (E-MYS-197, datastructure.md § 61).</summary>
public sealed record NachzugArtErgebnis(string Art, int Offen, int Eingereiht, int Fehler);

/// <summary>Gesamtergebnis des Bestandsnachzugs.</summary>
public sealed record NachzugErgebnis(IReadOnlyList<NachzugArtErgebnis> Arten)
{
    public int Offen => Arten.Sum(a => a.Offen);
    public int Eingereiht => Arten.Sum(a => a.Eingereiht);
    public int Fehler => Arten.Sum(a => a.Fehler);
}

/// <summary>
/// Bestandsnachzug in den RWI (E-MYS-197, datastructure.md § 61). Ermittelt den Bestand per SQL
/// und reiht fehlende Knoten und Verhältnisse über die vorhandenen Abläufe und Nachhol-Listen ein.
/// Idempotent: ein zweiter Lauf reiht nichts Neues ein. Ein RWI-Ausfall ist kein Fehler; die
/// Einträge bleiben in der Nachhol-Liste stehen. Keine Inhalte, keine Löschungen, kein Widerruf.
/// </summary>
public sealed class NachzugAblauf
{
    public static readonly IReadOnlyList<string> Arten = new[]
    {
        "beitrag",
        "kontakt",
        "mitglied_von",
        "blockiert",
        "kommentar",
        "thema",
        "standort_von"
    };

    private readonly MysDb _db;
    private readonly RwiVerhaeltnisAblaeufe _verhaeltnisse;
    private readonly BeitragRepository _beitraege;

    public NachzugAblauf(MysDb db, RwiVerhaeltnisAblaeufe verhaeltnisse)
    {
        _db = db;
        _verhaeltnisse = verhaeltnisse;
        _beitraege = new BeitragRepository(db);
    }

    public async Task<NachzugErgebnis> AusfuehrenAsync(
        bool probelauf = false,
        int grenze = 200,
        string? art = null,
        CancellationToken cancellationToken = default)
    {
        if (grenze <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(grenze));
        }

        IReadOnlyList<string> auswahl;
        if (art is null)
        {
            auswahl = Arten;
        }
        else
        {
            if (!Arten.Contains(art))
            {
                throw new ArgumentException($"Unbekannte Bezugsart: {art}", nameof(art));
            }

            auswahl = new[] { art };
        }

        var ergebnisse = new List<NachzugArtErgebnis>();
        foreach (var bezugsart in auswahl)
        {
            ergebnisse.Add(await BearbeiteArtAsync(bezugsart, probelauf, grenze, cancellationToken));
        }

        return new NachzugErgebnis(ergebnisse);
    }

    private Task<NachzugArtErgebnis> BearbeiteArtAsync(
        string art,
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken) => art switch
    {
        "beitrag" => BeitragAsync(probelauf, grenze, cancellationToken),
        "kontakt" => KontaktAsync(probelauf, grenze, cancellationToken),
        "mitglied_von" => MitgliedVonAsync(probelauf, grenze, cancellationToken),
        "blockiert" => BlockiertAsync(probelauf, grenze, cancellationToken),
        "kommentar" => KommentarAsync(probelauf, grenze, cancellationToken),
        "thema" => ThemaAsync(probelauf, grenze, cancellationToken),
        "standort_von" => StandortVonAsync(probelauf, grenze, cancellationToken),
        _ => throw new ArgumentException($"Unbekannte Bezugsart: {art}", nameof(art))
    };

    private async Task<HashSet<Guid>> VorhandeneVerhaeltnisseAsync(string bezug)
    {
        using var connection = _db.Oeffne();
        var ids = await connection.QueryAsync<Guid>(
            """
            SELECT DISTINCT verhaeltnis_guid
            FROM rwi_nachhol
            WHERE bezug = @Bezug AND richtung = 'an';
            """,
            new { Bezug = bezug });
        return ids.ToHashSet();
    }

    private async Task<NachzugArtErgebnis> BeitragAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        using var connection = _db.Oeffne();
        var ids = (await connection.QueryAsync<Guid>(
            """
            SELECT beitrag_id
            FROM beitrag
            WHERE zustand = 'veroeffentlicht'
              AND (rwi_kennung IS NULL OR rwi_kennung = '')
            ORDER BY beitrag_id;
            """)).AsList();

        var offen = ids.Take(grenze).ToList();
        var eingereiht = 0;
        var fehler = 0;

        if (!probelauf)
        {
            foreach (var beitragId in offen)
            {
                try
                {
                    var beitrag = await _beitraege.LesenAsync(beitragId);
                    if (beitrag is null)
                    {
                        fehler++;
                        continue;
                    }

                    var hashtags = await _beitraege.HashtagsLesenAsync(beitragId);
                    await _verhaeltnisse.EinreihenBeitragAsync(beitrag, hashtags, cancellationToken);
                    // Ohne rwi_kennung reiht EinreihenBeitragAsync nichts ein; der Bestand bleibt offen.
                    if (!string.IsNullOrWhiteSpace(beitrag.RwiKennung))
                    {
                        eingereiht++;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("beitrag", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> KontaktAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("kontakt");
        using var connection = _db.Oeffne();
        var zeilen = (await connection.QueryAsync<KontaktZeile>(
            """
            SELECT von_konto_id AS VonKontoId, an_konto_id AS AnKontoId
            FROM kontaktanfrage
            WHERE zustand = 'angenommen'
            ORDER BY kontaktanfrage_id;
            """)).AsList();

        var offen = zeilen
            .Where(z => !vorhanden.Contains(VerhaeltnisKennung.Kontakt(z.VonKontoId, z.AnKontoId)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var zeile in offen)
            {
                try
                {
                    await _verhaeltnisse.EinreihenKontaktAsync(zeile.VonKontoId, zeile.AnKontoId, cancellationToken);
                    eingereiht++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("kontakt", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> MitgliedVonAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("mitglied_von");
        using var connection = _db.Oeffne();
        var zeilen = (await connection.QueryAsync<MitgliedZeile>(
            """
            SELECT gruppe_id AS GruppeId, konto_id AS KontoId
            FROM gruppe_mitglied
            ORDER BY gruppe_id, konto_id;
            """)).AsList();

        var offen = zeilen
            .Where(z => !vorhanden.Contains(VerhaeltnisKennung.MitgliedVon(z.GruppeId)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var zeile in offen)
            {
                try
                {
                    await _verhaeltnisse.EinreihenMitgliedVonAsync(zeile.GruppeId, zeile.KontoId, cancellationToken);
                    eingereiht++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("mitglied_von", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> BlockiertAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("blockiert");
        using var connection = _db.Oeffne();
        var zeilen = (await connection.QueryAsync<SperreZeile>(
            """
            SELECT sperrer_konto_id AS SperrerKontoId, gesperrtes_konto_id AS GesperrtesKontoId
            FROM sperre
            WHERE gueltig_bis IS NULL
            ORDER BY sperre_id;
            """)).AsList();

        var offen = zeilen
            .Where(z => !vorhanden.Contains(VerhaeltnisKennung.Blockiert(z.SperrerKontoId, z.GesperrtesKontoId)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var zeile in offen)
            {
                try
                {
                    await _verhaeltnisse.EinreihenBlockiertAsync(
                        zeile.SperrerKontoId, zeile.GesperrtesKontoId, cancellationToken);
                    eingereiht++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("blockiert", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> KommentarAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("kommentar");
        using var connection = _db.Oeffne();
        var zeilen = (await connection.QueryAsync<AntwortZeile>(
            """
            SELECT beitrag_id AS BeitragId, elternbeitrag_id AS ElternbeitragId
            FROM beitrag
            WHERE zustand = 'veroeffentlicht'
              AND elternbeitrag_id IS NOT NULL
              AND rwi_kennung IS NOT NULL
              AND rwi_kennung <> ''
            ORDER BY beitrag_id;
            """)).AsList();

        var offen = zeilen
            .Where(z => !vorhanden.Contains(VerhaeltnisKennung.Kommentar(z.ElternbeitragId)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var zeile in offen)
            {
                try
                {
                    var antwort = await _beitraege.LesenAsync(zeile.BeitragId);
                    var eltern = await _beitraege.LesenAsync(zeile.ElternbeitragId);
                    if (antwort is null || eltern is null)
                    {
                        fehler++;
                        continue;
                    }

                    await _verhaeltnisse.EinreihenAntwortAsync(antwort, eltern, cancellationToken);
                    eingereiht++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("kommentar", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> ThemaAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("thema");
        using var connection = _db.Oeffne();
        var zeilen = (await connection.QueryAsync<ThemaZeile>(
            """
            SELECT bh.beitrag_id AS BeitragId, h.tag AS Tag
            FROM beitrag_hashtag bh
            JOIN hashtag h ON h.hashtag_id = bh.hashtag_id
            JOIN beitrag b ON b.beitrag_id = bh.beitrag_id
            WHERE b.zustand = 'veroeffentlicht'
              AND b.rwi_kennung IS NOT NULL
              AND b.rwi_kennung <> ''
            ORDER BY bh.beitrag_id, h.tag;
            """)).AsList();

        var offen = zeilen
            .Where(z => !vorhanden.Contains(VerhaeltnisKennung.Thema(z.Tag)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var gruppe in offen.GroupBy(z => z.BeitragId))
            {
                try
                {
                    var beitrag = await _beitraege.LesenAsync(gruppe.Key);
                    if (beitrag is null)
                    {
                        fehler += gruppe.Count();
                        continue;
                    }

                    var hashtags = await _beitraege.HashtagsLesenAsync(gruppe.Key);
                    await _verhaeltnisse.EinreihenBeitragAsync(beitrag, hashtags, cancellationToken);
                    eingereiht += gruppe.Count();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler += gruppe.Count();
                }
            }
        }

        return new NachzugArtErgebnis("thema", offen.Count, eingereiht, fehler);
    }

    private async Task<NachzugArtErgebnis> StandortVonAsync(
        bool probelauf,
        int grenze,
        CancellationToken cancellationToken)
    {
        var vorhanden = await VorhandeneVerhaeltnisseAsync("standort_von");
        using var connection = _db.Oeffne();
        var ids = (await connection.QueryAsync<Guid>(
            """
            SELECT beitrag_id
            FROM beitrag
            WHERE zustand = 'veroeffentlicht'
              AND rwi_kennung IS NOT NULL
              AND rwi_kennung <> ''
            ORDER BY beitrag_id;
            """)).AsList();

        var offen = ids
            .Where(id => !vorhanden.Contains(VerhaeltnisKennung.Standort(id)))
            .Take(grenze)
            .ToList();

        var eingereiht = 0;
        var fehler = 0;
        if (!probelauf)
        {
            foreach (var beitragId in offen)
            {
                try
                {
                    var beitrag = await _beitraege.LesenAsync(beitragId);
                    if (beitrag is null)
                    {
                        fehler++;
                        continue;
                    }

                    var hashtags = await _beitraege.HashtagsLesenAsync(beitragId);
                    await _verhaeltnisse.EinreihenBeitragAsync(beitrag, hashtags, cancellationToken);
                    eingereiht++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    fehler++;
                }
            }
        }

        return new NachzugArtErgebnis("standort_von", offen.Count, eingereiht, fehler);
    }

    private sealed class KontaktZeile
    {
        public Guid VonKontoId { get; set; }
        public Guid AnKontoId { get; set; }
    }

    private sealed class MitgliedZeile
    {
        public Guid GruppeId { get; set; }
        public Guid KontoId { get; set; }
    }

    private sealed class SperreZeile
    {
        public Guid SperrerKontoId { get; set; }
        public Guid GesperrtesKontoId { get; set; }
    }

    private sealed class AntwortZeile
    {
        public Guid BeitragId { get; set; }
        public Guid ElternbeitragId { get; set; }
    }

    private sealed class ThemaZeile
    {
        public Guid BeitragId { get; set; }
        public string Tag { get; set; } = string.Empty;
    }
}
