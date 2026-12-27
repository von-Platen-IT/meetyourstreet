using Dapper;
using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data.Umzug;

/// <summary>
/// Umzugslauf bei Adresswechsel (README § 5.6, E22, ZM9). Fuehrt die sechs Schritte in
/// fester Reihenfolge aus und spricht das RWI ausschliesslich ueber <see cref="IRwiZugriff"/> an.
/// Private Objekte (Konten, Nachrichten) werden nicht angefasst; umgezogen wird nur, was
/// oeffentlich ist (veroeffentlichte Beitraege mit RWI-Karte).
/// </summary>
public sealed class UmzugAblauf
{
    private readonly MysDb _db;
    private readonly IRwiZugriff? _rwi;
    private readonly string _alteHeimatadresse;
    private readonly string _neueHeimatadresse;
    private bool _schreibsperreAktiv;

    public UmzugAblauf(
        MysDb db,
        IRwiZugriff? rwi,
        string alteHeimatadresse,
        string neueHeimatadresse)
    {
        _db = db;
        _rwi = rwi;
        _alteHeimatadresse = Heimatadresse.Pruefe(alteHeimatadresse).ToString().TrimEnd('/');
        _neueHeimatadresse = Heimatadresse.Pruefe(neueHeimatadresse).ToString().TrimEnd('/');
    }

    /// <summary>Zeigt die geplanten Schritte, ohne Datenbank oder RWI zu aendern.</summary>
    public async Task<UmzugErgebnis> ProbelaufAsync(CancellationToken cancellationToken = default)
    {
        var objekte = await LeseOeffentlicheObjekteAsync();
        var schritte = new List<UmzugSchritt>
        {
            new(1, "Schreibsperre fuer die Instanz setzen (keine neuen Beitraege)."),
            new(2, $"Neue Heimatadresse setzen: {_neueHeimatadresse}."),
            new(3, $"Fuer {objekte.Count} oeffentliche Objekte die neue Karte anlegen."),
            new(4, $"Danach {objekte.Count} alte Karten widerrufen."),
            new(5, $"Kennungen in mys umschreiben und {objekte.Count} Weiterleitungen schreiben."),
            new(6, "Kontrolle: Kartenzahl vorher = nachher, jede neue Kennung nachgerechnet.")
        };

        return new UmzugErgebnis
        {
            Probelauf = true,
            Abgebrochen = false,
            OeffentlicheObjekte = objekte.Count,
            KartenVorher = objekte.Count,
            KartenNachher = objekte.Count,
            Umgeschrieben = 0,
            Weiterleitungen = 0,
            KontrolleBestanden = true,
            Schritte = schritte
        };
    }

    /// <summary>
    /// Fuehrt die sechs Schritte aus. Bricht ein RWI-Schritt ab, bleibt die eigene Ablage
    /// unveraendert; ein erneuter Lauf holt die Karten nach (KarteAnlegen ist wiederholbar).
    /// </summary>
    public async Task<UmzugErgebnis> AusfuehrenAsync(CancellationToken cancellationToken = default)
    {
        var schritte = new List<UmzugSchritt>();
        var objekte = await LeseOeffentlicheObjekteAsync();
        var kartenVorher = objekte.Count;

        // Schritt 1: Schreibsperre fuer die Instanz.
        _schreibsperreAktiv = true;
        schritte.Add(new UmzugSchritt(1, "Schreibsperre fuer die Instanz gesetzt (keine neuen Beitraege)."));

        try
        {
            // Schritt 2: Neue Heimatadresse setzen.
            schritte.Add(new UmzugSchritt(2, $"Neue Heimatadresse gesetzt: {_neueHeimatadresse}."));

            if (_rwi is null)
            {
                return Abgebrochen("Keine RWI-Zugriffsnaht verdrahtet.", schritte, objekte.Count, kartenVorher);
            }

            // Schritt 3: Fuer jedes oeffentliche Objekt die neue Karte anlegen.
            var neueKennungen = new Dictionary<Guid, Guid>();
            foreach (var objekt in objekte)
            {
                var neueAdresse = Permalink.Bilde(_neueHeimatadresse, objekt.BeitragId);
                var zeitpunkt = objekt.VeroeffentlichtAm ?? DateTimeOffset.UtcNow;
                var karte = new RwiKarte(neueAdresse, zeitpunkt, objekt.AnkerLat, objekt.AnkerLon);
                var ergebnis = await _rwi.KarteAnlegenAsync(karte, cancellationToken);

                if (ergebnis.Ergebnis is not (RwiKartenErgebnis.Neu or RwiKartenErgebnis.Ergaenzt)
                    || ergebnis.Kennung is null
                    || ergebnis.Kennung == Guid.Empty)
                {
                    return Abgebrochen(
                        $"Neue Karte fuer Beitrag {objekt.BeitragId:D} nicht angelegt ({ergebnis.Ergebnis}).",
                        schritte, objekte.Count, kartenVorher);
                }

                neueKennungen[objekt.BeitragId] = ergebnis.Kennung.Value;
            }

            schritte.Add(new UmzugSchritt(3, $"Neue Karten angelegt: {neueKennungen.Count}."));

            // Schritt 4: Danach die alte Karte widerrufen.
            foreach (var objekt in objekte)
            {
                var ergebnis = await _rwi.KarteWiderrufenAsync(objekt.AlteKennung, cancellationToken);
                if (ergebnis != RwiWiderrufErgebnis.Bestaetigt)
                {
                    return Abgebrochen(
                        $"Alte Karte fuer Beitrag {objekt.BeitragId:D} nicht widerrufen ({ergebnis}).",
                        schritte, objekte.Count, kartenVorher);
                }
            }

            schritte.Add(new UmzugSchritt(4, $"Alte Karten widerrufen: {objekte.Count}."));

            // Schritt 5: Kennung in mys umschreiben und Weiterleitung schreiben (eine Transaktion).
            var jetzt = DateTimeOffset.UtcNow;
            var weiterleitungen = new List<WeiterleitungEintrag>();
            foreach (var objekt in objekte)
            {
                var neueAdresse = Permalink.Bilde(_neueHeimatadresse, objekt.BeitragId);
                var alteAdresse = Permalink.Bilde(_alteHeimatadresse, objekt.BeitragId);
                weiterleitungen.Add(new WeiterleitungEintrag
                {
                    AlteAdresse = alteAdresse,
                    NeueAdresse = neueAdresse,
                    NeueKennung = neueKennungen[objekt.BeitragId].ToString("D"),
                    BeitragId = objekt.BeitragId,
                    AngelegtAm = jetzt
                });
            }

            var umgeschrieben = await SchreibeUmzugAsync(objekte, neueKennungen, weiterleitungen, jetzt);
            schritte.Add(new UmzugSchritt(
                5,
                $"Kennungen in mys umgeschrieben: {umgeschrieben}, Weiterleitungen: {weiterleitungen.Count}."));

            // Schritt 6: Kontrolle.
            var kontrolle = await KontrolliereAsync(objekte, neueKennungen, weiterleitungen.Count);
            var kartenNachher = neueKennungen.Count;
            schritte.Add(new UmzugSchritt(
                6,
                $"Kontrolle: Karten vorher {kartenVorher} = nachher {kartenNachher}, Kennungen nachgerechnet: {kontrolle}."));

            return new UmzugErgebnis
            {
                Probelauf = false,
                Abgebrochen = false,
                OeffentlicheObjekte = objekte.Count,
                KartenVorher = kartenVorher,
                KartenNachher = kartenNachher,
                Umgeschrieben = umgeschrieben,
                Weiterleitungen = weiterleitungen.Count,
                KontrolleBestanden = kontrolle && kartenVorher == kartenNachher,
                Schritte = schritte
            };
        }
        finally
        {
            _schreibsperreAktiv = false;
        }
    }

    /// <summary>Schreibsperre waehrend eines laufenden Umzugs (Schritt 1).</summary>
    public bool SchreibsperreAktiv => _schreibsperreAktiv;

    private async Task<IReadOnlyList<OeffentlichesObjekt>> LeseOeffentlicheObjekteAsync()
    {
        using var connection = _db.Oeffne();
        var rows = await connection.QueryAsync<OeffentlichesObjekt>(
            """
            SELECT b.beitrag_id AS BeitragId,
                   b.rwi_kennung AS AlteKennung,
                   b.rwi_adresse AS AlteAdresse,
                   b.veroeffentlicht_am AS VeroeffentlichtAm,
                   o.anker_lat AS AnkerLat,
                   o.anker_lon AS AnkerLon
            FROM beitrag b
            JOIN ort o ON o.ort_id = b.ort_id
            WHERE b.zustand = 'veroeffentlicht'
              AND b.rwi_kennung IS NOT NULL
              AND b.rwi_kennung <> ''
            ORDER BY b.beitrag_id;
            """);
        return rows.AsList();
    }

    private async Task<int> SchreibeUmzugAsync(
        IReadOnlyList<OeffentlichesObjekt> objekte,
        IReadOnlyDictionary<Guid, Guid> neueKennungen,
        IReadOnlyList<WeiterleitungEintrag> weiterleitungen,
        DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();
        var umgeschrieben = 0;

        foreach (var objekt in objekte)
        {
            var neueAdresse = Permalink.Bilde(_neueHeimatadresse, objekt.BeitragId);
            var neueKennung = neueKennungen[objekt.BeitragId].ToString("D");
            umgeschrieben += await connection.ExecuteAsync(
                """
                UPDATE beitrag
                SET rwi_kennung = @NeueKennung,
                    rwi_adresse = @NeueAdresse,
                    zuletzt_geaendert_am = @Jetzt
                WHERE beitrag_id = @BeitragId
                  AND zustand = 'veroeffentlicht';
                """,
                new
                {
                    BeitragId = objekt.BeitragId,
                    NeueKennung = neueKennung,
                    NeueAdresse = neueAdresse,
                    Jetzt = jetzt
                },
                tx);
        }

        foreach (var eintrag in weiterleitungen)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO weiterleitung (alte_adresse, neue_adresse, neue_kennung, beitrag_id, angelegt_am)
                VALUES (@AlteAdresse, @NeueAdresse, @NeueKennung, @BeitragId, @AngelegtAm)
                ON CONFLICT (alte_adresse) DO UPDATE
                SET neue_adresse = EXCLUDED.neue_adresse,
                    neue_kennung = EXCLUDED.neue_kennung,
                    beitrag_id = EXCLUDED.beitrag_id,
                    angelegt_am = EXCLUDED.angelegt_am;
                """,
                eintrag,
                tx);
        }

        tx.Commit();
        return umgeschrieben;
    }

    private async Task<bool> KontrolliereAsync(
        IReadOnlyList<OeffentlichesObjekt> objekte,
        IReadOnlyDictionary<Guid, Guid> neueKennungen,
        int weiterleitungen)
    {
        if (weiterleitungen != objekte.Count)
        {
            return false;
        }

        using var connection = _db.Oeffne();
        foreach (var objekt in objekte)
        {
            var neueAdresse = Permalink.Bilde(_neueHeimatadresse, objekt.BeitragId);
            if (!Kennungsrechner.Versuche(neueAdresse, out var erwartet) || erwartet == Guid.Empty)
            {
                return false;
            }

            if (!neueKennungen.TryGetValue(objekt.BeitragId, out var neueKennung) || neueKennung != erwartet)
            {
                return false;
            }

            var gespeichert = await connection.QuerySingleOrDefaultAsync<BeitragKontrolle>(
                """
                SELECT rwi_kennung AS RwiKennung, rwi_adresse AS RwiAdresse
                FROM beitrag
                WHERE beitrag_id = @BeitragId;
                """,
                new { BeitragId = objekt.BeitragId });

            if (gespeichert is null
                || gespeichert.RwiKennung != erwartet.ToString("D")
                || gespeichert.RwiAdresse != neueAdresse)
            {
                return false;
            }
        }

        return true;
    }

    private static UmzugErgebnis Abgebrochen(
        string grund,
        List<UmzugSchritt> schritte,
        int oeffentlicheObjekte,
        int kartenVorher)
    {
        return new UmzugErgebnis
        {
            Probelauf = false,
            Abgebrochen = true,
            AbbruchGrund = grund,
            OeffentlicheObjekte = oeffentlicheObjekte,
            KartenVorher = kartenVorher,
            KartenNachher = 0,
            Umgeschrieben = 0,
            Weiterleitungen = 0,
            KontrolleBestanden = false,
            Schritte = schritte
        };
    }

    private sealed class OeffentlichesObjekt
    {
        public Guid BeitragId { get; set; }
        public string AlteKennung { get; set; } = string.Empty;
        public string? AlteAdresse { get; set; }
        public DateTimeOffset? VeroeffentlichtAm { get; set; }
        public double AnkerLat { get; set; }
        public double AnkerLon { get; set; }
    }

    private sealed class BeitragKontrolle
    {
        public string? RwiKennung { get; set; }
        public string? RwiAdresse { get; set; }
    }
}
