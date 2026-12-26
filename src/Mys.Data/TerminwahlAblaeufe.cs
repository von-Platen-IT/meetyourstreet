using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Fehlerart der internen Terminwahl (M36, E-MYS-46).</summary>
public enum TerminwahlAblaufFehler
{
    Eingabe,
    NichtGefunden,
    Verboten,
    Konflikt,
    Ausfall
}

/// <summary>Ergebnis eines Terminwahl-Vorgangs (M36).</summary>
public sealed record TerminwahlAblaufErgebnis(
    TerminwahlAblaufFehler? Fehler,
    Guid? TerminwahlId,
    Guid? VorschlagId);

/// <summary>Interne Summen einer Terminwahl (M36, § 46).</summary>
public sealed record TerminwahlSummenErgebnis(
    TerminwahlAblaufFehler? Fehler,
    IReadOnlyList<TerminwahlSummeEintrag> Summen);

/// <summary>Gelesene Terminwahl mit Vorschlaegen und internen Summen (M36).</summary>
public sealed record TerminwahlLesenErgebnis(
    TerminwahlAblaufFehler? Fehler,
    TerminwahlEintrag? Wahl,
    IReadOnlyList<TerminwahlVorschlagEintrag> Vorschlaege,
    IReadOnlyList<TerminwahlSummeEintrag> Summen);

/// <summary>
/// Interne Terminwahl nach M36 (datastructure.md Teil 4 § 42, § 46; E-MYS-46).
/// Nur aktive Mitglieder stimmen; die Leitung schlaegt vor, bestaetigt und verwirft.
/// Keine automatische Mehrheit, kein Quorum, keine Veroeffentlichung, kein RWI-Aufruf.
/// </summary>
public sealed class TerminwahlAblaeufe
{
    private readonly TerminwahlRepository _terminwahlen;
    private readonly InitiativeRepository _initiativen;

    public TerminwahlAblaeufe(
        TerminwahlRepository terminwahlen,
        InitiativeRepository initiativen)
    {
        _terminwahlen = terminwahlen;
        _initiativen = initiativen;
    }

    /// <summary>
    /// Legt Vorschlaege an (nur Leitung, mindestens zwei, je gueltig). Legt bei Bedarf
    /// eine offene Wahl an; eine vorhandene offene Wahl wird weiterverwendet.
    /// </summary>
    public async Task<TerminwahlAblaufErgebnis> VorschlaegeAnlegenAsync(
        Guid initiativeId,
        Guid kontoId,
        IReadOnlyList<(DateTimeOffset Beginn, DateTimeOffset Ende, string Zeitzone)> vorschlaege)
    {
        if (initiativeId == Guid.Empty || kontoId == Guid.Empty)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
        }

        if (!await IstLeitungAsync(initiativeId, kontoId))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Verboten, null, null);
        }

        if (vorschlaege is null || vorschlaege.Count < TerminwahlRegeln.MinVorschlaege)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
        }

        foreach (var vorschlag in vorschlaege)
        {
            if (!TerminwahlRegeln.IstVorschlagGueltig(vorschlag.Zeitzone, vorschlag.Beginn, vorschlag.Ende))
            {
                return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
            }
        }

        var jetzt = DateTimeOffset.UtcNow;
        var vorhanden = await _terminwahlen.WahlZurInitiativeAsync(initiativeId);
        Guid terminwahlId;
        if (vorhanden is not null && TerminwahlRegeln.NimmtStimmenAn(vorhanden.Zustand))
        {
            terminwahlId = vorhanden.TerminwahlId;
        }
        else
        {
            terminwahlId = await _terminwahlen.WahlAnlegenAsync(new TerminwahlEintrag
            {
                InitiativeId = initiativeId,
                Zustand = TerminwahlRegeln.ZustandOffen,
                ErstelltAm = jetzt
            });
        }

        foreach (var vorschlag in vorschlaege)
        {
            await _terminwahlen.VorschlagAnlegenAsync(new TerminwahlVorschlagEintrag
            {
                TerminwahlId = terminwahlId,
                BeginnAm = vorschlag.Beginn,
                EndeAm = vorschlag.Ende,
                Zeitzone = vorschlag.Zeitzone,
                ErstelltAm = jetzt
            });
        }

        return new TerminwahlAblaufErgebnis(null, terminwahlId, null);
    }

    /// <summary>
    /// Setzt die eigene Stimme (nur aktives Mitglied, Wahl offen, Vorschlag derselben Wahl).
    /// Eine erneute Stimme ueberschreibt die eigene.
    /// </summary>
    public async Task<TerminwahlAblaufErgebnis> StimmeSetzenAsync(
        Guid terminwahlId,
        Guid kontoId,
        Guid vorschlagId,
        string? stimme)
    {
        if (terminwahlId == Guid.Empty || kontoId == Guid.Empty || vorschlagId == Guid.Empty)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
        }

        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.NichtGefunden, null, null);
        }

        if (!await IstAktivesMitgliedAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Verboten, terminwahlId, null);
        }

        var vorschlag = await _terminwahlen.VorschlagLesenAsync(vorschlagId);
        if (vorschlag is null)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.NichtGefunden, terminwahlId, null);
        }

        if (vorschlag.TerminwahlId != terminwahlId)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, terminwahlId, vorschlagId);
        }

        if (!TerminwahlRegeln.NimmtStimmenAn(wahl.Zustand))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, terminwahlId, vorschlagId);
        }

        if (!TerminwahlRegeln.IstStimmeGueltig(stimme))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, terminwahlId, vorschlagId);
        }

        await _terminwahlen.StimmeSetzenAsync(vorschlagId, kontoId, stimme!, DateTimeOffset.UtcNow);
        return new TerminwahlAblaufErgebnis(null, terminwahlId, vorschlagId);
    }

    /// <summary>
    /// Bestaetigt einen Vorschlag (nur Leitung, Wahl offen, Vorschlag derselben Wahl).
    /// Wiederholte Bestaetigung mit demselben Vorschlag ist idempotent; ein anderer
    /// Vorschlag nach bestaetigt ist ein Konflikt. Keine Veroeffentlichung.
    /// </summary>
    public async Task<TerminwahlAblaufErgebnis> BestaetigenAsync(
        Guid terminwahlId,
        Guid kontoId,
        Guid vorschlagId)
    {
        if (terminwahlId == Guid.Empty || kontoId == Guid.Empty || vorschlagId == Guid.Empty)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
        }

        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.NichtGefunden, null, null);
        }

        if (!await IstLeitungAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Verboten, terminwahlId, null);
        }

        var vorschlag = await _terminwahlen.VorschlagLesenAsync(vorschlagId);
        if (vorschlag is null)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.NichtGefunden, terminwahlId, null);
        }

        if (vorschlag.TerminwahlId != terminwahlId)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, terminwahlId, vorschlagId);
        }

        if (wahl.Zustand == TerminwahlRegeln.ZustandBestaetigt)
        {
            return wahl.GewaehlterVorschlagId == vorschlagId
                ? new TerminwahlAblaufErgebnis(null, terminwahlId, vorschlagId)
                : new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, vorschlagId);
        }

        if (!TerminwahlRegeln.KannBestaetigen(wahl.Zustand))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, terminwahlId, vorschlagId);
        }

        var gesetzt = await _terminwahlen.BestaetigenAsync(terminwahlId, vorschlagId, DateTimeOffset.UtcNow);
        return gesetzt
            ? new TerminwahlAblaufErgebnis(null, terminwahlId, vorschlagId)
            : new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, vorschlagId);
    }

    /// <summary>Verwirft eine offene Wahl (nur Leitung); wiederholtes Verwerfen ist idempotent.</summary>
    public async Task<TerminwahlAblaufErgebnis> VerwerfenAsync(Guid terminwahlId, Guid kontoId)
    {
        if (terminwahlId == Guid.Empty || kontoId == Guid.Empty)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Eingabe, null, null);
        }

        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.NichtGefunden, null, null);
        }

        if (!await IstLeitungAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Verboten, terminwahlId, null);
        }

        if (wahl.Zustand == TerminwahlRegeln.ZustandVerworfen)
        {
            return new TerminwahlAblaufErgebnis(null, terminwahlId, null);
        }

        if (wahl.Zustand != TerminwahlRegeln.ZustandOffen)
        {
            return new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, null);
        }

        var gesetzt = await _terminwahlen.VerwerfenAsync(terminwahlId, DateTimeOffset.UtcNow);
        return gesetzt
            ? new TerminwahlAblaufErgebnis(null, terminwahlId, null)
            : new TerminwahlAblaufErgebnis(TerminwahlAblaufFehler.Konflikt, terminwahlId, null);
    }

    /// <summary>Interne Summen (nur aktives Mitglied).</summary>
    public async Task<TerminwahlSummenErgebnis> SummenAsync(Guid terminwahlId, Guid kontoId)
    {
        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlSummenErgebnis(TerminwahlAblaufFehler.NichtGefunden, Array.Empty<TerminwahlSummeEintrag>());
        }

        if (!await IstAktivesMitgliedAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlSummenErgebnis(TerminwahlAblaufFehler.Verboten, Array.Empty<TerminwahlSummeEintrag>());
        }

        var summen = await _terminwahlen.SummenAsync(terminwahlId);
        return new TerminwahlSummenErgebnis(null, summen);
    }

    /// <summary>Wahl, Vorschlaege und interne Summen (nur aktives Mitglied).</summary>
    public async Task<TerminwahlLesenErgebnis> LesenAsync(Guid terminwahlId, Guid kontoId)
    {
        var wahl = await _terminwahlen.WahlLesenAsync(terminwahlId);
        if (wahl is null)
        {
            return new TerminwahlLesenErgebnis(
                TerminwahlAblaufFehler.NichtGefunden,
                null,
                Array.Empty<TerminwahlVorschlagEintrag>(),
                Array.Empty<TerminwahlSummeEintrag>());
        }

        if (!await IstAktivesMitgliedAsync(wahl.InitiativeId, kontoId))
        {
            return new TerminwahlLesenErgebnis(
                TerminwahlAblaufFehler.Verboten,
                null,
                Array.Empty<TerminwahlVorschlagEintrag>(),
                Array.Empty<TerminwahlSummeEintrag>());
        }

        var vorschlaege = await _terminwahlen.VorschlaegeAsync(terminwahlId);
        var summen = await _terminwahlen.SummenAsync(terminwahlId);
        return new TerminwahlLesenErgebnis(null, wahl, vorschlaege, summen);
    }

    private async Task<bool> IstLeitungAsync(Guid initiativeId, Guid kontoId)
    {
        var mitglied = await _initiativen.AktivesMitgliedAsync(initiativeId, kontoId);
        return mitglied is not null
            && InitiativeRegeln.LeitungGueltig(mitglied.Rolle, mitglied.GueltigBis);
    }

    private async Task<bool> IstAktivesMitgliedAsync(Guid initiativeId, Guid kontoId)
    {
        var mitglied = await _initiativen.AktivesMitgliedAsync(initiativeId, kontoId);
        return mitglied is not null
            && mitglied.GueltigBis is null
            && InitiativeRegeln.IstRolle(mitglied.Rolle);
    }
}
