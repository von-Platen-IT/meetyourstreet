using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Fachliche Ablaeufe aus datastructure.md Teil 2 § 20 (Registrierung, Anmeldung,
/// E-Mail-Bestaetigung, Passwort-Reset, Wohnortwechsel, Sperre, Loeschung, Abmelden).
/// Nutzt die Repositories und die Versandnaht des Kerns (KONTO-04).
/// </summary>
public sealed class KontoAblaeufe : IKontoAblaeufe
{
    private static readonly TimeSpan EmailBestaetigungGueltigkeit = TimeSpan.FromHours(24);
    private static readonly TimeSpan PasswortResetGueltigkeit = TimeSpan.FromHours(1);
    private static readonly TimeSpan OrtsbestaetigungGueltigkeit = TimeSpan.FromDays(30);
    private static readonly TimeSpan SitzungGueltigkeit = TimeSpan.FromDays(30);

    private readonly KontoRepository _konten;
    private readonly SitzungRepository _sitzungen;
    private readonly BestaetigungRepository _bestaetigungen;
    private readonly OrtRepository? _orte;
    private readonly IVersandNaht _versand;

    public KontoAblaeufe(
        KontoRepository konten,
        SitzungRepository sitzungen,
        BestaetigungRepository bestaetigungen,
        IVersandNaht versand,
        OrtRepository? orte = null)
    {
        _konten = konten;
        _sitzungen = sitzungen;
        _bestaetigungen = bestaetigungen;
        _versand = versand;
        _orte = orte;
    }

    /// <summary>
    /// Liest das eigene Konto samt Ortsname (E-MYS-56). Ein fehlender Ort ergibt
    /// ort = null und ort_id = null, ohne abzubrechen. Kein Schreibweg, kein RWI.
    /// </summary>
    public async Task<KontoLesenErgebnis?> KontoLesenAsync(
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        var konto = await _konten.LadenAsync(kontoId);
        if (konto is null)
        {
            return null;
        }

        Guid? ortId = konto.OrtId;
        string? ortName = null;
        if (ortId is Guid id && id != Guid.Empty)
        {
            var ort = _orte is null ? null : await _orte.LesenAsync(id);
            if (ort is null)
            {
                ortId = null;
            }
            else
            {
                ortName = ort.Name;
            }
        }
        else
        {
            ortId = null;
        }

        var offeneOrtsbestaetigung = await _bestaetigungen.OffeneFuerKontoUndZweckAsync(
            kontoId, KontoRegeln.ZweckOrtszugehoerigkeit, DateTimeOffset.UtcNow, cancellationToken);

        return new KontoLesenErgebnis(
            konto.KontoId,
            konto.Anzeigename,
            ortId,
            ortName,
            konto.OrtszugehoerigkeitStatus,
            konto.Zustand,
            offeneOrtsbestaetigung?.BestaetigungId);
    }

    public async Task<RegistrierungErgebnis> RegistrierungAbschliessenAsync(
        RegistrierungAuftrag auftrag,
        CancellationToken cancellationToken = default)
    {
        if (!KontoRegeln.DarfAbschliessen(auftrag.OrtId))
        {
            throw new InvalidOperationException("Ohne Ortswahl kein Abschluss (M02).");
        }

        if (!KontoRegeln.IstPasswortGueltig(auftrag.Passwort))
        {
            throw new ArgumentException(
                $"Passwort braucht mindestens {KontoRegeln.PasswortMindestlaenge} Zeichen (KONTO-03).",
                nameof(auftrag));
        }

        if (string.IsNullOrWhiteSpace(auftrag.Email))
        {
            throw new ArgumentException("E-Mail fehlt.", nameof(auftrag));
        }

        if (string.IsNullOrWhiteSpace(auftrag.Anzeigename))
        {
            throw new ArgumentException("Anzeigename fehlt.", nameof(auftrag));
        }

        var jetzt = DateTimeOffset.UtcNow;
        var konto = new KontoEintrag
        {
            Betriebsart = KontoRegeln.BetriebsartEigenstaendig,
            Email = auftrag.Email,
            Anzeigename = auftrag.Anzeigename,
            PasswortHash = PasswortHasher.Hashe(auftrag.Passwort),
            SicherheitsStempel = TokenHasher.ErzeugeToken(),
            OrtId = auftrag.OrtId,
            OrtszugehoerigkeitStatus = KontoRegeln.OrtszugehoerigkeitUnbestaetigt,
            Zustand = KontoRegeln.ZustandAktiv,
            ErstelltAm = jetzt
        };

        var kontoId = await _konten.AnlegenAsync(konto);

        var token = TokenHasher.ErzeugeToken();
        var bestaetigung = await _bestaetigungen.AnlegenAsync(
            kontoId,
            null,
            KontoRegeln.ZweckEmailBestaetigung,
            KontoRegeln.WegEmail,
            token,
            null,
            jetzt.Add(EmailBestaetigungGueltigkeit),
            erstelltAm: jetzt);

        // Die Ortswahl im Formular ist die Erklaerung; der Knopf bestaetigt sie nur (E-MYS-131).
        await _bestaetigungen.AnlegenAsync(
            kontoId,
            auftrag.OrtId,
            KontoRegeln.ZweckOrtszugehoerigkeit,
            null,
            null,
            null,
            jetzt.Add(OrtsbestaetigungGueltigkeit),
            erstelltAm: jetzt);

        await _versand.SendeAsync(
            new VersandAuftrag(KontoRegeln.ZweckEmailBestaetigung, konto.Email, token),
            cancellationToken);

        return new RegistrierungErgebnis(kontoId, bestaetigung.BestaetigungId);
    }

    public async Task<AnmeldungErgebnis?> AnmeldenAsync(
        AnmeldungAuftrag auftrag,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(auftrag.Email) || string.IsNullOrEmpty(auftrag.Passwort))
        {
            return null;
        }

        var konto = await _konten.LadenNachEmailAsync(auftrag.Email);
        if (konto is null)
        {
            return null;
        }

        if (!KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            return null;
        }

        if (!PasswortHasher.Pruefe(konto.PasswortHash, auftrag.Passwort))
        {
            return null;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var gueltigBis = auftrag.GueltigBis ?? jetzt.Add(SitzungGueltigkeit);
        var schluessel = TokenHasher.ErzeugeToken();
        var geraet = GeraeteKennung.Bilde(auftrag.GeraeteKennungRoh);

        var sitzung = await _sitzungen.AnlegenAsync(konto.KontoId, schluessel, geraet, gueltigBis, jetzt);
        await _konten.SetzeZuletztAngemeldetAsync(konto.KontoId, jetzt);

        return new AnmeldungErgebnis(konto.KontoId, sitzung.SitzungId, schluessel, gueltigBis);
    }

    public async Task<bool> EmailBestaetigenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var bestaetigung = await _bestaetigungen.VerbrauchenAsync(
            token, KontoRegeln.ZweckEmailBestaetigung, jetzt);
        if (bestaetigung is null)
        {
            return false;
        }

        await _konten.SetzeEmailBestaetigtAsync(bestaetigung.KontoId, jetzt);
        return true;
    }

    public async Task<Guid> PasswortResetAnfordernAsync(Guid kontoId, CancellationToken cancellationToken = default)
    {
        var konto = await _konten.LadenAsync(kontoId)
            ?? throw new InvalidOperationException("Konto nicht gefunden.");

        if (!KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            throw new InvalidOperationException("Konto ist nicht aktiv.");
        }

        var jetzt = DateTimeOffset.UtcNow;
        var token = TokenHasher.ErzeugeToken();
        var bestaetigung = await _bestaetigungen.AnlegenAsync(
            kontoId,
            null,
            KontoRegeln.ZweckPasswortReset,
            KontoRegeln.WegEmail,
            token,
            null,
            jetzt.Add(PasswortResetGueltigkeit),
            erstelltAm: jetzt);

        await _versand.SendeAsync(
            new VersandAuftrag(KontoRegeln.ZweckPasswortReset, konto.Email, token),
            cancellationToken);

        return bestaetigung.BestaetigungId;
    }

    public async Task<bool> PasswortResetAbschliessenAsync(
        string token,
        string neuesPasswort,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        if (!KontoRegeln.IstPasswortGueltig(neuesPasswort))
        {
            throw new ArgumentException(
                $"Passwort braucht mindestens {KontoRegeln.PasswortMindestlaenge} Zeichen (KONTO-03).",
                nameof(neuesPasswort));
        }

        var jetzt = DateTimeOffset.UtcNow;
        var bestaetigung = await _bestaetigungen.VerbrauchenAsync(
            token, KontoRegeln.ZweckPasswortReset, jetzt);
        if (bestaetigung is null)
        {
            return false;
        }

        var konto = await _konten.LadenAsync(bestaetigung.KontoId);
        if (konto is null || !KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            return false;
        }

        await _konten.AktualisierePasswortAsync(
            konto.KontoId,
            PasswortHasher.Hashe(neuesPasswort),
            TokenHasher.ErzeugeToken(),
            jetzt);
        await _sitzungen.AlleWiderrufenAsync(konto.KontoId, KontoRegeln.WiderrufPasswortReset, jetzt);
        return true;
    }

    public async Task<WohnortwechselErgebnis> WohnortWechselnAsync(
        WohnortwechselAuftrag auftrag,
        CancellationToken cancellationToken = default)
    {
        if (auftrag.NeueOrtId == Guid.Empty)
        {
            throw new ArgumentException("Neue ort_id fehlt.", nameof(auftrag));
        }

        if (!KontoRegeln.IstWeg(auftrag.Weg))
        {
            throw new ArgumentException("Unbekannter Bestaetigungsweg.", nameof(auftrag));
        }

        var konto = await _konten.LadenAsync(auftrag.KontoId)
            ?? throw new InvalidOperationException("Konto nicht gefunden.");

        if (!KontoRegeln.DarfAnmelden(konto.Zustand))
        {
            throw new InvalidOperationException("Konto ist nicht aktiv.");
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _konten.AktualisiereOrtAsync(
            auftrag.KontoId, auftrag.NeueOrtId, KontoRegeln.OrtszugehoerigkeitUnbestaetigt);

        // AnlegenAsync macht alte offene Bestaetigungen fuer ortszugehoerigkeit ungueltig.
        var bestaetigung = await _bestaetigungen.AnlegenAsync(
            auftrag.KontoId,
            auftrag.NeueOrtId,
            KontoRegeln.ZweckOrtszugehoerigkeit,
            auftrag.Weg,
            null,
            null,
            jetzt.Add(OrtsbestaetigungGueltigkeit),
            erstelltAm: jetzt);

        return new WohnortwechselErgebnis(auftrag.KontoId, bestaetigung.BestaetigungId);
    }

    public async Task<bool> OrtszugehoerigkeitBestaetigenAsync(
        Guid bestaetigungId,
        Guid ortId,
        CancellationToken cancellationToken = default)
    {
        var bestaetigung = await _bestaetigungen.LadenAsync(bestaetigungId);
        if (bestaetigung is null
            || bestaetigung.Zweck != KontoRegeln.ZweckOrtszugehoerigkeit
            || bestaetigung.OrtId != ortId)
        {
            return false;
        }

        var konto = await _konten.LadenAsync(bestaetigung.KontoId);
        if (konto is null || konto.OrtId != ortId)
        {
            return false;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var verbraucht = await _bestaetigungen.VerbrauchenFuerOrtAsync(bestaetigungId, ortId, jetzt);
        if (verbraucht is null)
        {
            return false;
        }

        await _konten.AktualisiereOrtAsync(konto.KontoId, ortId, KontoRegeln.OrtszugehoerigkeitBestaetigt);
        return true;
    }

    public async Task SperrenAsync(Guid kontoId, string sperrgrund, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sperrgrund))
        {
            throw new ArgumentException("Sperrgrund fehlt.", nameof(sperrgrund));
        }

        var konto = await _konten.LadenAsync(kontoId)
            ?? throw new InvalidOperationException("Konto nicht gefunden.");

        if (konto.Zustand == KontoRegeln.ZustandGeloescht)
        {
            throw new InvalidOperationException("Geloeschtes Konto kann nicht gesperrt werden.");
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _konten.SperrenAsync(kontoId, sperrgrund, jetzt);
        await _sitzungen.AlleWiderrufenAsync(kontoId, KontoRegeln.WiderrufSperre, jetzt);
    }

    public async Task<bool> LoeschenAsync(Guid kontoId, CancellationToken cancellationToken = default)
    {
        return await _konten.LoeschenAsync(kontoId, DateTimeOffset.UtcNow);
    }

    public async Task<bool> AbmeldenAsync(Guid sitzungId, CancellationToken cancellationToken = default)
    {
        return await _sitzungen.WiderrufenAsync(sitzungId, KontoRegeln.WiderrufAbgemeldet);
    }

    public async Task<int> AlleAbmeldenAsync(Guid kontoId, CancellationToken cancellationToken = default)
    {
        return await _sitzungen.AlleWiderrufenAsync(kontoId, KontoRegeln.WiderrufAbgemeldet);
    }
}
