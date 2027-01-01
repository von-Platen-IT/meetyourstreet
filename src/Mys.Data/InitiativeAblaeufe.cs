using ItKuemmerer.MeetYourStreet.Core;
using Npgsql;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum InitiativeAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

public sealed record InitiativeAblaufErgebnis(
    InitiativeAblaufStatus Status,
    Guid? InitiativeId = null,
    bool Neu = false);

/// <summary>
/// Initiative und Mitgliedschaft nach M33/M37 (datastructure.md Teil 4 § 40).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf; eine Zusage ist kein Beitritt.
/// </summary>
public sealed class InitiativeAblaeufe
{
    private readonly InitiativeRepository _initiativen;
    private readonly BeitragRepository _beitraege;
    private readonly GespraechRepository _gespraeche;
    private readonly RwiVerhaeltnisAblaeufe? _verhaeltnisse;

    public InitiativeAblaeufe(
        InitiativeRepository initiativen,
        BeitragRepository beitraege,
        GespraechRepository gespraeche,
        RwiVerhaeltnisAblaeufe? verhaeltnisse = null)
    {
        _initiativen = initiativen;
        _beitraege = beitraege;
        _gespraeche = gespraeche;
        _verhaeltnisse = verhaeltnisse;
    }

    /// <summary>
    /// Gruendet eine Initiative nur aus einem eigenen, veroeffentlichten Beitrag.
    /// Titel und Ziel sind Vorschlaege aus dem Beitragstext und aenderbar.
    /// Ein zweiter Aufruf liefert dieselbe Initiative.
    /// </summary>
    public async Task<InitiativeAblaufErgebnis> GruendenAsync(
        Guid beitragId,
        Guid kontoId,
        string? titel = null,
        string? ziel = null,
        DateTimeOffset? jetzt = null)
    {
        var beitrag = await _beitraege.LesenAsync(beitragId);
        if (beitrag is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (beitrag.VerfasserKontoId != kontoId)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen);
        }

        if (beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen);
        }

        var vorhanden = await _initiativen.ZuUrsprungsbeitragAsync(beitragId);
        if (vorhanden is not null)
        {
            return new InitiativeAblaufErgebnis(
                InitiativeAblaufStatus.Erfolg, vorhanden.InitiativeId, Neu: false);
        }

        var vorschlag = VorschlagAusBeitrag(beitrag.Text);
        var gewaehlterTitel = string.IsNullOrWhiteSpace(titel) ? vorschlag : titel.Trim();
        var gewaehltesZiel = string.IsNullOrWhiteSpace(ziel) ? vorschlag : ziel.Trim();
        if (!InitiativeRegeln.TitelZielGueltig(gewaehlterTitel, gewaehltesZiel))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        try
        {
            var id = await _initiativen.AnlegenAsync(
                new InitiativeEintrag
                {
                    UrsprungBeitragId = beitragId,
                    Titel = gewaehlterTitel,
                    Ziel = gewaehltesZiel,
                    Zustand = InitiativeRegeln.ZustandAktiv,
                    LeitungKontoId = kontoId,
                    ErstelltAm = zeitpunkt
                },
                new InitiativeMitgliedEintrag
                {
                    KontoId = kontoId,
                    Rolle = InitiativeRegeln.RolleLeitung,
                    GueltigVon = zeitpunkt,
                    BeitrittAm = zeitpunkt
                },
                new GespraechEintrag
                {
                    Art = PrivatRegeln.GespraechArtGruppe,
                    Zustand = PrivatRegeln.GespraechAktiv,
                    ErstelltAm = zeitpunkt
                },
                new GespraechTeilnehmerEintrag
                {
                    KontoId = kontoId,
                    Rolle = PrivatRegeln.RolleLeitung,
                    GueltigVon = zeitpunkt
                });
            var raum = await _initiativen.GruppenraumAsync(id);
            if (raum is not null)
            {
                await RwiChatTeilnehmerAsync(raum.GespraechId, kontoId);
            }

            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, id, Neu: true);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            var nachgeholt = await _initiativen.ZuUrsprungsbeitragAsync(beitragId);
            return nachgeholt is null
                ? new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Konflikt)
                : new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, nachgeholt.InitiativeId, Neu: false);
        }
    }

    private static string VorschlagAusBeitrag(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var ersteZeile = text.Trim()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
        if (string.IsNullOrWhiteSpace(ersteZeile))
        {
            return string.Empty;
        }

        return ersteZeile.Length <= 120 ? ersteZeile : ersteZeile[..120].Trim();
    }

    /// <summary>Beitritt nur solange aktiv; idempotent, keine zweite aktive Mitgliedschaft.</summary>
    public async Task<InitiativeAblaufErgebnis> BeitretenAsync(
        Guid initiativeId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (!InitiativeRegeln.NimmtNeueMitgliederAn(initiative.Zustand))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        var aktiv = await _initiativen.AktivesMitgliedAsync(initiativeId, kontoId);
        if (aktiv is not null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId, Neu: false);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        try
        {
            var neu = await _initiativen.MitgliedAnlegenAsync(new InitiativeMitgliedEintrag
            {
                InitiativeId = initiativeId,
                KontoId = kontoId,
                Rolle = InitiativeRegeln.RolleMitglied,
                GueltigVon = zeitpunkt,
                BeitrittAm = zeitpunkt
            });

            var raum = await _initiativen.GruppenraumAsync(initiativeId);
            if (raum is not null)
            {
                var teilnahme = await _gespraeche.TeilnehmerLesenAsync(raum.GespraechId, kontoId);
                if (teilnahme is null)
                {
                    await _gespraeche.TeilnehmerAnlegenAsync(new GespraechTeilnehmerEintrag
                    {
                        GespraechId = raum.GespraechId,
                        KontoId = kontoId,
                        Rolle = PrivatRegeln.RolleMitglied,
                        GueltigVon = zeitpunkt
                    });
                    await RwiChatTeilnehmerAsync(raum.GespraechId, kontoId);
                }
            }

            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId, Neu: neu);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId, Neu: false);
        }
    }

    /// <summary>Austritt beendet den Zugriff sofort und beendet die Gruppenteilnahme; idempotent.</summary>
    public async Task<InitiativeAblaufErgebnis> AustretenAsync(
        Guid initiativeId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        await _initiativen.AustrittAsync(initiativeId, kontoId, zeitpunkt);

        var raum = await _initiativen.GruppenraumAsync(initiativeId);
        if (raum is not null)
        {
            await _gespraeche.TeilnehmerBeendenAsync(raum.GespraechId, kontoId, zeitpunkt);
            await RwiChatTeilnehmerWiderrufAsync(raum.GespraechId, kontoId);
        }

        return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId);
    }

    /// <summary>Titel und Ziel aendern (nur Leitung).</summary>
    public async Task<InitiativeAblaufErgebnis> TitelZielAendernAsync(
        Guid initiativeId,
        Guid kontoId,
        string titel,
        string ziel)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (!await IstLeitungAsync(initiative, kontoId))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        if (!InitiativeRegeln.TitelZielGueltig(titel, ziel))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        await _initiativen.TitelZielSetzenAsync(initiativeId, titel.Trim(), ziel.Trim());
        return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId);
    }

    /// <summary>
    /// Abschluss (nur Leitung): setzt abgeschlossen_am; optional ein eigener, bereits
    /// veroeffentlichter Beitrag als Ergebnis. Keine automatische Veroeffentlichung.
    /// </summary>
    public async Task<InitiativeAblaufErgebnis> AbschliessenAsync(
        Guid initiativeId,
        Guid kontoId,
        Guid? ergebnisBeitragId = null,
        DateTimeOffset? jetzt = null)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (!await IstLeitungAsync(initiative, kontoId))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        if (!InitiativeRegeln.IstUebergangErlaubt(initiative.Zustand, InitiativeRegeln.ZustandAbgeschlossen))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        if (ergebnisBeitragId is not null)
        {
            var beitrag = await _beitraege.LesenAsync(ergebnisBeitragId.Value);
            if (beitrag is null
                || beitrag.VerfasserKontoId != kontoId
                || beitrag.Zustand != BeitragRegeln.ZustandVeroeffentlicht)
            {
                return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
            }
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        await _initiativen.ZustandSetzenAsync(
            initiativeId,
            InitiativeRegeln.ZustandAbgeschlossen,
            zeitpunkt,
            null,
            ergebnisBeitragId);
        return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId);
    }

    /// <summary>Weiterfuehren (nur Leitung): abgeschlossen -> aktiv.</summary>
    public async Task<InitiativeAblaufErgebnis> WeiterfuehrenAsync(
        Guid initiativeId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (!await IstLeitungAsync(initiative, kontoId))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        if (initiative.Zustand != InitiativeRegeln.ZustandAbgeschlossen)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        await _initiativen.ZustandSetzenAsync(
            initiativeId,
            InitiativeRegeln.ZustandAktiv,
            null,
            null,
            null);
        return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId);
    }

    /// <summary>
    /// Schliessen (nur Leitung): setzt geschlossen_am, beendet alle Mitgliedschaften
    /// und den Gruppenraum.
    /// </summary>
    public async Task<InitiativeAblaufErgebnis> SchliessenAsync(
        Guid initiativeId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var initiative = await _initiativen.LesenAsync(initiativeId);
        if (initiative is null)
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.NichtGefunden);
        }

        if (!await IstLeitungAsync(initiative, kontoId))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        if (!InitiativeRegeln.IstUebergangErlaubt(initiative.Zustand, InitiativeRegeln.ZustandGeschlossen))
        {
            return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Abgewiesen, initiativeId);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        await _initiativen.ZustandSetzenAsync(
            initiativeId,
            InitiativeRegeln.ZustandGeschlossen,
            initiative.AbgeschlossenAm,
            zeitpunkt,
            null);
        await _initiativen.AlleMitgliedschaftenBeendenAsync(initiativeId, zeitpunkt);

        var raum = await _initiativen.GruppenraumAsync(initiativeId);
        if (raum is not null)
        {
            var teilnehmer = await _gespraeche.AktiveTeilnehmerKontenAsync(raum.GespraechId);
            await _gespraeche.BeendenAsync(raum.GespraechId, zeitpunkt);
            await _gespraeche.TeilnehmerBeendenAlleAsync(raum.GespraechId, zeitpunkt);
            foreach (var konto in teilnehmer)
            {
                await RwiChatTeilnehmerWiderrufAsync(raum.GespraechId, konto);
            }
        }

        return new InitiativeAblaufErgebnis(InitiativeAblaufStatus.Erfolg, initiativeId);
    }

    private async Task RwiChatTeilnehmerAsync(Guid gespraechId, Guid kontoId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenChatTeilnehmerAsync(gespraechId, kontoId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich; die Nachhol-Liste holt das Verhältnis nach.
        }
    }

    private async Task RwiChatTeilnehmerWiderrufAsync(Guid gespraechId, Guid kontoId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenChatTeilnehmerWiderrufAsync(gespraechId, kontoId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich.
        }
    }

    private async Task<bool> IstLeitungAsync(InitiativeEintrag initiative, Guid kontoId)
    {
        if (initiative.LeitungKontoId != kontoId)
        {
            return false;
        }

        var mitglied = await _initiativen.AktivesMitgliedAsync(initiative.InitiativeId, kontoId);
        return mitglied is not null
            && InitiativeRegeln.LeitungGueltig(mitglied.Rolle, mitglied.GueltigBis);
    }
}
