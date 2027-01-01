using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Fehlerart beim Anlegen eines Aushangs (M06, E29), beim Antworten (M08) und beim Loeschen (M09).</summary>
public enum BeitragAnlegenFehler
{
    Keiner,
    Eingabe,
    Konflikt,
    Ausfall,
    NichtGefunden,
    NichtErlaubt,
    ReichweiteGeerbt
}

/// <summary>
/// Ergebnis des Loeschvorgangs (M09, ZM5, IDEMPOTENZ-01): geloescht/bereits geloescht und Fehlerart.
/// </summary>
public sealed record BeitragLoeschenErgebnis(
    bool Geloescht,
    bool BereitsGeloescht,
    BeitragAnlegenFehler Fehler);

/// <summary>
/// Ergebnis der Bearbeitung des Beitragstexts (E-MYS-40): geaendert, Zustand, bearbeitet_am und Fehlerart.
/// </summary>
public sealed record BeitragBearbeitenErgebnis(
    bool Geaendert,
    string? Zustand,
    DateTimeOffset? BearbeitetAm,
    BeitragAnlegenFehler Fehler);

/// <summary>
/// Ergebnis des Anlegevorgangs (M06, E29): Kennung, neu/wiederholt, veroeffentlicht/gesichert
/// und Fehlerart.
/// </summary>
public sealed record BeitragAnlegenErgebnis(
    Guid? BeitragId,
    bool Neu,
    bool Veroeffentlicht,
    BeitragAnlegenFehler Fehler);

/// <summary>
/// Ablauf WP-05 Teil 2: den gesicherten Beitrag indexieren (E29, E-MYS-11 bis E-MYS-13).
/// Der Zustand bleibt unveroeffentlicht; Veroeffentlichen folgt in Teil 3.
/// </summary>
public sealed class BeitragAblaeufe
{
    private readonly BeitragRepository _beitraege;
    private readonly OrtRepository _orte;
    private readonly IRwiZugriff? _rwi;
    private readonly string? _heimatadresse;
    private readonly RwiVerhaeltnisAblaeufe? _verhaeltnisse;

    public BeitragAblaeufe(
        BeitragRepository beitraege,
        OrtRepository orte,
        IRwiZugriff? rwi,
        string? heimatadresse,
        RwiVerhaeltnisAblaeufe? verhaeltnisse = null)
    {
        _beitraege = beitraege;
        _orte = orte;
        _rwi = rwi;
        _heimatadresse = heimatadresse;
        _verhaeltnisse = verhaeltnisse;
    }

    /// <summary>
    /// Legt einen Aushang an (M06, E29): prueft Text und Art, sichert lokal, indexiert und
    /// veroeffentlicht. Der Ort ist die bestaetigte Ortszugehoerigkeit des Kontos. Derselbe
    /// idempotenz_schluessel mit demselben Inhalt liefert denselben Beitrag (wiederholt);
    /// abweichender Inhalt ist ein Konflikt. Bei RWI-Ausfall bleibt der Beitrag lokal gesichert
    /// (unveroeffentlicht/nicht_indexiert) und der Abgleichlauf holt die Veroeffentlichung nach.
    /// </summary>
    public async Task<BeitragAnlegenErgebnis> AnlegenAsync(
        Guid verfasserKontoId,
        Guid ortId,
        string? art,
        string? text,
        string? idempotenzSchluessel,
        CancellationToken cancellationToken = default,
        string? ortNennung = null,
        double? geoLat = null,
        double? geoLon = null,
        DateTimeOffset? zeitpunktAm = null,
        string? treffpunktart = null,
        Guid? gruppeId = null)
    {
        if (verfasserKontoId == Guid.Empty || ortId == Guid.Empty)
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        var artWert = BeitragRegeln.ArtNormalisieren(art);
        var treffpunktartWert = BeitragRegeln.TreffpunktartNormalisieren(treffpunktart);
        if (!BeitragRegeln.IstTreffpunktart(treffpunktartWert))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }
        var ortNennungWert = string.IsNullOrWhiteSpace(ortNennung) ? null : ortNennung.Trim();
        if (!BeitragRegeln.IstOrtsnennungGueltig(ortNennungWert))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        if (!BeitragRegeln.IstStandortGueltig(geoLat, geoLon))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        var zeitpunktWert = Zeitpunkt.NachUtc(zeitpunktAm);
        if (!BeitragRegeln.IstZeitpunktGueltig(zeitpunktWert))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        if (!BeitragRegeln.IstTextGueltig(text))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        if (string.IsNullOrWhiteSpace(idempotenzSchluessel))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        var jetzt = DateTimeOffset.UtcNow;
        var eintrag = new BeitragEintrag
        {
            VerfasserKontoId = verfasserKontoId,
            OrtId = ortId,
            Art = artWert,
            Treffpunktart = treffpunktartWert,
            OrtNennung = ortNennungWert,
            GeoLat = geoLat,
            GeoLon = geoLon,
            ZeitpunktAm = zeitpunktWert,
            Text = text,
            GruppeId = gruppeId,
            Zustand = BeitragRegeln.ZustandUnveroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            IdempotenzSchluessel = idempotenzSchluessel,
            ErstelltAm = jetzt,
            ZuletztGeaendertAm = jetzt
        };

        Guid beitragId;
        try
        {
            beitragId = await _beitraege.SichernAsync(eintrag);
        }
        catch (BeitragKonfliktException)
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Konflikt);
        }

        var gespeichert = await _beitraege.LesenAsync(beitragId);
        var neu = gespeichert is not null
            && gespeichert.ErstelltAm.ToUnixTimeMilliseconds() == jetzt.ToUnixTimeMilliseconds();

        if (gespeichert is not null && gespeichert.Zustand == BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, true, BeitragAnlegenFehler.Keiner);
        }

        bool indexiert;
        try
        {
            indexiert = await IndexierenAsync(beitragId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        if (!indexiert)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        var veroeffentlicht = await VeroeffentlichenAsync(beitragId);
        if (!veroeffentlicht)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        return new BeitragAnlegenErgebnis(beitragId, neu, true, BeitragAnlegenFehler.Keiner);
    }

    /// <summary>
    /// Beantwortet einen veroeffentlichten Aushang (M08, E-MYS-37): prueft den Elternteil
    /// (unbekannt oder nicht veroeffentlicht -> NichtGefunden), Text und Schluessel, baut einen
    /// eigenen Beitrag mit elternbeitrag_id und erbt Art und Ort vom Elternteil. Danach
    /// SichernAsync, IndexierenAsync und VeroeffentlichenAsync (E29). Idempotenz und Konflikt
    /// liegen in SichernAsync. Bei RWI-Ausfall bleibt die Antwort lokal gesichert.
    /// </summary>
    public async Task<BeitragAnlegenErgebnis> AntwortenAsync(
        Guid elternbeitragId,
        Guid verfasserKontoId,
        string? text,
        string? idempotenzSchluessel,
        CancellationToken cancellationToken = default)
    {
        if (elternbeitragId == Guid.Empty || verfasserKontoId == Guid.Empty)
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        var elternteil = await _beitraege.LesenAsync(elternbeitragId);
        if (elternteil is null || elternteil.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.NichtGefunden);
        }

        if (!BeitragRegeln.IstTextGueltig(text))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        if (string.IsNullOrWhiteSpace(idempotenzSchluessel))
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Eingabe);
        }

        var jetzt = DateTimeOffset.UtcNow;
        var eintrag = new BeitragEintrag
        {
            VerfasserKontoId = verfasserKontoId,
            OrtId = elternteil.OrtId,
            Art = elternteil.Art,
            Kreis = elternteil.Kreis,
            Text = text,
            ElternbeitragId = elternbeitragId,
            Zustand = BeitragRegeln.ZustandUnveroeffentlicht,
            VeroeffentlichungsStatus = BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert,
            IdempotenzSchluessel = idempotenzSchluessel,
            ErstelltAm = jetzt,
            ZuletztGeaendertAm = jetzt
        };

        Guid beitragId;
        try
        {
            beitragId = await _beitraege.SichernAsync(eintrag);
        }
        catch (BeitragKonfliktException)
        {
            return new BeitragAnlegenErgebnis(null, false, false, BeitragAnlegenFehler.Konflikt);
        }

        var gespeichert = await _beitraege.LesenAsync(beitragId);
        var neu = gespeichert is not null
            && gespeichert.ErstelltAm.ToUnixTimeMilliseconds() == jetzt.ToUnixTimeMilliseconds();

        if (gespeichert is not null && gespeichert.Zustand == BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, true, BeitragAnlegenFehler.Keiner);
        }

        bool indexiert;
        try
        {
            indexiert = await IndexierenAsync(beitragId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        if (!indexiert)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        var veroeffentlicht = await VeroeffentlichenAsync(beitragId);
        if (!veroeffentlicht)
        {
            return new BeitragAnlegenErgebnis(beitragId, neu, false, BeitragAnlegenFehler.Ausfall);
        }

        return new BeitragAnlegenErgebnis(beitragId, neu, true, BeitragAnlegenFehler.Keiner);
    }

    /// <summary>
    /// Liest Beitrag und Ort, bildet den Permalink, legt die Indexkarte ueber die Zugriffsnaht an
    /// und schreibt das Ergebnis nach E-MYS-13 fort. Ohne Zugriffsnaht bleibt der Beitrag unveraendert.
    /// </summary>
    public async Task<bool> IndexierenAsync(Guid beitragId, CancellationToken cancellationToken = default)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId)
            ?? throw new InvalidOperationException("Beitrag nicht gefunden.");

        var ort = await _orte.LesenAsync(beitrag.OrtId)
            ?? throw new InvalidOperationException("Ort nicht gefunden.");

        var adresse = Permalink.Bilde(_heimatadresse, beitrag.BeitragId);
        if (_rwi is null)
        {
            return false;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var zeitpunkt = beitrag.VeroeffentlichtAm ?? jetzt;
        var karte = new RwiKarte(adresse, zeitpunkt, ort.AnkerLat, ort.AnkerLon);
        var ergebnis = await _rwi.KarteAnlegenAsync(karte, cancellationToken);

        switch (ergebnis.Ergebnis)
        {
            case RwiKartenErgebnis.Neu:
            case RwiKartenErgebnis.Ergaenzt:
                if (ergebnis.Kennung is null || ergebnis.Kennung == Guid.Empty)
                {
                    return false;
                }

                return await _beitraege.IndexierungFortschreibenAsync(
                    beitragId,
                    ergebnis.Kennung.Value.ToString("D"),
                    adresse,
                    jetzt,
                    jetzt);
            case RwiKartenErgebnis.Kollision:
            case RwiKartenErgebnis.Unbrauchbar:
                return await _beitraege.IndexierungFehlgeschlagenAsync(beitragId, jetzt);
            default:
                return false;
        }
    }

    /// <summary>
    /// Veroeffentlicht einen indexierten Beitrag in mys (E29, E-MYS-14, datastructure.md § 30-32).
    /// Nur aus entwurf/unveroeffentlicht mit veroeffentlichungs_status = indexiert; ein bereits
    /// veroeffentlichter Beitrag meldet Erfolg ohne Aenderung. Ohne indexiert keine Sichtbarkeit.
    /// </summary>
    public async Task<bool> VeroeffentlichenAsync(Guid beitragId)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId)
            ?? throw new InvalidOperationException("Beitrag nicht gefunden.");

        if (beitrag.Zustand == BeitragRegeln.ZustandVeroeffentlicht)
        {
            return true;
        }

        if (beitrag.Zustand is not (BeitragRegeln.ZustandEntwurf or BeitragRegeln.ZustandUnveroeffentlicht))
        {
            return false;
        }

        if (beitrag.VeroeffentlichungsStatus != BeitragRegeln.VeroeffentlichungsStatusIndexiert)
        {
            return false;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var veroeffentlichtAm = beitrag.RwiVeroeffentlichtAm ?? jetzt;
        var veroeffentlicht = await _beitraege.VeroeffentlichenAsync(beitragId, veroeffentlichtAm, jetzt);
        if (veroeffentlicht && _verhaeltnisse is not null)
        {
            try
            {
                // MYS-13-02A: fuer jeden veroeffentlichten Beitrag Knoten und Verhaeltnisse
                // (verfasser, standort_von, thema) einreihen; Antworten zusaetzlich den Kommentar.
                var hashtags = await _beitraege.HashtagsLesenAsync(beitragId);
                await _verhaeltnisse.EinreihenBeitragAsync(beitrag, hashtags);
                if (beitrag.ElternbeitragId is not null)
                {
                    var eltern = await _beitraege.LesenAsync(beitrag.ElternbeitragId.Value);
                    if (eltern is not null)
                    {
                        await _verhaeltnisse.EinreihenAntwortAsync(beitrag, eltern);
                    }
                }
            }
            catch (Exception)
            {
                // Die Veröffentlichung bleibt erfolgreich.
            }
        }

        return veroeffentlicht;
    }

    /// <summary>
    /// Widerruft die RWI-Karte eines Beitrags und bestaetigt den Widerruf (E-MYS-16,
    /// datastructure.md § 30-32). Ein bereits bestaetigter Widerruf meldet Erfolg ohne
    /// erneuten Aufruf der Zugriffsnaht. Ohne rwi_kennung gibt es nichts zu widerrufen
    /// (nicht_erforderlich, kein Netzaufruf). Bei Ausfall bleibt ausstehend (nachholbar).
    /// </summary>
    public async Task<bool> WiderrufenAsync(Guid beitragId, CancellationToken cancellationToken = default)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId)
            ?? throw new InvalidOperationException("Beitrag nicht gefunden.");

        if (beitrag.WiderrufStatus == BeitragRegeln.WiderrufStatusBestaetigt)
        {
            return true;
        }

        var jetzt = DateTimeOffset.UtcNow;
        bool ergebnis;

        if (string.IsNullOrWhiteSpace(beitrag.RwiKennung))
        {
            ergebnis = await _beitraege.WiderrufFortschreibenAsync(
                beitragId, BeitragRegeln.WiderrufStatusNichtErforderlich, jetzt);
        }
        else if (_rwi is null)
        {
            ergebnis = false;
        }
        else
        {
            var rwiErgebnis = await _rwi.KarteWiderrufenAsync(beitrag.RwiKennung, cancellationToken);
            ergebnis = rwiErgebnis switch
            {
                RwiWiderrufErgebnis.Bestaetigt => await _beitraege.WiderrufFortschreibenAsync(
                    beitragId, BeitragRegeln.WiderrufStatusBestaetigt, jetzt),
                RwiWiderrufErgebnis.Unbrauchbar => await _beitraege.WiderrufFortschreibenAsync(
                    beitragId, BeitragRegeln.WiderrufStatusFehlgeschlagen, jetzt),
                _ => false
            };
        }

        if (ergebnis)
        {
            await VerhaeltnisWiderrufenAsync(beitrag, cancellationToken);
            await VerhaeltnisBeitragWiderrufenAsync(beitrag, cancellationToken);
        }

        return ergebnis;
    }

    /// <summary>
    /// Loescht einen eigenen Beitrag (M09, ZM5, IDEMPOTENZ-01): laedt den Beitrag, prueft den
    /// Verfasser, entfernt Text und Verfasserzuordnung und sichert den Anlegeschluessel befristet.
    /// Bereits widerrufen/geloescht meldet Erfolg ohne Aenderung. Danach wird der RWI-Widerruf
    /// ueber WiderrufenAsync nachgeholt.
    /// </summary>
    public async Task<BeitragLoeschenErgebnis> LoeschenAsync(
        Guid beitragId,
        Guid verfasserKontoId,
        CancellationToken cancellationToken = default)
    {
        if (beitragId == Guid.Empty || verfasserKontoId == Guid.Empty)
        {
            return new BeitragLoeschenErgebnis(false, false, BeitragAnlegenFehler.Eingabe);
        }

        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new BeitragLoeschenErgebnis(false, false, BeitragAnlegenFehler.NichtGefunden);
        }

        if (beitrag.Zustand is BeitragRegeln.ZustandWiderrufen or BeitragRegeln.ZustandGeloescht)
        {
            return new BeitragLoeschenErgebnis(false, true, BeitragAnlegenFehler.Keiner);
        }

        if (beitrag.VerfasserKontoId != verfasserKontoId)
        {
            return new BeitragLoeschenErgebnis(false, false, BeitragAnlegenFehler.NichtErlaubt);
        }

        var jetzt = DateTimeOffset.UtcNow;
        var hashtags = await _beitraege.HashtagsLesenAsync(beitragId);
        var geloescht = await _beitraege.LoeschenAsync(beitragId, jetzt);
        if (!geloescht)
        {
            return new BeitragLoeschenErgebnis(false, false, BeitragAnlegenFehler.NichtGefunden);
        }

        await WiderrufenAsync(beitragId, cancellationToken);
        // MYS-13-02A: nach dem Loeschen ist verfasser_konto_id geleert; deshalb mit dem vorher
        // gelesenen Beitrag die Verhaeltnisse austragen (Knoten bleiben stehen).
        await VerhaeltnisBeitragWiderrufenAsync(beitrag, cancellationToken, hashtags);
        return new BeitragLoeschenErgebnis(true, false, BeitragAnlegenFehler.Keiner);
    }

    /// <summary>
    /// Aendert Text, Art, Ortsangabe und Zeit eines eigenen Beitrags (E-MYS-40, E-MYS-139).
    /// Widerrufene/geloeschte Beitraege gelten als nicht gefunden (Text und Verfasserzuordnung
    /// sind dort entfernt, ZM5). Feld fehlt = unveraendert, ausdruecklich leer = leeren
    /// (fuer art heisst leer -> nicht_bestimmt). Gleicher Inhalt ist idempotent: kein Schreiben,
    /// bearbeitet_am bleibt der gespeicherte Wert. Kein RWI-Aufruf (die Indexkarte traegt diese
    /// Angaben nicht).
    /// </summary>
    public async Task<BeitragBearbeitenErgebnis> BearbeitenAsync(
        Guid beitragId,
        Guid verfasserKontoId,
        string? text,
        CancellationToken cancellationToken = default,
        bool artGesetzt = false,
        string? art = null,
        bool ortGesetzt = false,
        string? ortNennung = null,
        double? geoLat = null,
        double? geoLon = null,
        bool zeitpunktGesetzt = false,
        DateTimeOffset? zeitpunktAm = null,
        string? kreis = null)
    {
        if (beitragId == Guid.Empty || verfasserKontoId == Guid.Empty)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.Eingabe);
        }

        if (!BeitragRegeln.IstTextGueltig(text))
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.Eingabe);
        }

        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.NichtGefunden);
        }

        if (beitrag.Zustand is BeitragRegeln.ZustandWiderrufen or BeitragRegeln.ZustandGeloescht)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != verfasserKontoId)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.NichtErlaubt);
        }

        if (kreis is not null && beitrag.ElternbeitragId is not null)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.ReichweiteGeerbt);
        }

        var artWert = artGesetzt ? BeitragRegeln.ArtNormalisieren(art) : beitrag.Art;
        var ortNennungWert = ortGesetzt
            ? (string.IsNullOrWhiteSpace(ortNennung) ? null : ortNennung.Trim())
            : beitrag.OrtNennung;
        var geoLatWert = ortGesetzt ? geoLat : beitrag.GeoLat;
        var geoLonWert = ortGesetzt ? geoLon : beitrag.GeoLon;
        var zeitpunktWert = zeitpunktGesetzt ? Zeitpunkt.NachUtc(zeitpunktAm) : beitrag.ZeitpunktAm;
        var kreisWert = kreis ?? beitrag.Kreis;

        if (!BeitragRegeln.IstOrtsnennungGueltig(ortNennungWert)
            || !BeitragRegeln.IstStandortGueltig(geoLatWert, geoLonWert)
            || !BeitragRegeln.IstZeitpunktGueltig(zeitpunktWert))
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.Eingabe);
        }

        if (beitrag.Text == text
            && beitrag.Art == artWert
            && beitrag.OrtNennung == ortNennungWert
            && beitrag.GeoLat == geoLatWert
            && beitrag.GeoLon == geoLonWert
            && beitrag.ZeitpunktAm == zeitpunktWert
            && beitrag.Kreis == kreisWert)
        {
            return new BeitragBearbeitenErgebnis(
                false, beitrag.Zustand, beitrag.BearbeitetAm, BeitragAnlegenFehler.Keiner);
        }

        var jetzt = DateTimeOffset.UtcNow;
        var geaendert = await _beitraege.BearbeitenAsync(
            beitragId, verfasserKontoId, text!, artWert, ortNennungWert,
            geoLatWert, geoLonWert, zeitpunktWert, jetzt, kreis);
        if (!geaendert)
        {
            return new BeitragBearbeitenErgebnis(false, null, null, BeitragAnlegenFehler.NichtGefunden);
        }

        return new BeitragBearbeitenErgebnis(true, beitrag.Zustand, jetzt, BeitragAnlegenFehler.Keiner);
    }

    private async Task VerhaeltnisWiderrufenAsync(BeitragEintrag beitrag, CancellationToken cancellationToken)
    {
        if (_verhaeltnisse is null || beitrag.ElternbeitragId is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenWiderrufAsync(beitrag, cancellationToken);
        }
        catch (Exception)
        {
            // Der Widerruf bleibt erfolgreich.
        }
    }

    private async Task VerhaeltnisBeitragWiderrufenAsync(
        BeitragEintrag beitrag,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? hashtags = null)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            hashtags ??= await _beitraege.HashtagsLesenAsync(beitrag.BeitragId);
            await _verhaeltnisse.EinreihenBeitragWiderrufAsync(beitrag, hashtags, cancellationToken);
        }
        catch (Exception)
        {
            // Der Widerruf bleibt erfolgreich.
        }
    }
}
