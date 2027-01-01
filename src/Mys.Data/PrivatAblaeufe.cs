using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum KontaktAblaufStatus
{
    Erfolg,
    Abgewiesen,
    Blockiert,
    NichtGefunden,
    Konflikt
}

public sealed record KontaktAblaufErgebnis(
    KontaktAblaufStatus Status,
    Guid? KontaktanfrageId = null,
    Guid? GespraechId = null,
    bool Neu = false);

public enum NachrichtAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

public sealed record NachrichtAblaufErgebnis(
    NachrichtAblaufStatus Status,
    Guid? NachrichtId = null,
    int? Sequenz = null,
    bool Neu = false);

public sealed record NachrichtLeseErgebnis(
    NachrichtAblaufStatus Status,
    IReadOnlyList<NachrichtEintrag> Nachrichten);

/// <summary>Ergebnis der Kontaktliste samt <c>hatMehr</c> (MYS-13-07, § 60).</summary>
public sealed record KontaktListeErgebnis(
    IReadOnlyList<KontaktEintrag> Kontakte,
    bool HatMehr);

/// <summary>
/// Kontaktanfragen nach M23 (datastructure.md Teil 4 § 37-38; E-MYS-20, E-MYS-21) und die
/// Kontaktliste (MYS-13-07, § 60). RWI-Verhältnisse werden über
/// <see cref="RwiVerhaeltnisAblaeufe"/> nachgehalten; ein RWI-Ausfall ist unschädlich.
/// </summary>
public sealed class KontaktAblaeufe
{
    private readonly KontaktanfrageRepository _anfragen;
    private readonly GespraechRepository _gespraeche;
    private readonly SperreRepository? _sperren;
    private readonly RwiVerhaeltnisAblaeufe? _verhaeltnisse;
    private readonly BeitragRepository? _beitraege;

    public KontaktAblaeufe(
        KontaktanfrageRepository anfragen,
        GespraechRepository gespraeche,
        SperreRepository? sperren = null,
        RwiVerhaeltnisAblaeufe? verhaeltnisse = null,
        BeitragRepository? beitraege = null)
    {
        _anfragen = anfragen;
        _gespraeche = gespraeche;
        _sperren = sperren;
        _verhaeltnisse = verhaeltnisse;
        _beitraege = beitraege;
    }

    /// <summary>
    /// Kontaktliste (MYS-13-07, § 60): angenommene Kontaktanfragen in beiden Richtungen.
    /// <paramref name="limit"/> wird auf 1..200 begrenzt (Standard 100).
    /// </summary>
    public async Task<KontaktListeErgebnis> KontakteAsync(Guid kontoId, int? limit = null)
    {
        if (kontoId == Guid.Empty)
        {
            return new KontaktListeErgebnis(Array.Empty<KontaktEintrag>(), false);
        }

        var grenze = Math.Clamp(limit ?? 100, 1, 200);
        var zeilen = await _anfragen.KontakteAsync(kontoId, grenze + 1);
        var hatMehr = zeilen.Count > grenze;
        var liste = hatMehr ? zeilen.Take(grenze).ToList() : zeilen.ToList();
        return new KontaktListeErgebnis(liste, hatMehr);
    }

    /// <summary>
    /// Öffnet das Einzelgespräch zu einem angenommenen Kontakt (MYS-13-07, Teil B.2):
    /// vorhandenes Gespräch zurückgeben, sonst anlegen (idempotent). Aktive Sperre → Blockiert,
    /// kein angenommener Kontakt → NichtGefunden.
    /// </summary>
    public async Task<KontaktAblaufErgebnis> GespraechOeffnenAsync(
        Guid kontoId,
        Guid gegenueberKontoId,
        DateTimeOffset? jetzt = null)
    {
        if (kontoId == Guid.Empty || gegenueberKontoId == Guid.Empty || kontoId == gegenueberKontoId)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen);
        }

        if (_sperren is not null && await _sperren.IstBlockiertAsync(kontoId, gegenueberKontoId))
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Blockiert);
        }

        var anfrage = await _anfragen.AngenommeneZwischenAsync(kontoId, gegenueberKontoId);
        if (anfrage is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden);
        }

        var vorhanden = await _gespraeche.ZuKontaktanfrageAsync(anfrage.KontaktanfrageId);
        if (vorhanden is not null && vorhanden.Zustand != PrivatRegeln.GespraechGeloescht)
        {
            return new KontaktAblaufErgebnis(
                KontaktAblaufStatus.Erfolg, anfrage.KontaktanfrageId, vorhanden.GespraechId, Neu: false);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        Guid gespraechId;
        try
        {
            using var connection = _anfragen.Db.Oeffne();
            using var transaction = connection.BeginTransaction();
            gespraechId = await _gespraeche.AnlegenAsync(new GespraechEintrag
            {
                Art = PrivatRegeln.GespraechArtEinzel,
                KontaktanfrageId = anfrage.KontaktanfrageId,
                Zustand = PrivatRegeln.GespraechAktiv,
                ErstelltAm = zeitpunkt
            }, connection, transaction);

            await _gespraeche.TeilnehmerAnlegenAsync(new GespraechTeilnehmerEintrag
            {
                GespraechId = gespraechId,
                KontoId = anfrage.VonKontoId,
                Rolle = PrivatRegeln.RolleMitglied,
                GueltigVon = zeitpunkt
            }, connection, transaction);

            await _gespraeche.TeilnehmerAnlegenAsync(new GespraechTeilnehmerEintrag
            {
                GespraechId = gespraechId,
                KontoId = anfrage.AnKontoId,
                Rolle = PrivatRegeln.RolleMitglied,
                GueltigVon = zeitpunkt
            }, connection, transaction);

            transaction.Commit();
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        {
            var nachgeholt = await _gespraeche.ZuKontaktanfrageAsync(anfrage.KontaktanfrageId);
            if (nachgeholt is null)
            {
                return new KontaktAblaufErgebnis(KontaktAblaufStatus.Konflikt, anfrage.KontaktanfrageId);
            }

            return new KontaktAblaufErgebnis(
                KontaktAblaufStatus.Erfolg, anfrage.KontaktanfrageId, nachgeholt.GespraechId, Neu: false);
        }

        await RwiGespraechAngelegtAsync(gespraechId, anfrage);
        return new KontaktAblaufErgebnis(
            KontaktAblaufStatus.Erfolg, anfrage.KontaktanfrageId, gespraechId, Neu: true);
    }

    /// <summary>
    /// Stellt eine Kontaktanfrage. Eine doppelte Betoetigung erzeugt keine zweite offene Anfrage.
    /// Nach Ablehnung oder Ruecknahme ist eine erneute Anfrage ohne Richtungswechsel gesperrt.
    /// </summary>
    public async Task<KontaktAblaufErgebnis> StellenAsync(
        Guid vonKontoId,
        Guid anKontoId,
        Guid? bezugBeitragId,
        string? hinweis = null,
        DateTimeOffset? jetzt = null)
    {
        if (vonKontoId == Guid.Empty || anKontoId == Guid.Empty || vonKontoId == anKontoId)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen);
        }

        // E-MYS-24: Eine aktive Sperre in eine Richtung blockiert neue Anfragen in beide Richtungen.
        if (_sperren is not null && await _sperren.IstBlockiertAsync(vonKontoId, anKontoId))
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Blockiert);
        }

        var vorhanden = await _anfragen.OffeneAnfrageAsync(vonKontoId, anKontoId, bezugBeitragId);
        if (vorhanden is not null)
        {
            return new KontaktAblaufErgebnis(
                KontaktAblaufStatus.Erfolg, vorhanden.KontaktanfrageId, Neu: false);
        }

        if (await _anfragen.IstErneuteAnfrageBlockiertAsync(vonKontoId, anKontoId))
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Blockiert);
        }

        var id = await _anfragen.AnlegenAsync(new KontaktanfrageEintrag
        {
            VonKontoId = vonKontoId,
            AnKontoId = anKontoId,
            BezugBeitragId = bezugBeitragId,
            Zustand = PrivatRegeln.KontaktanfrageOffen,
            ErstelltAm = jetzt ?? DateTimeOffset.UtcNow,
            Hinweis = hinweis
        });
        return new KontaktAblaufErgebnis(KontaktAblaufStatus.Erfolg, id, Neu: true);
    }

    /// <summary>
    /// Nimmt eine offene Anfrage an (nur der Empfaenger). Legt genau ein Einzelgespraech und
    /// zwei Teilnehmer an (E-MYS-21).
    /// </summary>
    public async Task<KontaktAblaufErgebnis> AnnehmenAsync(
        Guid kontaktanfrageId,
        Guid empfaengerKontoId,
        DateTimeOffset? jetzt = null)
    {
        var anfrage = await _anfragen.LesenAsync(kontaktanfrageId);
        if (anfrage is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden);
        }

        if (anfrage.AnKontoId != empfaengerKontoId)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
        }

        if (anfrage.Zustand != PrivatRegeln.KontaktanfrageOffen)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        using var connection = _anfragen.Db.Oeffne();
        using var transaction = connection.BeginTransaction();

        var gesetzt = await _anfragen.ZustandSetzenAsync(
            kontaktanfrageId,
            PrivatRegeln.KontaktanfrageOffen,
            PrivatRegeln.KontaktanfrageAngenommen,
            zeitpunkt,
            null,
            connection,
            transaction);
        if (!gesetzt)
        {
            transaction.Rollback();
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
        }

        var gespraechId = await _gespraeche.AnlegenAsync(new GespraechEintrag
        {
            Art = PrivatRegeln.GespraechArtEinzel,
            KontaktanfrageId = kontaktanfrageId,
            Zustand = PrivatRegeln.GespraechAktiv,
            ErstelltAm = zeitpunkt
        }, connection, transaction);

        await _gespraeche.TeilnehmerAnlegenAsync(new GespraechTeilnehmerEintrag
        {
            GespraechId = gespraechId,
            KontoId = anfrage.VonKontoId,
            Rolle = PrivatRegeln.RolleMitglied,
            GueltigVon = zeitpunkt
        }, connection, transaction);

        await _gespraeche.TeilnehmerAnlegenAsync(new GespraechTeilnehmerEintrag
        {
            GespraechId = gespraechId,
            KontoId = anfrage.AnKontoId,
            Rolle = PrivatRegeln.RolleMitglied,
            GueltigVon = zeitpunkt
        }, connection, transaction);

        transaction.Commit();
        await RwiKontaktAngenommenAsync(anfrage, gespraechId);
        return new KontaktAblaufErgebnis(
            KontaktAblaufStatus.Erfolg, kontaktanfrageId, gespraechId, Neu: true);
    }

    /// <summary>Lehnt eine offene Anfrage ab (nur der Empfaenger). Kein Gespraech.</summary>
    public async Task<KontaktAblaufErgebnis> AblehnenAsync(
        Guid kontaktanfrageId,
        Guid empfaengerKontoId,
        DateTimeOffset? jetzt = null)
    {
        var anfrage = await _anfragen.LesenAsync(kontaktanfrageId);
        if (anfrage is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden);
        }

        if (anfrage.AnKontoId != empfaengerKontoId || anfrage.Zustand != PrivatRegeln.KontaktanfrageOffen)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
        }

        var gesetzt = await _anfragen.ZustandSetzenAsync(
            kontaktanfrageId,
            PrivatRegeln.KontaktanfrageOffen,
            PrivatRegeln.KontaktanfrageAbgelehnt,
            jetzt ?? DateTimeOffset.UtcNow,
            null);
        return new KontaktAblaufErgebnis(
            gesetzt ? KontaktAblaufStatus.Erfolg : KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
    }

    /// <summary>Zieht eine offene Anfrage zurueck (nur der Absender).</summary>
    public async Task<KontaktAblaufErgebnis> ZurueckziehenAsync(
        Guid kontaktanfrageId,
        Guid absenderKontoId,
        DateTimeOffset? jetzt = null)
    {
        var anfrage = await _anfragen.LesenAsync(kontaktanfrageId);
        if (anfrage is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden);
        }

        if (anfrage.VonKontoId != absenderKontoId || anfrage.Zustand != PrivatRegeln.KontaktanfrageOffen)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
        }

        var gesetzt = await _anfragen.ZustandSetzenAsync(
            kontaktanfrageId,
            PrivatRegeln.KontaktanfrageOffen,
            PrivatRegeln.KontaktanfrageZurueckgezogen,
            null,
            null);
        return new KontaktAblaufErgebnis(
            gesetzt ? KontaktAblaufStatus.Erfolg : KontaktAblaufStatus.Abgewiesen, kontaktanfrageId);
    }

    /// <summary>
    /// Beendet ein Einzelgespraech (nur ein Teilnehmer). Setzt die Kontaktanfrage auf beendet,
    /// beendet das Gespraech und die Teilnahmen; der Zugriff endet sofort.
    /// </summary>
    public async Task<KontaktAblaufErgebnis> BeendenAsync(
        Guid gespraechId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var gespraech = await _gespraeche.LesenAsync(gespraechId);
        if (gespraech is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden);
        }

        if (!await _gespraeche.DarfZugreifenAsync(gespraechId, kontoId))
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.Abgewiesen, GespraechId: gespraechId);
        }

        if (gespraech.KontaktanfrageId is null)
        {
            return new KontaktAblaufErgebnis(KontaktAblaufStatus.NichtGefunden, GespraechId: gespraechId);
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        using var connection = _anfragen.Db.Oeffne();
        using var transaction = connection.BeginTransaction();

        await _anfragen.ZustandSetzenAsync(
            gespraech.KontaktanfrageId.Value,
            PrivatRegeln.KontaktanfrageAngenommen,
            PrivatRegeln.KontaktanfrageBeendet,
            null,
            zeitpunkt,
            connection,
            transaction);
        await _gespraeche.BeendenAsync(gespraechId, zeitpunkt, connection, transaction);
        await _gespraeche.TeilnehmerBeendenAlleAsync(gespraechId, zeitpunkt, connection, transaction);

        transaction.Commit();
        var anfrage = await _anfragen.LesenAsync(gespraech.KontaktanfrageId.Value);
        if (anfrage is not null)
        {
            await RwiKontaktBeendetAsync(anfrage, gespraechId);
        }

        return new KontaktAblaufErgebnis(
            KontaktAblaufStatus.Erfolg, gespraech.KontaktanfrageId, gespraechId);
    }

    private async Task RwiKontaktAngenommenAsync(KontaktanfrageEintrag anfrage, Guid gespraechId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenKontaktAsync(anfrage.VonKontoId, anfrage.AnKontoId);
            await _verhaeltnisse.EinreihenChatTeilnehmerAsync(gespraechId, anfrage.VonKontoId);
            await _verhaeltnisse.EinreihenChatTeilnehmerAsync(gespraechId, anfrage.AnKontoId);
            if (anfrage.BezugBeitragId is Guid beitragId && _beitraege is not null)
            {
                var beitrag = await _beitraege.LesenAsync(beitragId);
                if (beitrag is not null && Guid.TryParse(beitrag.RwiKennung, out var beitragKennung))
                {
                    await _verhaeltnisse.EinreihenChatZuAsync(gespraechId, beitragKennung);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich; die Nachhol-Liste holt das Verhältnis nach.
        }
    }

    private async Task RwiKontaktBeendetAsync(KontaktanfrageEintrag anfrage, Guid gespraechId)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenKontaktWiderrufAsync(anfrage.VonKontoId, anfrage.AnKontoId);
            await _verhaeltnisse.EinreihenChatTeilnehmerWiderrufAsync(gespraechId, anfrage.VonKontoId);
            await _verhaeltnisse.EinreihenChatTeilnehmerWiderrufAsync(gespraechId, anfrage.AnKontoId);
            if (anfrage.BezugBeitragId is Guid beitragId && _beitraege is not null)
            {
                var beitrag = await _beitraege.LesenAsync(beitragId);
                if (beitrag is not null && Guid.TryParse(beitrag.RwiKennung, out var beitragKennung))
                {
                    await _verhaeltnisse.EinreihenChatZuWiderrufAsync(gespraechId, beitragKennung);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich.
        }
    }

    private async Task RwiGespraechAngelegtAsync(Guid gespraechId, KontaktanfrageEintrag anfrage)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenChatTeilnehmerAsync(gespraechId, anfrage.VonKontoId);
            await _verhaeltnisse.EinreihenChatTeilnehmerAsync(gespraechId, anfrage.AnKontoId);
            if (anfrage.BezugBeitragId is Guid beitragId && _beitraege is not null)
            {
                var beitrag = await _beitraege.LesenAsync(beitragId);
                if (beitrag is not null && Guid.TryParse(beitrag.RwiKennung, out var beitragKennung))
                {
                    await _verhaeltnisse.EinreihenChatZuAsync(gespraechId, beitragKennung);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich.
        }
    }
}

/// <summary>
/// Nachrichten in einem Einzelgespraech (datastructure.md Teil 4 § 39; E-MYS-21, E-MYS-22).
/// Zugriff nur fuer aktive Teilnehmer; kein Endpunkt, kein SignalR, kein RWI-Aufruf.
/// </summary>
public sealed class NachrichtAblaeufe
{
    private readonly NachrichtRepository _nachrichten;
    private readonly GespraechRepository _gespraeche;

    public NachrichtAblaeufe(NachrichtRepository nachrichten, GespraechRepository gespraeche)
    {
        _nachrichten = nachrichten;
        _gespraeche = gespraeche;
    }

    public async Task<NachrichtAblaufErgebnis> SendenAsync(
        Guid gespraechId,
        Guid absenderKontoId,
        string text,
        string idempotenzSchluessel,
        DateTimeOffset? jetzt = null)
    {
        if (!await _gespraeche.DarfZugreifenAsync(gespraechId, absenderKontoId))
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.Abgewiesen);
        }

        var ergebnis = await _nachrichten.SendenAsync(
            gespraechId, absenderKontoId, text, idempotenzSchluessel, jetzt ?? DateTimeOffset.UtcNow);

        return ergebnis.Status switch
        {
            NachrichtSendeStatus.Neu => new NachrichtAblaufErgebnis(
                NachrichtAblaufStatus.Erfolg, ergebnis.NachrichtId, ergebnis.Sequenz, Neu: true),
            NachrichtSendeStatus.Wiederholt => new NachrichtAblaufErgebnis(
                NachrichtAblaufStatus.Erfolg, ergebnis.NachrichtId, ergebnis.Sequenz, Neu: false),
            _ => new NachrichtAblaufErgebnis(
                NachrichtAblaufStatus.Konflikt, ergebnis.NachrichtId, ergebnis.Sequenz)
        };
    }

    public async Task<NachrichtAblaufErgebnis> BearbeitenAsync(
        Guid nachrichtId,
        Guid kontoId,
        string text,
        DateTimeOffset? jetzt = null)
    {
        var nachricht = await _nachrichten.LesenAsync(nachrichtId);
        if (nachricht is null)
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.NichtGefunden);
        }

        if (nachricht.AbsenderKontoId != kontoId
            || !await _gespraeche.DarfZugreifenAsync(nachricht.GespraechId, kontoId)
            || nachricht.Zustand == PrivatRegeln.NachrichtGeloescht)
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.Abgewiesen, nachrichtId);
        }

        var geaendert = await _nachrichten.BearbeitenAsync(
            nachrichtId, text, jetzt ?? DateTimeOffset.UtcNow);
        return new NachrichtAblaufErgebnis(
            geaendert ? NachrichtAblaufStatus.Erfolg : NachrichtAblaufStatus.Abgewiesen, nachrichtId);
    }

    public async Task<NachrichtAblaufErgebnis> LoeschenAsync(
        Guid nachrichtId,
        Guid kontoId,
        DateTimeOffset? jetzt = null)
    {
        var nachricht = await _nachrichten.LesenAsync(nachrichtId);
        if (nachricht is null)
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.NichtGefunden);
        }

        if (nachricht.AbsenderKontoId != kontoId
            || !await _gespraeche.DarfZugreifenAsync(nachricht.GespraechId, kontoId))
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.Abgewiesen, nachrichtId);
        }

        if (nachricht.Zustand == PrivatRegeln.NachrichtGeloescht)
        {
            return new NachrichtAblaufErgebnis(NachrichtAblaufStatus.Erfolg, nachrichtId);
        }

        var geaendert = await _nachrichten.LoeschenAsync(
            nachrichtId, jetzt ?? DateTimeOffset.UtcNow);
        return new NachrichtAblaufErgebnis(
            geaendert ? NachrichtAblaufStatus.Erfolg : NachrichtAblaufStatus.Abgewiesen, nachrichtId);
    }

    /// <summary>Vorwaerts nachholen: neuere Nachrichten nach der letzten bekannten Sequenz.</summary>
    public async Task<NachrichtLeseErgebnis> NachholenAsync(
        Guid gespraechId,
        Guid kontoId,
        int nachSequenz,
        int limit = 100)
    {
        if (!await _gespraeche.DarfZugreifenAsync(gespraechId, kontoId))
        {
            return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Abgewiesen, Array.Empty<NachrichtEintrag>());
        }

        var liste = await _nachrichten.NachholenAsync(gespraechId, nachSequenz, limit);
        return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Erfolg, liste);
    }

    /// <summary>Rueckwaerts: aeltere Nachrichten vor der ersten bekannten Sequenz, absteigend.</summary>
    public async Task<NachrichtLeseErgebnis> VerlaufAsync(
        Guid gespraechId,
        Guid kontoId,
        int? vorSequenz = null,
        int limit = 100)
    {
        if (!await _gespraeche.DarfZugreifenAsync(gespraechId, kontoId))
        {
            return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Abgewiesen, Array.Empty<NachrichtEintrag>());
        }

        var liste = await _nachrichten.VerlaufAsync(gespraechId, vorSequenz, limit);
        return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Erfolg, liste);
    }

    /// <summary>Neuabgleich eines geladenen Ausschnitts; Aenderungen und Loeschungen werden uebernommen.</summary>
    public async Task<NachrichtLeseErgebnis> AbgleichenAsync(
        Guid gespraechId,
        Guid kontoId,
        int vonSequenz,
        int bisSequenz)
    {
        if (!await _gespraeche.DarfZugreifenAsync(gespraechId, kontoId))
        {
            return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Abgewiesen, Array.Empty<NachrichtEintrag>());
        }

        var liste = await _nachrichten.AusschnittAsync(gespraechId, vonSequenz, bisSequenz);
        return new NachrichtLeseErgebnis(NachrichtAblaufStatus.Erfolg, liste);
    }
}
