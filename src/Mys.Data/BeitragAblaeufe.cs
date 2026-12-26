using ItKuemmerer.MeetYourStreet.Core;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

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

    public BeitragAblaeufe(
        BeitragRepository beitraege,
        OrtRepository orte,
        IRwiZugriff? rwi,
        string? heimatadresse)
    {
        _beitraege = beitraege;
        _orte = orte;
        _rwi = rwi;
        _heimatadresse = heimatadresse;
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
        return await _beitraege.VeroeffentlichenAsync(beitragId, veroeffentlichtAm, jetzt);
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

        if (string.IsNullOrWhiteSpace(beitrag.RwiKennung))
        {
            return await _beitraege.WiderrufFortschreibenAsync(
                beitragId, BeitragRegeln.WiderrufStatusNichtErforderlich, jetzt);
        }

        if (_rwi is null)
        {
            return false;
        }

        var ergebnis = await _rwi.KarteWiderrufenAsync(beitrag.RwiKennung, cancellationToken);
        return ergebnis switch
        {
            RwiWiderrufErgebnis.Bestaetigt => await _beitraege.WiderrufFortschreibenAsync(
                beitragId, BeitragRegeln.WiderrufStatusBestaetigt, jetzt),
            RwiWiderrufErgebnis.Unbrauchbar => await _beitraege.WiderrufFortschreibenAsync(
                beitragId, BeitragRegeln.WiderrufStatusFehlgeschlagen, jetzt),
            _ => false
        };
    }
}
