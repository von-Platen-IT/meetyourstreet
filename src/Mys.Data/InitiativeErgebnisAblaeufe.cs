using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Fehlerart beim Veroeffentlichen des Ergebnisses (M37, E-MYS-34, E-MYS-50).</summary>
public enum InitiativeErgebnisFehler
{
    Eingabe,
    NichtGefunden,
    Verboten,
    Konflikt,
    Ausfall
}

/// <summary>Ergebnis des Veroeffentlichens des Ergebnisses (M37, E-MYS-34, E-MYS-50).</summary>
public sealed record InitiativeErgebnisErgebnis(
    InitiativeErgebnisFehler? Fehler,
    Guid? InitiativeId,
    Guid? BeitragId,
    bool Neu);

/// <summary>
/// Ergebnis veroeffentlichen (datastructure.md Teil 4 § 40/§ 42; M37, E-MYS-34, E-MYS-50).
/// Nur die Leitung verfasst einen oeffentlichen Ergebnistext; erlaubt bei aktiv und
/// abgeschlossen, geschlossen ist ein Konflikt. Der Ergebnisbeitrag entsteht ueber den
/// vorhandenen Beitragsweg (BeitragAblaeufe.AnlegenAsync, E29) und erbt Art und Ort des
/// Ursprungsbeitrags. Hoechstens ein Ergebnisbeitrag je Initiative; seine Kennung steht in
/// initiative.ergebnis_beitrag_id. Kein RWI-Aufruf im eigenen Code, kein SignalR.
/// </summary>
public sealed class InitiativeErgebnisAblaeufe
{
    private readonly InitiativeRepository _initiativen;
    private readonly BeitragRepository _beitraege;
    private readonly BeitragAblaeufe _beitragAblaeufe;

    public InitiativeErgebnisAblaeufe(
        InitiativeRepository initiativen,
        BeitragRepository beitraege,
        BeitragAblaeufe beitragAblaeufe)
    {
        _initiativen = initiativen;
        _beitraege = beitraege;
        _beitragAblaeufe = beitragAblaeufe;
    }

    /// <summary>
    /// Veroeffentlicht den Ergebnistext der Leitung als oeffentlichen Beitrag. Eine gesonderte
    /// Vorschau-Bestaetigung ist Pflicht. Eine Wiederholung mit demselben Schluessel und Text
    /// liefert idempotent denselben Beitrag (Neu=false); anderer Schluessel oder Text ist ein
    /// Konflikt. Bei RWI-Ausfall bleibt ergebnis_beitrag_id leer; eine Wiederholung holt die
    /// Veroeffentlichung nach.
    /// </summary>
    public async Task<InitiativeErgebnisErgebnis> ErgebnisVeroeffentlichenAsync(
        Guid initiativeId,
        Guid kontoId,
        string? text,
        DateTimeOffset? vorschauBestaetigtAm,
        string? idempotenzSchluessel,
        CancellationToken cancellationToken = default)
    {
        if (initiativeId == Guid.Empty || kontoId == Guid.Empty
            || vorschauBestaetigtAm is null
            || string.IsNullOrWhiteSpace(idempotenzSchluessel)
            || !BeitragRegeln.IstTextGueltig(text))
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Eingabe, null, null, false);
        }

        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.NichtGefunden, null, null, false);
        }

        var mitglied = await _initiativen.AktivesMitgliedAsync(initiativeId, kontoId);
        if (mitglied is null
            || !InitiativeRegeln.LeitungGueltig(mitglied.Rolle, mitglied.GueltigBis))
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Verboten, initiativeId, null, false);
        }

        if (initiative.Zustand == InitiativeRegeln.ZustandGeschlossen)
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Konflikt, initiativeId, null, false);
        }

        if (initiative.Zustand != InitiativeRegeln.ZustandAktiv
            && initiative.Zustand != InitiativeRegeln.ZustandAbgeschlossen)
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Konflikt, initiativeId, null, false);
        }

        var ursprung = await _beitraege.LesenAsync(initiative.UrsprungBeitragId);
        if (ursprung is null)
        {
            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Konflikt, initiativeId, null, false);
        }

        if (initiative.ErgebnisBeitragId is not null)
        {
            var vorhanden = await _beitraege.LesenAsync(initiative.ErgebnisBeitragId.Value);
            if (vorhanden is not null
                && vorhanden.Text == text
                && vorhanden.IdempotenzSchluessel == idempotenzSchluessel)
            {
                return new InitiativeErgebnisErgebnis(
                    null, initiativeId, vorhanden.BeitragId, false);
            }

            return new InitiativeErgebnisErgebnis(InitiativeErgebnisFehler.Konflikt, initiativeId, null, false);
        }

        var beitragErgebnis = await _beitragAblaeufe.AnlegenAsync(
            kontoId,
            ursprung.OrtId,
            ursprung.Art,
            text,
            idempotenzSchluessel,
            cancellationToken);

        if (beitragErgebnis.Fehler != BeitragAnlegenFehler.Keiner)
        {
            var fehler = beitragErgebnis.Fehler switch
            {
                BeitragAnlegenFehler.Eingabe => InitiativeErgebnisFehler.Eingabe,
                BeitragAnlegenFehler.Konflikt => InitiativeErgebnisFehler.Konflikt,
                BeitragAnlegenFehler.NichtErlaubt => InitiativeErgebnisFehler.Verboten,
                BeitragAnlegenFehler.NichtGefunden => InitiativeErgebnisFehler.NichtGefunden,
                BeitragAnlegenFehler.Ausfall => InitiativeErgebnisFehler.Ausfall,
                _ => InitiativeErgebnisFehler.Konflikt
            };
            return new InitiativeErgebnisErgebnis(fehler, initiativeId, null, false);
        }

        var beitragId = beitragErgebnis.BeitragId!.Value;
        await _initiativen.ErgebnisBeitragSetzenAsync(initiativeId, beitragId);
        return new InitiativeErgebnisErgebnis(null, initiativeId, beitragId, beitragErgebnis.Neu);
    }
}
