using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Fehlerart beim Anlegen, Bearbeiten und Absagen eines Termins (M35).</summary>
public enum TerminAblaufFehler
{
    Keiner,
    Eingabe,
    NichtGefunden,
    Verboten,
    Konflikt,
    Ausfall
}

/// <summary>Ergebnis des Anlegens eines Termins (M35, E-MYS-42).</summary>
public sealed record TerminAnlegenErgebnis(
    Guid? TerminId,
    Guid? BeitragId,
    bool Neu,
    TerminAblaufFehler Fehler);

/// <summary>Ergebnis des Bearbeitens eines Termins (M35, E-MYS-43).</summary>
public sealed record TerminBearbeitenErgebnis(
    Guid? TerminId,
    bool Geaendert,
    TerminAblaufFehler Fehler);

/// <summary>Ergebnis des Absagens eines Termins (M35, E-MYS-43).</summary>
public sealed record TerminAbsagenErgebnis(
    Guid? TerminId,
    bool Geaendert,
    TerminAblaufFehler Fehler);

/// <summary>
/// Oeffentlicher Ortskalender nach M35 (datastructure.md Teil 3 § 29, § 30; E-MYS-41 bis E-MYS-44).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf in diesem Baustein.
/// </summary>
public sealed class TerminAblaeufe
{
    private readonly MysDb _db;
    private readonly BeitragAblaeufe _beitragAblaeufe;
    private readonly TerminRepository _termine;
    private readonly BeitragRepository _beitraege;

    public TerminAblaeufe(
        MysDb db,
        BeitragAblaeufe beitragAblaeufe,
        TerminRepository termine)
    {
        _db = db;
        _beitragAblaeufe = beitragAblaeufe;
        _termine = termine;
        _beitraege = new BeitragRepository(db);
    }

    /// <summary>
    /// Legt zuerst den Terminbeitrag ueber den bestehenden Beitragsweg an (Art "Termin",
    /// Text = Beschreibung, sonst Titel; der idempotenz_schluessel gehoert dem Beitrag),
    /// danach die termin-Zeile mit derselben beitrag_id. Die termin-Zeile laeuft ueber
    /// TerminRepository.AnlegenMitTransaktionAsync, der Terminbeitrag ueber den
    /// unveraenderten BeitragAblaeufe.AnlegenAsync (eigene Verbindung); bei Abbruch wird
    /// ein neu angelegter Beitrag ueber BeitragAblaeufe.LoeschenAsync entfernt. Ein bei
    /// hartem Abbruch zurueckgebliebener Terminbeitrag ohne Termin heilt ueber einen
    /// erneuten Aufruf mit demselben idempotenz_schluessel nach (derselbe Beitrag, dann
    /// entsteht der Termin).
    /// Derselbe Schluessel mit demselben Inhalt liefert denselben Termin; abweichender
    /// Inhalt ist ein Konflikt. Bei RWI-Ausfall bleibt der Terminbeitrag unveroeffentlicht
    /// gesichert; der Termin wird trotzdem angelegt und die Antwort meldet Ausfall.
    /// </summary>
    public async Task<TerminAnlegenErgebnis> AnlegenAsync(
        Guid kontoId,
        Guid ortId,
        string? sichtbarkeit,
        string? titel,
        string? beschreibung,
        DateTimeOffset? beginn,
        DateTimeOffset? ende,
        string? zeitzone,
        bool ganztaegig,
        bool? kostenlos,
        string? veranstalter,
        string? idempotenzSchluessel)
    {
        if (kontoId == Guid.Empty || ortId == Guid.Empty)
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstTitelGueltig(titel))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (beginn is null || ende is null || !TerminRegeln.IstZeitraumGueltig(beginn.Value, ende.Value))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstZeitzoneGueltig(zeitzone))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (ganztaegig
            && !TerminRegeln.IstGanztagsZeitraumGueltig(beginn.Value, ende.Value, zeitzone))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstSichtbarkeitGueltig(sichtbarkeit))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        if (string.IsNullOrWhiteSpace(idempotenzSchluessel))
        {
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
        }

        var text = string.IsNullOrWhiteSpace(beschreibung) ? titel : beschreibung;

        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        BeitragAnlegenErgebnis beitragErgebnis;
        try
        {
            beitragErgebnis = await _beitragAblaeufe.AnlegenAsync(
                kontoId, ortId, "Termin", text, idempotenzSchluessel);
        }
        catch
        {
            tx.Rollback();
            return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Konflikt);
        }

        switch (beitragErgebnis.Fehler)
        {
            case BeitragAnlegenFehler.Eingabe:
                tx.Rollback();
                return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Eingabe);
            case BeitragAnlegenFehler.Konflikt:
                tx.Rollback();
                return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Konflikt);
            case BeitragAnlegenFehler.NichtGefunden:
            case BeitragAnlegenFehler.NichtErlaubt:
                tx.Rollback();
                return new TerminAnlegenErgebnis(null, null, false, TerminAblaufFehler.Verboten);
        }

        var beitragId = beitragErgebnis.BeitragId!.Value;
        var ausfall = beitragErgebnis.Fehler == BeitragAnlegenFehler.Ausfall;

        try
        {
            var vorhanden = await _termine.LesenJeBeitragAsync(beitragId);
            if (vorhanden is not null)
            {
                if (!Passt(
                        vorhanden, ortId, titel!, beschreibung, beginn.Value, ende.Value,
                        zeitzone!, ganztaegig, kostenlos, veranstalter, sichtbarkeit!))
                {
                    tx.Rollback();
                    return new TerminAnlegenErgebnis(null, beitragId, false, TerminAblaufFehler.Konflikt);
                }

                tx.Commit();
                return new TerminAnlegenErgebnis(
                    vorhanden.TerminId,
                    beitragId,
                    false,
                    ausfall ? TerminAblaufFehler.Ausfall : TerminAblaufFehler.Keiner);
            }

            var jetzt = DateTimeOffset.UtcNow;
            var terminId = await _termine.AnlegenMitTransaktionAsync(
                new TerminEintrag
                {
                    BeitragId = beitragId,
                    OrtId = ortId,
                    Titel = titel!,
                    Beschreibung = beschreibung,
                    BeginnAm = beginn.Value,
                    EndeAm = ende.Value,
                    Zeitzone = zeitzone!,
                    Ganztaegig = ganztaegig,
                    Kostenlos = kostenlos,
                    Veranstalter = veranstalter,
                    Sichtbarkeit = sichtbarkeit!,
                    Zustand = TerminRegeln.ZustandGeplant,
                    ErstelltAm = jetzt,
                    ZuletztGeaendertAm = jetzt
                },
                connection,
                tx);
            tx.Commit();
            return new TerminAnlegenErgebnis(
                terminId,
                beitragId,
                true,
                ausfall ? TerminAblaufFehler.Ausfall : TerminAblaufFehler.Keiner);
        }
        catch
        {
            tx.Rollback();
            if (beitragErgebnis.Neu)
            {
                await _beitragAblaeufe.LoeschenAsync(beitragId, kontoId);
            }

            return new TerminAnlegenErgebnis(null, beitragId, false, TerminAblaufFehler.Konflikt);
        }
    }

    /// <summary>
    /// Aendert einen Termin (M35, E-MYS-43). Nur der Verfasser des Terminbeitrags ist
    /// berechtigt; unbekannte, widerrufene oder geloeschte Beitraege gelten als nicht
    /// gefunden. Kein RWI-Aufruf (die Karte traegt keinen Text, E-MYS-40).
    /// </summary>
    public async Task<TerminBearbeitenErgebnis> BearbeitenAsync(
        Guid terminId,
        Guid kontoId,
        string? titel,
        string? beschreibung,
        DateTimeOffset? beginn,
        DateTimeOffset? ende,
        string? zeitzone,
        bool ganztaegig,
        bool? kostenlos,
        string? veranstalter,
        string? sichtbarkeit)
    {
        if (terminId == Guid.Empty || kontoId == Guid.Empty)
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstTitelGueltig(titel))
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        if (beginn is null || ende is null || !TerminRegeln.IstZeitraumGueltig(beginn.Value, ende.Value))
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstZeitzoneGueltig(zeitzone))
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        if (ganztaegig
            && !TerminRegeln.IstGanztagsZeitraumGueltig(beginn.Value, ende.Value, zeitzone))
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        if (!TerminRegeln.IstSichtbarkeitGueltig(sichtbarkeit))
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        var termin = await _termine.LesenAsync(terminId);
        if (termin is null)
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        var beitrag = await _beitraege.LesenAsync(termin.BeitragId);
        if (beitrag is null
            || beitrag.Zustand is BeitragRegeln.ZustandWiderrufen or BeitragRegeln.ZustandGeloescht)
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != kontoId)
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.Verboten);
        }

        var geaendert = await _termine.BearbeitenAsync(
            terminId,
            titel!,
            beschreibung,
            beginn.Value,
            ende.Value,
            zeitzone!,
            ganztaegig,
            kostenlos,
            veranstalter,
            sichtbarkeit!);
        if (!geaendert)
        {
            return new TerminBearbeitenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        return new TerminBearbeitenErgebnis(terminId, true, TerminAblaufFehler.Keiner);
    }

    /// <summary>
    /// Sagt einen Termin ab (M35, E-MYS-43). Nur der Verfasser ist berechtigt; eine
    /// wiederholte Absage ist idempotent. Der Eintrag bleibt lesbar. Kein RWI-Aufruf.
    /// </summary>
    public async Task<TerminAbsagenErgebnis> AbsagenAsync(
        Guid terminId,
        Guid kontoId,
        string? absageGrund)
    {
        if (terminId == Guid.Empty || kontoId == Guid.Empty)
        {
            return new TerminAbsagenErgebnis(null, false, TerminAblaufFehler.Eingabe);
        }

        var termin = await _termine.LesenAsync(terminId);
        if (termin is null)
        {
            return new TerminAbsagenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        var beitrag = await _beitraege.LesenAsync(termin.BeitragId);
        if (beitrag is null
            || beitrag.Zustand is BeitragRegeln.ZustandWiderrufen or BeitragRegeln.ZustandGeloescht)
        {
            return new TerminAbsagenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != kontoId)
        {
            return new TerminAbsagenErgebnis(null, false, TerminAblaufFehler.Verboten);
        }

        if (termin.Zustand == TerminRegeln.ZustandAbgesagt)
        {
            return new TerminAbsagenErgebnis(terminId, false, TerminAblaufFehler.Keiner);
        }

        var jetzt = DateTimeOffset.UtcNow;
        var geaendert = await _termine.ZustandSetzenAsync(
            terminId, TerminRegeln.ZustandAbgesagt, jetzt, absageGrund);
        if (!geaendert)
        {
            return new TerminAbsagenErgebnis(null, false, TerminAblaufFehler.NichtGefunden);
        }

        return new TerminAbsagenErgebnis(terminId, true, TerminAblaufFehler.Keiner);
    }

    private static bool Passt(
        TerminEintrag vorhanden,
        Guid ortId,
        string titel,
        string? beschreibung,
        DateTimeOffset beginn,
        DateTimeOffset ende,
        string zeitzone,
        bool ganztaegig,
        bool? kostenlos,
        string? veranstalter,
        string sichtbarkeit) =>
        vorhanden.OrtId == ortId
        && vorhanden.Titel == titel
        && vorhanden.Beschreibung == beschreibung
        && vorhanden.BeginnAm == beginn
        && vorhanden.EndeAm == ende
        && vorhanden.Zeitzone == zeitzone
        && vorhanden.Ganztaegig == ganztaegig
        && vorhanden.Kostenlos == kostenlos
        && vorhanden.Veranstalter == veranstalter
        && vorhanden.Sichtbarkeit == sichtbarkeit;
}
