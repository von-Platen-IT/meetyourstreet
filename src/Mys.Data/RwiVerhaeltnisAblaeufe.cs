using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Schreibt Kommentarverhältnisse in den RWI und holt sie bei Ausfall nach (MYS-12-06A,
/// datastructure.md § 52). Kein Fehler wird nach außen geworfen; die Veröffentlichung darf
/// nicht scheitern.
/// </summary>
public sealed class RwiVerhaeltnisAblaeufe
{
    private readonly RwiNachholRepository _nachhol;
    private readonly IRwiVerhaeltnisse? _verhaeltnisse;

    public RwiVerhaeltnisAblaeufe(RwiNachholRepository nachhol, IRwiVerhaeltnisse? verhaeltnisse)
    {
        _nachhol = nachhol;
        _verhaeltnisse = verhaeltnisse;
    }

    /// <summary>
    /// Reiht das Kommentarverhältnis einer veröffentlichten Antwort ein und holt sofort nach.
    /// Nur wenn Elternbeitrag, Antwortkennung und Elternkennung vorhanden sind.
    /// </summary>
    public async Task EinreihenAntwortAsync(
        BeitragEintrag antwort,
        BeitragEintrag eltern,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || antwort.ElternbeitragId is null)
        {
            return;
        }

        if (!Guid.TryParse(antwort.RwiKennung, out var antwortKennung)
            || !Guid.TryParse(eltern.RwiKennung, out var elternKennung))
        {
            return;
        }

        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.Kommentar(antwort.ElternbeitragId.Value),
            KnotenGuid = antwortKennung,
            Rolle = "kommentar",
            VerhaeltnisArt = "baum",
            Bezug = "kommentar",
            Bezeichnung = "Kommentar-Thread",
            TraegerGuid = elternKennung,
            ElternGuid = elternKennung,
            AngelegtAm = DateTimeOffset.UtcNow
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Reiht das Austragen einer widerrufenen/gelöschten Antwort ein und holt sofort nach.</summary>
    public async Task EinreihenWiderrufAsync(
        BeitragEintrag antwort,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || antwort.ElternbeitragId is null)
        {
            return;
        }

        if (!Guid.TryParse(antwort.RwiKennung, out var antwortKennung))
        {
            return;
        }

        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.Kommentar(antwort.ElternbeitragId.Value),
            KnotenGuid = antwortKennung,
            Rolle = "kommentar",
            VerhaeltnisArt = "baum",
            Bezug = "kommentar",
            Bezeichnung = "Kommentar-Thread",
            AngelegtAm = DateTimeOffset.UtcNow
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Arbeitet offene Einträge der Reihe nach ab. Bei <c>an</c> wird zuerst angehängt; meldet
    /// der RWI <c>NichtGefunden</c>, wird das Verhältnis einmal angelegt und erneut angehängt.
    /// </summary>
    public async Task NachholenAsync(int hoechstens = 25, CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            var offene = await _nachhol.OffeneLesenAsync(hoechstens);
            foreach (var eintrag in offene)
            {
                try
                {
                    var ergebnis = await VersuchenAsync(eintrag, cancellationToken);
                    var erledigt = ergebnis is RwiVerhaeltnisErgebnis.Neu or RwiVerhaeltnisErgebnis.Vorhanden;
                    await _nachhol.VersuchenAsync(eintrag.Id, erledigt, !erledigt);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception)
                {
                    await _nachhol.VersuchenAsync(eintrag.Id, false, true);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Die Veröffentlichung darf nicht scheitern.
        }
    }

    private async Task<RwiVerhaeltnisErgebnis> VersuchenAsync(
        RwiNachholEintrag eintrag,
        CancellationToken cancellationToken)
    {
        var mitglied = new RwiMitglied(
            eintrag.VerhaeltnisGuid,
            eintrag.KnotenGuid,
            eintrag.ElternGuid,
            eintrag.Rolle);

        if (eintrag.Richtung == "ab")
        {
            return await _verhaeltnisse!.MitgliedAustragenAsync(mitglied, cancellationToken);
        }

        var ergebnis = await _verhaeltnisse!.MitgliedAnhaengenAsync(mitglied, cancellationToken);
        if (ergebnis == RwiVerhaeltnisErgebnis.NichtGefunden)
        {
            var verhaeltnis = new RwiVerhaeltnis(
                eintrag.VerhaeltnisGuid,
                eintrag.VerhaeltnisArt,
                eintrag.Bezug,
                eintrag.Bezeichnung,
                eintrag.TraegerGuid);
            var angelegt = await _verhaeltnisse.VerhaeltnisAnlegenAsync(verhaeltnis, cancellationToken);
            if (angelegt is RwiVerhaeltnisErgebnis.Ausfall or RwiVerhaeltnisErgebnis.Unbrauchbar)
            {
                return angelegt;
            }

            ergebnis = await _verhaeltnisse.MitgliedAnhaengenAsync(mitglied, cancellationToken);
        }

        return ergebnis;
    }
}
