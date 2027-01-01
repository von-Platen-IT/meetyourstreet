using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum MeldungAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

public sealed record MeldungAblaufErgebnis(
    MeldungAblaufStatus Status,
    Guid? MeldungId = null);

public enum SperreAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

public sealed record SperreAblaufErgebnis(
    SperreAblaufStatus Status,
    Guid? SperreId = null);

/// <summary>Eine eigene aktive Sperre samt Anzeigename der Gegenseite (WP-12-26).</summary>
public sealed record SperreListenEintrag(
    SperreEintrag Sperre,
    string? Anzeigename);

/// <summary>
/// Meldungen nach M25 (datastructure.md Teil 4 § 43; E-MYS-23).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf; kein oeffentlicher Weg zu Melder oder Grund.
/// </summary>
public sealed class MeldungAblaeufe
{
    private readonly MeldungRepository _meldungen;

    public MeldungAblaeufe(MeldungRepository meldungen)
    {
        _meldungen = meldungen;
    }

    /// <summary>Legt eine vertrauliche Meldung im Zustand offen an.</summary>
    public async Task<MeldungAblaufErgebnis> MeldenAsync(
        Guid melderKontoId,
        string zielArt,
        Guid zielId,
        string grund,
        DateTimeOffset? jetzt = null)
    {
        if (melderKontoId == Guid.Empty
            || !MeldeRegeln.IstZielArt(zielArt)
            || zielId == Guid.Empty
            || string.IsNullOrWhiteSpace(grund))
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.Abgewiesen);
        }

        var id = await _meldungen.AnlegenAsync(new MeldungEintrag
        {
            MelderKontoId = melderKontoId,
            ZielArt = zielArt,
            ZielId = zielId,
            Grund = grund,
            Zustand = MeldeRegeln.MeldungOffen,
            ErstelltAm = jetzt ?? DateTimeOffset.UtcNow
        });
        return new MeldungAblaufErgebnis(MeldungAblaufStatus.Erfolg, id);
    }

    /// <summary>Setzt eine offene Meldung auf geprueft und bearbeitet_am.</summary>
    public async Task<MeldungAblaufErgebnis> PruefenAsync(
        Guid meldungId,
        Guid bearbeiterKontoId,
        DateTimeOffset? jetzt = null)
    {
        if (bearbeiterKontoId == Guid.Empty)
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.Abgewiesen, meldungId);
        }

        var meldung = await _meldungen.LesenAsync(meldungId);
        if (meldung is null)
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.NichtGefunden, meldungId);
        }

        if (!MeldeRegeln.IstMeldungUebergangErlaubt(meldung.Zustand, MeldeRegeln.MeldungGeprueft))
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.Abgewiesen, meldungId);
        }

        var gesetzt = await _meldungen.ZustandSetzenAsync(
            meldungId,
            meldung.Zustand,
            MeldeRegeln.MeldungGeprueft,
            jetzt ?? DateTimeOffset.UtcNow,
            null,
            null,
            null);
        return new MeldungAblaufErgebnis(
            gesetzt ? MeldungAblaufStatus.Erfolg : MeldungAblaufStatus.Abgewiesen, meldungId);
    }

    /// <summary>
    /// Entscheidet eine offene oder gepruefte Meldung: setzt entscheidung,
    /// entschieden_von_konto_id und entschieden_am. Der Rueckweg ist abgewiesen.
    /// </summary>
    public async Task<MeldungAblaufErgebnis> EntscheidenAsync(
        Guid meldungId,
        Guid entscheiderKontoId,
        string entscheidung,
        DateTimeOffset? jetzt = null)
    {
        if (entscheiderKontoId == Guid.Empty || string.IsNullOrWhiteSpace(entscheidung))
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.Abgewiesen, meldungId);
        }

        var meldung = await _meldungen.LesenAsync(meldungId);
        if (meldung is null)
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.NichtGefunden, meldungId);
        }

        if (!MeldeRegeln.IstMeldungUebergangErlaubt(meldung.Zustand, MeldeRegeln.MeldungEntschieden))
        {
            return new MeldungAblaufErgebnis(MeldungAblaufStatus.Abgewiesen, meldungId);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        var gesetzt = await _meldungen.ZustandSetzenAsync(
            meldungId,
            meldung.Zustand,
            MeldeRegeln.MeldungEntschieden,
            null,
            entscheidung,
            entscheiderKontoId,
            zeitpunkt);
        return new MeldungAblaufErgebnis(
            gesetzt ? MeldungAblaufStatus.Erfolg : MeldungAblaufStatus.Abgewiesen, meldungId);
    }
}

/// <summary>
/// Sperren nach M25 (datastructure.md Teil 4 § 43; E-MYS-24).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf.
/// </summary>
public sealed class SperreAblaeufe
{
    private readonly SperreRepository _sperren;
    private readonly BeitragRepository? _beitraege;
    private readonly KontoRepository? _konten;
    private readonly RwiVerhaeltnisAblaeufe? _verhaeltnisse;

    public SperreAblaeufe(
        SperreRepository sperren,
        BeitragRepository? beitraege = null,
        KontoRepository? konten = null,
        RwiVerhaeltnisAblaeufe? verhaeltnisse = null)
    {
        _sperren = sperren;
        _beitraege = beitraege;
        _konten = konten;
        _verhaeltnisse = verhaeltnisse;
    }

    /// <summary>
    /// Eigene aktive Sperren, absteigend nach erstellt_am, mit Anzeigename der Gegenseite
    /// (WP-12-26). Keine Konto-Kennung in der Antwort; kein fremder Eintrag.
    /// </summary>
    public async Task<IReadOnlyList<SperreListenEintrag>> EigeneAsync(
        Guid sperrerKontoId,
        DateTimeOffset? jetzt = null)
    {
        if (sperrerKontoId == Guid.Empty)
        {
            return Array.Empty<SperreListenEintrag>();
        }

        var liste = await _sperren.EigeneAktiveAsync(sperrerKontoId, jetzt);
        var eintraege = new List<SperreListenEintrag>(liste.Count);
        foreach (var sperre in liste)
        {
            eintraege.Add(new SperreListenEintrag(sperre, await AnzeigenameAsync(sperre.GesperrtesKontoId)));
        }

        return eintraege;
    }

    private async Task<string?> AnzeigenameAsync(Guid kontoId)
    {
        if (_konten is null || kontoId == Guid.Empty)
        {
            return null;
        }

        var konto = await _konten.LadenAsync(kontoId);
        return konto?.Anzeigename;
    }

    /// <summary>
    /// Loest den Verfasser eines veroeffentlichten Beitrags auf und legt eine aktive Sperre
    /// gegen ihn an (E-MYS-71, E-MYS-72). Unbekannter oder nicht veroeffentlichter Beitrag
    /// ist NichtGefunden; der eigene Beitrag ist Abgewiesen.
    /// </summary>
    public async Task<SperreAblaufErgebnis> SperrenUeberBeitragAsync(
        Guid sperrerKontoId,
        Guid beitragId,
        DateTimeOffset? jetzt = null)
    {
        if (sperrerKontoId == Guid.Empty || beitragId == Guid.Empty || _beitraege is null)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.Abgewiesen);
        }

        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null
            || beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht
            || beitrag.VerfasserKontoId is null
            || beitrag.VerfasserKontoId == Guid.Empty)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId == sperrerKontoId)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.Abgewiesen);
        }

        return await SperrenAsync(sperrerKontoId, beitrag.VerfasserKontoId.Value, jetzt);
    }

    /// <summary>
    /// Legt eine aktive Sperre an. Eine zweite aktive Sperre derselben Richtung entsteht nicht.
    /// </summary>
    public async Task<SperreAblaufErgebnis> SperrenAsync(
        Guid sperrerKontoId,
        Guid gesperrtesKontoId,
        DateTimeOffset? jetzt = null)
    {
        if (sperrerKontoId == Guid.Empty
            || gesperrtesKontoId == Guid.Empty
            || sperrerKontoId == gesperrtesKontoId)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.Abgewiesen);
        }

        var vorhanden = await _sperren.AktiveSperreAsync(sperrerKontoId, gesperrtesKontoId);
        if (vorhanden is not null)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.Konflikt, vorhanden.SperreId);
        }

        var id = await _sperren.AnlegenAsync(new SperreEintrag
        {
            SperrerKontoId = sperrerKontoId,
            GesperrtesKontoId = gesperrtesKontoId,
            ErstelltAm = jetzt ?? DateTimeOffset.UtcNow
        });
        await RwiBlockiertAsync(sperrerKontoId, gesperrtesKontoId);
        return new SperreAblaufErgebnis(SperreAblaufStatus.Erfolg, id);
    }

    /// <summary>Hebt eine aktive Sperre auf (nur die sperrende Person).</summary>
    public async Task<SperreAblaufErgebnis> AufhebenAsync(
        Guid sperreId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var sperre = await _sperren.LesenAsync(sperreId);
        if (sperre is null)
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.NichtGefunden, sperreId);
        }

        if (sperre.SperrerKontoId != kontoId || !MeldeRegeln.IstSperreAktiv(sperre.GueltigBis))
        {
            return new SperreAblaufErgebnis(SperreAblaufStatus.Abgewiesen, sperreId);
        }

        var gesetzt = await _sperren.AufhebenAsync(sperreId, jetzt ?? DateTimeOffset.UtcNow);
        if (gesetzt)
        {
            await RwiBlockiertWiderrufAsync(sperre.SperrerKontoId, sperre.GesperrtesKontoId);
        }

        return new SperreAblaufErgebnis(
            gesetzt ? SperreAblaufStatus.Erfolg : SperreAblaufStatus.Abgewiesen, sperreId);
    }

    /// <summary>Prueft, ob zwischen zwei Konten eine aktive Sperre in eine Richtung besteht.</summary>
    public Task<bool> IstBlockiertAsync(Guid vonKontoId, Guid anKontoId) =>
        _sperren.IstBlockiertAsync(vonKontoId, anKontoId);

    private async Task RwiBlockiertAsync(Guid sperrerKontoId, Guid gesperrtesKontoId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenBlockiertAsync(sperrerKontoId, gesperrtesKontoId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich; die Nachhol-Liste holt das Verhältnis nach.
        }
    }

    private async Task RwiBlockiertWiderrufAsync(Guid sperrerKontoId, Guid gesperrtesKontoId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenBlockiertWiderrufAsync(sperrerKontoId, gesperrtesKontoId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich.
        }
    }
}
