using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Ergebnis der getrennten Terminfreigabe (M36, E-MYS-48).</summary>
public sealed record TerminwahlFreigabeErgebnis(
    TerminwahlAblaufFehler? Fehler,
    Guid? TerminwahlId,
    Guid? TerminId,
    bool Neu);

/// <summary>
/// Getrennte Freigabe einer bestaetigten Terminwahl (datastructure.md Teil 4 § 42; M36, E-MYS-48).
/// Nur die Leitung gibt frei, und nur bei zustand = bestaetigt. Die Freigabe legt einen
/// oeffentlichen Termin ueber den vorhandenen Terminweg an und haelt ihn in termin_freigabe fest.
/// Kein RWI-Aufruf, kein SignalR, keine Namen oder Stimmen im Termin.
/// </summary>
public sealed class TerminwahlFreigabeAblaeufe
{
    private readonly TerminwahlRepository _terminwahlen;
    private readonly InitiativeRepository _initiativen;
    private readonly TerminAblaeufe _termine;

    public TerminwahlFreigabeAblaeufe(
        TerminwahlRepository terminwahlen,
        InitiativeRepository initiativen,
        TerminAblaeufe termine)
    {
        _terminwahlen = terminwahlen;
        _initiativen = initiativen;
        _termine = termine;
    }

    /// <summary>
    /// Gibt eine bestaetigte Terminwahl frei. Eine gesonderte Vorschau-Bestaetigung ist
    /// Pflicht. Eine bereits vorhandene Freigabe liefert idempotent denselben Termin
    /// (Neu=false); es entsteht kein zweiter Termin.
    /// </summary>
    public async Task<TerminwahlFreigabeErgebnis> FreigebenAsync(
        Guid terminwahlId,
        Guid kontoId,
        Guid ortId,
        string? titel,
        string? beschreibung,
        DateTimeOffset? vorschauBestaetigtAm)
    {
        if (terminwahlId == Guid.Empty || kontoId == Guid.Empty || ortId == Guid.Empty
            || vorschauBestaetigtAm is null)
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.Eingabe, null, null, false);
        }

        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.NichtGefunden, null, null, false);
        }

        if (!await IstLeitungAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.Verboten, terminwahlId, null, false);
        }

        if (!TerminwahlRegeln.KannFreigeben(wahl.Zustand))
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, null, false);
        }

        if (wahl.GewaehlterVorschlagId is null)
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, null, false);
        }

        var vorschlag = await _terminwahlen.VorschlagLesenAsync(wahl.GewaehlterVorschlagId.Value);
        if (vorschlag is null || vorschlag.TerminwahlId != terminwahlId)
        {
            return new TerminwahlFreigabeErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, null, false);
        }

        var vorhanden = await _terminwahlen.FreigabeZurWahlAsync(terminwahlId);
        if (vorhanden is not null)
        {
            return new TerminwahlFreigabeErgebnis(null, terminwahlId, vorhanden.TerminId, false);
        }

        var terminErgebnis = await _termine.AnlegenAsync(
            kontoId,
            ortId,
            TerminRegeln.SichtbarkeitOeffentlich,
            titel,
            beschreibung,
            vorschlag.BeginnAm,
            vorschlag.EndeAm,
            vorschlag.Zeitzone,
            false,
            null,
            null,
            "terminwahl-freigabe:" + terminwahlId);

        if (terminErgebnis.Fehler != TerminAblaufFehler.Keiner)
        {
            var fehler = terminErgebnis.Fehler switch
            {
                TerminAblaufFehler.Eingabe => TerminwahlAblaufFehler.Eingabe,
                TerminAblaufFehler.Verboten => TerminwahlAblaufFehler.Verboten,
                TerminAblaufFehler.NichtGefunden => TerminwahlAblaufFehler.NichtGefunden,
                TerminAblaufFehler.Konflikt => TerminwahlAblaufFehler.Konflikt,
                TerminAblaufFehler.Ausfall => TerminwahlAblaufFehler.Ausfall,
                _ => TerminwahlAblaufFehler.Konflikt
            };
            return new TerminwahlFreigabeErgebnis(fehler, terminwahlId, null, false);
        }

        var terminId = terminErgebnis.TerminId!.Value;
        await _terminwahlen.FreigabeAnlegenAsync(new TerminwahlFreigabeEintrag
        {
            TerminwahlId = terminwahlId,
            TerminId = terminId,
            FreigegebenAm = DateTimeOffset.UtcNow,
            FreigegebenVonKontoId = kontoId,
            VorschauBestaetigtAm = vorschauBestaetigtAm.Value
        });

        return new TerminwahlFreigabeErgebnis(null, terminwahlId, terminId, true);
    }

    private async Task<bool> IstLeitungAsync(Guid initiativeId, Guid kontoId)
    {
        var mitglied = await _initiativen.AktivesMitgliedAsync(initiativeId, kontoId);
        return mitglied is not null
            && InitiativeRegeln.LeitungGueltig(mitglied.Rolle, mitglied.GueltigBis);
    }
}
