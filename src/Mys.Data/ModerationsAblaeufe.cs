using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public enum ModerationsAblaufStatus
{
    Erfolg,
    Abgewiesen,
    NichtGefunden,
    Konflikt
}

/// <summary>Meldung, wie sie ein aktiver Moderator sehen darf (M26, E-MYS-25).</summary>
public sealed record MeldungSicht(
    Guid MeldungId,
    Guid MelderKontoId,
    string ZielArt,
    Guid ZielId,
    string Grund,
    string Zustand,
    DateTimeOffset ErstelltAm,
    DateTimeOffset? BearbeitetAm,
    string? Entscheidung,
    Guid? EntschiedenVonKontoId,
    DateTimeOffset? EntschiedenAm);

public sealed record MeldeSichtErgebnis(
    ModerationsAblaufStatus Status,
    MeldungSicht? Meldung = null);

public sealed record ModerationsEntscheidungErgebnis(
    ModerationsAblaufStatus Status,
    Guid? EntscheidungId = null,
    Guid? MeldungId = null);

/// <summary>
/// Moderation nach M26 (datastructure.md Teil 4 § 43; E-MYS-25).
/// Recht ist die aktive Rolle moderator ueber rolle/konto_rolle (gueltig_bis IS NULL).
/// Kein Endpunkt, kein SignalR, kein RWI-Aufruf; keine Ausblende-Wirkung auf Inhalte.
/// </summary>
public sealed class ModerationsAblaeufe
{
    private readonly MeldungRepository _meldungen;
    private readonly ModerationsRepository _entscheidungen;
    private readonly RolleRepository _rollen;
    private readonly KontoAblaeufe _konten;

    public ModerationsAblaeufe(
        MeldungRepository meldungen,
        ModerationsRepository entscheidungen,
        RolleRepository rollen,
        KontoAblaeufe konten)
    {
        _meldungen = meldungen;
        _entscheidungen = entscheidungen;
        _rollen = rollen;
        _konten = konten;
    }

    private async Task<bool> IstModeratorAsync(Guid kontoId)
    {
        if (kontoId == Guid.Empty)
        {
            return false;
        }

        var rollen = await _rollen.RollenJeKontoAsync(kontoId);
        return rollen.Any(r => ModerationsRegeln.IstModeratorRolle(r.Name));
    }

    /// <summary>
    /// Liefert einem aktiven Moderator die Meldung (Grund, meldende Person, Ziel, Zustand, Zeiten).
    /// Nicht-Berechtigte werden abgewiesen; den Inhalt loest erst das Endpunkt-Paket auf.
    /// </summary>
    public async Task<MeldeSichtErgebnis> SeenAsync(Guid meldungId, Guid moderatorKontoId)
    {
        if (!await IstModeratorAsync(moderatorKontoId))
        {
            return new MeldeSichtErgebnis(ModerationsAblaufStatus.Abgewiesen);
        }

        var meldung = await _meldungen.LesenAsync(meldungId);
        if (meldung is null)
        {
            return new MeldeSichtErgebnis(ModerationsAblaufStatus.NichtGefunden);
        }

        return new MeldeSichtErgebnis(ModerationsAblaufStatus.Erfolg, new MeldungSicht(
            meldung.MeldungId,
            meldung.MelderKontoId,
            meldung.ZielArt,
            meldung.ZielId,
            meldung.Grund,
            meldung.Zustand,
            meldung.ErstelltAm,
            meldung.BearbeitetAm,
            meldung.Entscheidung,
            meldung.EntschiedenVonKontoId,
            meldung.EntschiedenAm));
    }

    /// <summary>
    /// Entscheidet eine Meldung: schreibt genau eine moderationsentscheidung-Zeile und setzt die
    /// Meldung ueber MeldungAblaeufe auf entschieden. Bei sperren wird das betroffene Konto ueber
    /// KontoAblaeufe.SperrenAsync gesperrt (Sitzungen widerrufen). Ein zweiter Entscheid ist abgewiesen.
    /// </summary>
    public async Task<ModerationsEntscheidungErgebnis> EntscheidenAsync(
        Guid meldungId,
        Guid moderatorKontoId,
        string entscheidung,
        string begruendung,
        DateTimeOffset? jetzt = null)
    {
        if (!ModerationsRegeln.IstEntscheidung(entscheidung) || string.IsNullOrWhiteSpace(begruendung))
        {
            return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.Abgewiesen, MeldungId: meldungId);
        }

        if (!await IstModeratorAsync(moderatorKontoId))
        {
            return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.Abgewiesen, MeldungId: meldungId);
        }

        var meldung = await _meldungen.LesenAsync(meldungId);
        if (meldung is null)
        {
            return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.NichtGefunden, MeldungId: meldungId);
        }

        if (!MeldeRegeln.IstMeldungUebergangErlaubt(meldung.Zustand, MeldeRegeln.MeldungEntschieden))
        {
            return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.Abgewiesen, MeldungId: meldungId);
        }

        Guid? betroffenesKontoId = null;
        if (entscheidung == ModerationsRegeln.EntscheidungSperren)
        {
            betroffenesKontoId = await BetroffenesKontoAsync(meldung);
            if (betroffenesKontoId is null || !await KontoKannGesperrtWerdenAsync(betroffenesKontoId.Value))
            {
                return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.Abgewiesen, MeldungId: meldungId);
            }
        }

        var zeitpunkt = jetzt ?? DateTimeOffset.UtcNow;
        var meldungAblaeufe = new MeldungAblaeufe(_meldungen);
        var entschieden = await meldungAblaeufe.EntscheidenAsync(
            meldungId, moderatorKontoId, entscheidung, zeitpunkt);
        if (entschieden.Status != MeldungAblaufStatus.Erfolg)
        {
            return new ModerationsEntscheidungErgebnis(ModerationsAblaufStatus.Abgewiesen, MeldungId: meldungId);
        }

        var entscheidungId = await _entscheidungen.AnlegenAsync(new ModerationsentscheidungEintrag
        {
            MeldungId = meldungId,
            ModeratorKontoId = moderatorKontoId,
            Entscheidung = entscheidung,
            Begruendung = begruendung,
            ErstelltAm = zeitpunkt
        });

        if (entscheidung == ModerationsRegeln.EntscheidungSperren && betroffenesKontoId is not null)
        {
            await _konten.SperrenAsync(betroffenesKontoId.Value, begruendung);
        }

        return new ModerationsEntscheidungErgebnis(
            ModerationsAblaufStatus.Erfolg, entscheidungId, meldungId);
    }

    /// <summary>Loest das betroffene Konto je Ziel-Art auf; Gruppe ist hier nicht aufloesbar.</summary>
    private async Task<Guid?> BetroffenesKontoAsync(MeldungEintrag meldung)
    {
        using var connection = _meldungen.Db.Oeffne();
        return meldung.ZielArt switch
        {
            MeldeRegeln.ZielArtBeitrag => await connection.ExecuteScalarAsync<Guid?>(
                "SELECT verfasser_konto_id FROM beitrag WHERE beitrag_id = @Id;",
                new { Id = meldung.ZielId }),
            MeldeRegeln.ZielArtNachricht => await connection.ExecuteScalarAsync<Guid?>(
                "SELECT absender_konto_id FROM nachricht WHERE nachricht_id = @Id;",
                new { Id = meldung.ZielId }),
            MeldeRegeln.ZielArtKontaktanfrage => await connection.ExecuteScalarAsync<Guid?>(
                "SELECT von_konto_id FROM kontaktanfrage WHERE kontaktanfrage_id = @Id;",
                new { Id = meldung.ZielId }),
            _ => null
        };
    }

    private async Task<bool> KontoKannGesperrtWerdenAsync(Guid kontoId)
    {
        using var connection = _meldungen.Db.Oeffne();
        var zustand = await connection.ExecuteScalarAsync<string?>(
            "SELECT zustand FROM konto WHERE konto_id = @Id;",
            new { Id = kontoId });
        return zustand is not null && zustand != KontoRegeln.ZustandGeloescht;
    }
}
