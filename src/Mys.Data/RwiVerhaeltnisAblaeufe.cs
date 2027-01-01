using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Schreibt Kommentarverhältnisse und die Verhältnisse der Treffpunkte (<c>verfasser</c>,
/// <c>standort_von</c>, <c>thema</c>) in den RWI und holt sie bei Ausfall nach (MYS-12-06A,
/// MYS-13-02A, datastructure.md § 52 und § 59.5). Kein Fehler wird nach außen geworfen; die
/// Veröffentlichung darf nicht scheitern.
/// </summary>
public sealed class RwiVerhaeltnisAblaeufe
{
    private readonly RwiNachholRepository _nachhol;
    private readonly IRwiVerhaeltnisse? _verhaeltnisse;
    private readonly RwiKnotenNachholRepository? _knotenNachhol;

    public RwiVerhaeltnisAblaeufe(
        RwiNachholRepository nachhol,
        IRwiVerhaeltnisse? verhaeltnisse,
        RwiKnotenNachholRepository? knotenNachhol = null)
    {
        _nachhol = nachhol;
        _verhaeltnisse = verhaeltnisse;
        _knotenNachhol = knotenNachhol;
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
    /// Reiht die Knoten und Verhältnisse eines veröffentlichten Beitrags ein (MYS-13-02A):
    /// zuerst die Knoten (Konto und Ort <c>geschlossen</c>, je Hashtag ein Thema <c>oeffentlich</c>),
    /// dann die Verhältnisse <c>verfasser</c>, <c>standort_von</c> und je Hashtag <c>thema</c>.
    /// Fehlt die RWI-Kennung (nicht indexiert) oder der Verfasser, wird nichts eingereiht.
    /// </summary>
    public async Task EinreihenBeitragAsync(
        BeitragEintrag beitrag,
        IReadOnlyList<string> hashtags,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (!Guid.TryParse(beitrag.RwiKennung, out var beitragKennung)
            || beitrag.VerfasserKontoId is not Guid kontoId
            || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;

        // Zuerst die Knoten, damit ein später angelegtes Verhältnis seinen Knoten vorfindet.
        await _knotenNachhol.EintragenAsync(new RwiKnotenNachholEintrag
        {
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Quelle = "mys",
            Schluessel = "konto:" + kontoId.ToString("D"),
            Sichtbarkeit = "geschlossen",
            AngelegtAm = jetzt
        });
        await _knotenNachhol.EintragenAsync(new RwiKnotenNachholEintrag
        {
            KnotenGuid = KnotenKennung.Ort(beitrag.OrtId),
            Quelle = "mys",
            Schluessel = "ort:" + beitrag.OrtId.ToString("D"),
            Sichtbarkeit = "geschlossen",
            AngelegtAm = jetzt
        });
        foreach (var tag in hashtags)
        {
            await _knotenNachhol.EintragenAsync(new RwiKnotenNachholEintrag
            {
                KnotenGuid = KnotenKennung.Thema(tag),
                Quelle = "mys",
                Schluessel = "thema:" + tag,
                Sichtbarkeit = "oeffentlich",
                AngelegtAm = jetzt
            });
        }

        // Dann die Verhältnisse: Verfasser, Standort, je Hashtag Thema.
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.Verfasser(beitrag.BeitragId),
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Rolle = "verfasser",
            VerhaeltnisArt = "graph",
            Bezug = "verfasser",
            Bezeichnung = "Verfasser",
            TraegerGuid = beitragKennung,
            AngelegtAm = jetzt
        });
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.Standort(beitrag.BeitragId),
            KnotenGuid = KnotenKennung.Ort(beitrag.OrtId),
            Rolle = "standort",
            VerhaeltnisArt = "graph",
            Bezug = "standort_von",
            Bezeichnung = "Standort",
            TraegerGuid = beitragKennung,
            AngelegtAm = jetzt
        });
        foreach (var tag in hashtags)
        {
            await _nachhol.EintragenAsync(new RwiNachholEintrag
            {
                Richtung = "an",
                VerhaeltnisGuid = VerhaeltnisKennung.Thema(tag),
                KnotenGuid = beitragKennung,
                Rolle = "beitrag",
                VerhaeltnisArt = "graph",
                Bezug = "thema",
                Bezeichnung = "Thema",
                TraegerGuid = KnotenKennung.Thema(tag),
                AngelegtAm = jetzt
            });
        }

        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das Austragen der Verhältnisse eines widerrufenen/gelöschten Beitrags ein
    /// (MYS-13-02A): je Verhältnis eine <c>ab</c>-Zeile. Knoten bleiben stehen — die Kennung
    /// ist der stabile Bezug.
    /// </summary>
    public async Task EinreihenBeitragWiderrufAsync(
        BeitragEintrag beitrag,
        IReadOnlyList<string> hashtags,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (!Guid.TryParse(beitrag.RwiKennung, out var beitragKennung)
            || beitrag.VerfasserKontoId is not Guid kontoId
            || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;

        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.Verfasser(beitrag.BeitragId),
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Rolle = "verfasser",
            VerhaeltnisArt = "graph",
            Bezug = "verfasser",
            Bezeichnung = "Verfasser",
            AngelegtAm = jetzt
        });
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.Standort(beitrag.BeitragId),
            KnotenGuid = KnotenKennung.Ort(beitrag.OrtId),
            Rolle = "standort",
            VerhaeltnisArt = "graph",
            Bezug = "standort_von",
            Bezeichnung = "Standort",
            AngelegtAm = jetzt
        });
        foreach (var tag in hashtags)
        {
            await _nachhol.EintragenAsync(new RwiNachholEintrag
            {
                Richtung = "ab",
                VerhaeltnisGuid = VerhaeltnisKennung.Thema(tag),
                KnotenGuid = beitragKennung,
                Rolle = "beitrag",
                VerhaeltnisArt = "graph",
                Bezug = "thema",
                Bezeichnung = "Thema",
                AngelegtAm = jetzt
            });
        }

        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht die Mitgliedschaft eines Kontos in einer Gruppe als geschlossenes RWI-Verhältnis
    /// <c>mitglied_von</c> ein (MYS-13-06, Art 15, E-MYS-178): Träger = Konto-Knoten, Mitglied =
    /// Gruppen-Knoten <c>mys|gruppe:ID</c> (geschlossen), Rolle <c>mitglied</c>. Keine Inhalte.
    /// </summary>
    public async Task EinreihenMitgliedVonAsync(
        Guid gruppeId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gruppeId == Guid.Empty || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _knotenNachhol.EintragenAsync(new RwiKnotenNachholEintrag
        {
            KnotenGuid = KnotenKennung.Gruppe(gruppeId),
            Quelle = "mys",
            Schluessel = "gruppe:" + gruppeId.ToString("D"),
            Sichtbarkeit = "geschlossen",
            AngelegtAm = jetzt
        });
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.MitgliedVon(gruppeId),
            KnotenGuid = KnotenKennung.Gruppe(gruppeId),
            Rolle = "mitglied",
            VerhaeltnisArt = "graph",
            Bezug = "mitglied_von",
            Bezeichnung = "Mitglied von",
            TraegerGuid = KnotenKennung.Konto(kontoId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das Austragen einer Gruppenmitgliedschaft ein (MYS-13-06): eine <c>ab</c>-Zeile,
    /// Knoten bleiben stehen.
    /// </summary>
    public async Task EinreihenMitgliedVonAustrittAsync(
        Guid gruppeId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gruppeId == Guid.Empty || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.MitgliedVon(gruppeId),
            KnotenGuid = KnotenKennung.Gruppe(gruppeId),
            Rolle = "mitglied",
            VerhaeltnisArt = "graph",
            Bezug = "mitglied_von",
            Bezeichnung = "Mitglied von",
            TraegerGuid = KnotenKennung.Konto(kontoId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das symmetrische Kontaktverhältnis <c>kontakt</c> (Art 22, MYS-13-07, E-MYS-195)
    /// ein: Träger = Konto der kleineren Kennung, Mitglieder = beide Konten. Schlüssel sortiert.
    /// </summary>
    public async Task EinreihenKontaktAsync(
        Guid kontoA,
        Guid kontoB,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (kontoA == Guid.Empty || kontoB == Guid.Empty || kontoA == kontoB)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var (klein, gross) = Sortiert(kontoA, kontoB);
        await KontoKnotenSichernAsync(klein, jetzt);
        await KontoKnotenSichernAsync(gross, jetzt);

        var verhaeltnisGuid = VerhaeltnisKennung.Kontakt(kontoA, kontoB);
        var traeger = KnotenKennung.Konto(klein);
        foreach (var konto in new[] { klein, gross })
        {
            await _nachhol.EintragenAsync(new RwiNachholEintrag
            {
                Richtung = "an",
                VerhaeltnisGuid = verhaeltnisGuid,
                KnotenGuid = KnotenKennung.Konto(konto),
                Rolle = "kontakt",
                VerhaeltnisArt = "graph",
                Bezug = "kontakt",
                Bezeichnung = "Kontakt",
                TraegerGuid = traeger,
                AngelegtAm = jetzt
            });
        }

        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Reiht das Austragen des Kontaktverhältnisses ein (beide Konten).</summary>
    public async Task EinreihenKontaktWiderrufAsync(
        Guid kontoA,
        Guid kontoB,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (kontoA == Guid.Empty || kontoB == Guid.Empty || kontoA == kontoB)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        var (klein, gross) = Sortiert(kontoA, kontoB);
        var verhaeltnisGuid = VerhaeltnisKennung.Kontakt(kontoA, kontoB);
        var traeger = KnotenKennung.Konto(klein);
        foreach (var konto in new[] { klein, gross })
        {
            await _nachhol.EintragenAsync(new RwiNachholEintrag
            {
                Richtung = "ab",
                VerhaeltnisGuid = verhaeltnisGuid,
                KnotenGuid = KnotenKennung.Konto(konto),
                Rolle = "kontakt",
                VerhaeltnisArt = "graph",
                Bezug = "kontakt",
                Bezeichnung = "Kontakt",
                TraegerGuid = traeger,
                AngelegtAm = jetzt
            });
        }

        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das Blockiert-Verhältnis <c>blockiert</c> (Art 23, MYS-13-07) ein:
    /// Träger = sperrendes Konto, Mitglied = gesperrtes Konto.
    /// </summary>
    public async Task EinreihenBlockiertAsync(
        Guid sperrerKontoId,
        Guid gesperrtesKontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (sperrerKontoId == Guid.Empty || gesperrtesKontoId == Guid.Empty || sperrerKontoId == gesperrtesKontoId)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await KontoKnotenSichernAsync(sperrerKontoId, jetzt);
        await KontoKnotenSichernAsync(gesperrtesKontoId, jetzt);
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.Blockiert(sperrerKontoId, gesperrtesKontoId),
            KnotenGuid = KnotenKennung.Konto(gesperrtesKontoId),
            Rolle = "blockiert",
            VerhaeltnisArt = "graph",
            Bezug = "blockiert",
            Bezeichnung = "Blockiert",
            TraegerGuid = KnotenKennung.Konto(sperrerKontoId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Reiht das Austragen des Blockiert-Verhältnisses ein.</summary>
    public async Task EinreihenBlockiertWiderrufAsync(
        Guid sperrerKontoId,
        Guid gesperrtesKontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (sperrerKontoId == Guid.Empty || gesperrtesKontoId == Guid.Empty || sperrerKontoId == gesperrtesKontoId)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.Blockiert(sperrerKontoId, gesperrtesKontoId),
            KnotenGuid = KnotenKennung.Konto(gesperrtesKontoId),
            Rolle = "blockiert",
            VerhaeltnisArt = "graph",
            Bezug = "blockiert",
            Bezeichnung = "Blockiert",
            TraegerGuid = KnotenKennung.Konto(sperrerKontoId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das Gesprächsteilnehmer-Verhältnis <c>chat_teilnehmer</c> (Art 17, MYS-13-07) ein:
    /// Träger = Gesprächsknoten <c>mys|gespraech:ID</c>, Mitglied = Konto-Knoten.
    /// </summary>
    public async Task EinreihenChatTeilnehmerAsync(
        Guid gespraechId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gespraechId == Guid.Empty || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await GespraechKnotenSichernAsync(gespraechId, jetzt);
        await KontoKnotenSichernAsync(kontoId, jetzt);
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.ChatTeilnehmer(gespraechId),
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Rolle = "teilnehmer",
            VerhaeltnisArt = "graph",
            Bezug = "chat_teilnehmer",
            Bezeichnung = "Gesprächsteilnehmer",
            TraegerGuid = KnotenKennung.Gespraech(gespraechId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Reiht das Austragen eines Gesprächsteilnehmers ein.</summary>
    public async Task EinreihenChatTeilnehmerWiderrufAsync(
        Guid gespraechId,
        Guid kontoId,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gespraechId == Guid.Empty || kontoId == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.ChatTeilnehmer(gespraechId),
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Rolle = "teilnehmer",
            VerhaeltnisArt = "graph",
            Bezug = "chat_teilnehmer",
            Bezeichnung = "Gesprächsteilnehmer",
            TraegerGuid = KnotenKennung.Gespraech(gespraechId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reiht das Verhältnis <c>chat_zu</c> (Art 19, MYS-13-07) ein: Träger = Gesprächsknoten,
    /// Mitglied = öffentlicher Beitragsknoten (RWI-Kennung des Beitrags). Ohne Bezug kein Verhältnis.
    /// </summary>
    public async Task EinreihenChatZuAsync(
        Guid gespraechId,
        Guid beitragRwiKennung,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gespraechId == Guid.Empty || beitragRwiKennung == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await GespraechKnotenSichernAsync(gespraechId, jetzt);
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "an",
            VerhaeltnisGuid = VerhaeltnisKennung.ChatZu(gespraechId),
            KnotenGuid = beitragRwiKennung,
            Rolle = "beitrag",
            VerhaeltnisArt = "graph",
            Bezug = "chat_zu",
            Bezeichnung = "Gespräch zu Beitrag",
            TraegerGuid = KnotenKennung.Gespraech(gespraechId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Reiht das Austragen des Verhältnisses <c>chat_zu</c> ein.</summary>
    public async Task EinreihenChatZuWiderrufAsync(
        Guid gespraechId,
        Guid beitragRwiKennung,
        CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null || _knotenNachhol is null)
        {
            return;
        }

        if (gespraechId == Guid.Empty || beitragRwiKennung == Guid.Empty)
        {
            return;
        }

        var jetzt = DateTimeOffset.UtcNow;
        await _nachhol.EintragenAsync(new RwiNachholEintrag
        {
            Richtung = "ab",
            VerhaeltnisGuid = VerhaeltnisKennung.ChatZu(gespraechId),
            KnotenGuid = beitragRwiKennung,
            Rolle = "beitrag",
            VerhaeltnisArt = "graph",
            Bezug = "chat_zu",
            Bezeichnung = "Gespräch zu Beitrag",
            TraegerGuid = KnotenKennung.Gespraech(gespraechId),
            AngelegtAm = jetzt
        });
        await NachholenAsync(cancellationToken: cancellationToken);
    }

    private static (Guid Klein, Guid Gross) Sortiert(Guid a, Guid b)
    {
        var sa = a.ToString("D");
        var sb = b.ToString("D");
        return string.CompareOrdinal(sa, sb) <= 0 ? (a, b) : (b, a);
    }

    private async Task KontoKnotenSichernAsync(Guid kontoId, DateTimeOffset jetzt)
    {
        await _knotenNachhol!.EintragenAsync(new RwiKnotenNachholEintrag
        {
            KnotenGuid = KnotenKennung.Konto(kontoId),
            Quelle = "mys",
            Schluessel = "konto:" + kontoId.ToString("D"),
            Sichtbarkeit = "geschlossen",
            AngelegtAm = jetzt
        });
    }

    private async Task GespraechKnotenSichernAsync(Guid gespraechId, DateTimeOffset jetzt)
    {
        await _knotenNachhol!.EintragenAsync(new RwiKnotenNachholEintrag
        {
            KnotenGuid = KnotenKennung.Gespraech(gespraechId),
            Quelle = "mys",
            Schluessel = "gespraech:" + gespraechId.ToString("D"),
            Sichtbarkeit = "geschlossen",
            AngelegtAm = jetzt
        });
    }

    /// <summary>
    /// Arbeitet offene Einträge der Reihe nach ab: zuerst die offenen Knotenzeilen, dann die
    /// Verhältniszeilen. Bei <c>an</c> wird zuerst angehängt; meldet der RWI
    /// <c>NichtGefunden</c>, wird das Verhältnis einmal angelegt und erneut angehängt.
    /// </summary>
    public async Task NachholenAsync(int hoechstens = 25, CancellationToken cancellationToken = default)
    {
        if (_verhaeltnisse is null)
        {
            return;
        }

        try
        {
            if (_knotenNachhol is not null)
            {
                var offeneKnoten = await _knotenNachhol.OffeneLesenAsync(hoechstens);
                foreach (var knoten in offeneKnoten)
                {
                    try
                    {
                        var ergebnis = await _verhaeltnisse.KnotenSichernAsync(
                            new RwiKnoten(knoten.KnotenGuid, knoten.Quelle, knoten.Schluessel, knoten.Sichtbarkeit),
                            cancellationToken);
                        var erledigt = ergebnis is RwiVerhaeltnisErgebnis.Neu or RwiVerhaeltnisErgebnis.Vorhanden;
                        await _knotenNachhol.VersuchenAsync(knoten.Id, erledigt, !erledigt);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception)
                    {
                        await _knotenNachhol.VersuchenAsync(knoten.Id, false, true);
                    }
                }
            }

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
