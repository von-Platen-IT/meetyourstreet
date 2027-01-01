using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Fehlerart der Gruppenabläufe (MYS-13-06, Teil B).</summary>
public enum GruppeFehler
{
    Keiner,
    Eingabe,
    Konflikt,
    NichtGefunden,
    NichtErlaubt,
    Privat,
    ErstellerKannNichtAustreten,
    NichtMitglied
}

/// <summary>Ergebnis eines Gruppenbeitritts (neu oder bereits Mitglied).</summary>
public sealed record GruppeBeitrittErgebnis(bool Neu, GruppeFehler Fehler);

/// <summary>Ergebnis eines Gruppenanlegevorgangs.</summary>
public sealed record GruppeAnlegenErgebnis(Guid? GruppeId, GruppeFehler Fehler);

/// <summary>
/// Abläufe der Gruppen (MYS-13-06, datastructure.md § 59.4): Anlegen, Beitreten, Verlassen,
/// Aufnehmen und Entfernen. Die Mitgliedschaft wird als geschlossenes RWI-Verhältnis
/// <c>mitglied_von</c> über <see cref="RwiVerhaeltnisAblaeufe"/> nachgehalten; ein RWI-Ausfall
/// ist unschädlich (Nachhol-Liste).
/// </summary>
public sealed class GruppeAblaeufe
{
    private readonly GruppeRepository _gruppen;
    private readonly RwiVerhaeltnisAblaeufe? _verhaeltnisse;

    public GruppeAblaeufe(GruppeRepository gruppen, RwiVerhaeltnisAblaeufe? verhaeltnisse = null)
    {
        _gruppen = gruppen;
        _verhaeltnisse = verhaeltnisse;
    }

    public async Task<GruppeAnlegenErgebnis> AnlegenAsync(
        Guid kontoId,
        Guid ortId,
        string? name,
        string? sichtbarkeit,
        CancellationToken cancellationToken = default)
    {
        if (kontoId == Guid.Empty || ortId == Guid.Empty)
        {
            return new GruppeAnlegenErgebnis(null, GruppeFehler.Eingabe);
        }

        if (!GruppenRegeln.IstNameGueltig(name))
        {
            return new GruppeAnlegenErgebnis(null, GruppeFehler.Eingabe);
        }

        if (!GruppenRegeln.IstSichtbarkeit(sichtbarkeit))
        {
            return new GruppeAnlegenErgebnis(null, GruppeFehler.Eingabe);
        }

        Guid gruppeId;
        try
        {
            gruppeId = await _gruppen.AnlegenAsync(new GruppeEintrag
            {
                Name = name!,
                Sichtbarkeit = sichtbarkeit!,
                ErstellerKontoId = kontoId,
                OrtId = ortId,
                AngelegtAm = DateTimeOffset.UtcNow
            });
        }
        catch (GruppeKonfliktException)
        {
            return new GruppeAnlegenErgebnis(null, GruppeFehler.Konflikt);
        }

        await RwiMitgliedVonAsync(gruppeId, kontoId, cancellationToken);
        return new GruppeAnlegenErgebnis(gruppeId, GruppeFehler.Keiner);
    }

    public async Task<GruppeBeitrittErgebnis> BeitretenAsync(
        Guid gruppeId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        var gruppe = await _gruppen.LesenAsync(gruppeId);
        if (gruppe is null)
        {
            return new GruppeBeitrittErgebnis(false, GruppeFehler.NichtGefunden);
        }

        if (gruppe.Sichtbarkeit == GruppenRegeln.SichtbarkeitPrivat)
        {
            return new GruppeBeitrittErgebnis(false, GruppeFehler.Privat);
        }

        var neu = await _gruppen.MitgliedAnlegenAsync(
            gruppeId, kontoId, GruppenRegeln.RolleMitglied, DateTimeOffset.UtcNow);
        if (neu)
        {
            await RwiMitgliedVonAsync(gruppeId, kontoId, cancellationToken);
        }

        return new GruppeBeitrittErgebnis(neu, GruppeFehler.Keiner);
    }

    public async Task<GruppeFehler> VerlassenAsync(
        Guid gruppeId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        var gruppe = await _gruppen.LesenAsync(gruppeId);
        if (gruppe is null)
        {
            return GruppeFehler.NichtGefunden;
        }

        var rolle = await _gruppen.RolleAsync(gruppeId, kontoId);
        if (rolle is null)
        {
            return GruppeFehler.NichtMitglied;
        }

        if (rolle == GruppenRegeln.RolleErsteller)
        {
            return GruppeFehler.ErstellerKannNichtAustreten;
        }

        await _gruppen.MitgliedEntfernenAsync(gruppeId, kontoId);
        await RwiMitgliedVonAustrittAsync(gruppeId, kontoId, cancellationToken);
        return GruppeFehler.Keiner;
    }

    public async Task<GruppeBeitrittErgebnis> AufnehmenAsync(
        Guid gruppeId,
        Guid kontoId,
        Guid durchKontoId,
        CancellationToken cancellationToken = default)
    {
        var gruppe = await _gruppen.LesenAsync(gruppeId);
        if (gruppe is null)
        {
            return new GruppeBeitrittErgebnis(false, GruppeFehler.NichtGefunden);
        }

        if (!await DarfVerwaltenAsync(gruppeId, durchKontoId))
        {
            return new GruppeBeitrittErgebnis(false, GruppeFehler.NichtErlaubt);
        }

        var neu = await _gruppen.MitgliedAnlegenAsync(
            gruppeId, kontoId, GruppenRegeln.RolleMitglied, DateTimeOffset.UtcNow);
        if (neu)
        {
            await RwiMitgliedVonAsync(gruppeId, kontoId, cancellationToken);
        }

        return new GruppeBeitrittErgebnis(neu, GruppeFehler.Keiner);
    }

    public async Task<GruppeFehler> EntfernenAsync(
        Guid gruppeId,
        Guid kontoId,
        Guid durchKontoId,
        CancellationToken cancellationToken = default)
    {
        var gruppe = await _gruppen.LesenAsync(gruppeId);
        if (gruppe is null)
        {
            return GruppeFehler.NichtGefunden;
        }

        if (!await DarfVerwaltenAsync(gruppeId, durchKontoId))
        {
            return GruppeFehler.NichtErlaubt;
        }

        var rolle = await _gruppen.RolleAsync(gruppeId, kontoId);
        if (rolle is null)
        {
            return GruppeFehler.NichtMitglied;
        }

        if (rolle == GruppenRegeln.RolleErsteller)
        {
            return GruppeFehler.ErstellerKannNichtAustreten;
        }

        await _gruppen.MitgliedEntfernenAsync(gruppeId, kontoId);
        await RwiMitgliedVonAustrittAsync(gruppeId, kontoId, cancellationToken);
        return GruppeFehler.Keiner;
    }

    private async Task<bool> DarfVerwaltenAsync(Guid gruppeId, Guid kontoId)
    {
        var rolle = await _gruppen.RolleAsync(gruppeId, kontoId);
        return rolle is GruppenRegeln.RolleErsteller or GruppenRegeln.RolleModerator;
    }

    private async Task RwiMitgliedVonAsync(Guid gruppeId, Guid kontoId, CancellationToken cancellationToken)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenMitgliedVonAsync(gruppeId, kontoId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich; die Nachhol-Liste holt das Verhältnis nach.
        }
    }

    private async Task RwiMitgliedVonAustrittAsync(Guid gruppeId, Guid kontoId, CancellationToken cancellationToken)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            await _verhaeltnisse.EinreihenMitgliedVonAustrittAsync(gruppeId, kontoId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // RWI-Ausfall ist unschädlich.
        }
    }
}
