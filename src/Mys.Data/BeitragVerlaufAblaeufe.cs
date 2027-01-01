using System.Text.Json.Serialization;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Der Verlaufskopf eines Aushangs (README.md § 7.2 M07; uistructure.md § 5; E-MYS-55).
/// Traegt den Anzeigenamen aus <c>konto</c> und den Ortsnamen aus <c>ort</c>, aber keine
/// Konto-Kennung.
/// </summary>
public sealed record BeitragVerlaufKopf(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("bearbeitet_am")] DateTimeOffset? BearbeitetAm,
    [property: JsonPropertyName("ort_id")] Guid OrtId,
    [property: JsonPropertyName("ort")] string? Ort,
    [property: JsonPropertyName("elternbeitrag_id")] Guid? ElternbeitragId,
    [property: JsonPropertyName("eigener_beitrag")] bool EigenerBeitrag,
    [property: JsonPropertyName("initiative_id")] Guid? InitiativeId,
    [property: JsonPropertyName("initiative_titel")] string? InitiativeTitel,
    [property: JsonPropertyName("initiative_mitglied")] bool InitiativeMitglied,
    [property: JsonPropertyName("ortNennung")] string? OrtNennung,
    [property: JsonPropertyName("geoLat")] double? GeoLat,
    [property: JsonPropertyName("geoLon")] double? GeoLon,
    [property: JsonPropertyName("zeitpunktAm")] string? ZeitpunktAm,
    [property: JsonPropertyName("kreis")] string Kreis,
    [property: JsonPropertyName("treffpunktart")] string Treffpunktart,
    [property: JsonPropertyName("hashtags")] IReadOnlyList<string> Hashtags,
    [property: JsonPropertyName("lesungen")] int Lesungen,
    [property: JsonPropertyName("termin")] BeitragTerminKopf? Termin,
    [property: JsonPropertyName("leihangebot")] BeitragLeihangebotKopf? Leihangebot = null,
    [property: JsonPropertyName("verfasser_konto_id")] Guid? VerfasserKontoId = null);

/// <summary>
/// Der Termin zu einem Terminbeitrag im Verlaufskopf (uistructure.md A11/A3; E-MYS-162).
/// Nur lesend; <c>null</c> bei allen anderen Beitragsarten.
/// </summary>
public sealed record BeitragTerminKopf(
    [property: JsonPropertyName("termin_id")] Guid TerminId,
    [property: JsonPropertyName("titel")] string Titel,
    [property: JsonPropertyName("beschreibung")] string? Beschreibung,
    [property: JsonPropertyName("beginn_am")] string BeginnAm,
    [property: JsonPropertyName("ende_am")] string EndeAm,
    [property: JsonPropertyName("ganztaegig")] bool Ganztaegig,
    [property: JsonPropertyName("zeitzone")] string Zeitzone,
    [property: JsonPropertyName("sichtbarkeit")] string Sichtbarkeit,
    [property: JsonPropertyName("zustand")] string Zustand,
    [property: JsonPropertyName("abgesagt_am")] string? AbgesagtAm,
    [property: JsonPropertyName("absage_grund")] string? AbsageGrund);

/// <summary>
/// Das offene Leihangebot zu einem Beitrag im Verlaufskopf (uistructure.md A3; M40, E-MYS-177).
/// Nur lesend, ohne Konto-Kennung; <c>null</c> fuer Gaeste, Antworten und ohne offenes Angebot.
/// </summary>
public sealed record BeitragLeihangebotKopf(
    [property: JsonPropertyName("leihangebot_id")] Guid LeihangebotId,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("gegenstand")] string Gegenstand,
    [property: JsonPropertyName("angeboten_am")] string AngebotenAm);

/// <summary>
/// Eine Antwort im Verlauf (README.md § 7.2 M08; uistructure.md § 5; E-MYS-55).
/// </summary>
public sealed record BeitragVerlaufAntwort(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("elternbeitrag_id")] Guid? ElternbeitragId,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("bearbeitet_am")] DateTimeOffset? BearbeitetAm,
    [property: JsonPropertyName("ortNennung")] string? OrtNennung,
    [property: JsonPropertyName("geoLat")] double? GeoLat,
    [property: JsonPropertyName("geoLon")] double? GeoLon,
    [property: JsonPropertyName("zeitpunktAm")] string? ZeitpunktAm);

/// <summary>
/// Ergebnis des Verlaufslesens (E-MYS-55): Kopf und chronologisch aufsteigend sortierte
/// Antworten. <c>null</c> als Ergebnis bedeutet „nicht gefunden“.
/// </summary>
public sealed record BeitragVerlaufErgebnis(
    BeitragVerlaufKopf Beitrag,
    IReadOnlyList<BeitragVerlaufAntwort> Antworten);

/// <summary>
/// Lesender Ablauf fuer einen einzelnen Beitrag samt Antwortverlauf (README.md § 7.2 M07/M08;
/// uistructure.md § 5; E-MYS-55). Kein Schreibweg, kein RWI-Aufruf, kein SignalR. Die Abfrage
/// liegt in <see cref="BeitragRepository.VerlaufAsync"/>; hier werden nur Anzeigename und
/// Ortsname ergaenzt. Regeln werden nicht doppelt geschrieben (V2).
/// </summary>
public sealed class BeitragVerlaufAblaeufe
{
    private readonly BeitragRepository _beitraege;
    private readonly KontoRepository _konten;
    private readonly OrtRepository _orte;
    private readonly InitiativeRepository _initiativen;
    private readonly TerminRepository _termine;
    private readonly LeihangebotRepository _leihangebote;

    public BeitragVerlaufAblaeufe(
        BeitragRepository beitraege,
        KontoRepository konten,
        OrtRepository orte,
        InitiativeRepository initiativen,
        TerminRepository termine,
        LeihangebotRepository leihangebote)
    {
        _beitraege = beitraege;
        _konten = konten;
        _orte = orte;
        _initiativen = initiativen;
        _termine = termine;
        _leihangebote = leihangebote;
    }

    /// <summary>
    /// Liest den Verlauf des Aushangs, zu dem <paramref name="beitragId"/> gehoert (Kopf oder
    /// Antwort). Ist der Kopf nicht veroeffentlicht, ausgeblendet oder unbekannt, ist das
    /// Ergebnis <c>null</c>. Ein fehlender Verfasser oder Ort ergibt <c>null</c> im jeweiligen
    /// Feld, ohne abzubrechen.
    /// </summary>
    public async Task<BeitragVerlaufErgebnis?> VerlaufLesenAsync(
        Guid beitragId,
        Guid? leserKontoId = null,
        CancellationToken cancellationToken = default)
    {
        var verlauf = await _beitraege.VerlaufAsync(beitragId, leserKontoId);
        if (verlauf is null)
        {
            return null;
        }

        var kopf = verlauf.Kopf;
        var kopfAnzeigename = await AnzeigenameAsync(kopf.VerfasserKontoId);
        var ortName = await OrtsnameAsync(kopf.OrtId);

        var initiative = await _initiativen.ZuUrsprungsbeitragAsync(kopf.BeitragId);
        var initiativeId = initiative?.InitiativeId;
        var initiativeTitel = initiative?.Titel;
        var initiativeMitglied = false;
        if (initiative is not null
            && leserKontoId is Guid leserId
            && leserId != Guid.Empty)
        {
            initiativeMitglied = await _initiativen.AktivesMitgliedAsync(
                initiative.InitiativeId, leserId) is not null;
        }

        var eigenerBeitrag = leserKontoId is Guid leser
            && leser != Guid.Empty
            && kopf.VerfasserKontoId == leser;

        BeitragTerminKopf? terminKopf = null;
        if (string.Equals(kopf.Art, "Termin", StringComparison.Ordinal))
        {
            var termin = await _termine.LesenJeBeitragAsync(kopf.BeitragId);
            if (termin is not null)
            {
                terminKopf = new BeitragTerminKopf(
                    termin.TerminId,
                    termin.Titel,
                    termin.Beschreibung,
                    Zeitpunkt.AlsUtcText(termin.BeginnAm) ?? string.Empty,
                    Zeitpunkt.AlsUtcText(termin.EndeAm) ?? string.Empty,
                    termin.Ganztaegig,
                    termin.Zeitzone,
                    termin.Sichtbarkeit,
                    termin.Zustand,
                    Zeitpunkt.AlsUtcText(termin.AbgesagtAm),
                    termin.AbsageGrund);
            }
        }

        BeitragLeihangebotKopf? leihangebotKopf = null;
        if (leserKontoId is Guid leserKonto && leserKonto != Guid.Empty)
        {
            var angebot = await _leihangebote.LesenJeBeitragAsync(kopf.BeitragId);
            if (angebot is not null)
            {
                leihangebotKopf = new BeitragLeihangebotKopf(
                    angebot.LeihangebotId,
                    angebot.Art,
                    angebot.Gegenstand,
                    Zeitpunkt.AlsUtcText(angebot.AngebotenAm) ?? string.Empty);
            }
        }

        var kopfZeile = new BeitragVerlaufKopf(
            kopf.BeitragId,
            kopf.Art,
            kopf.Text,
            kopfAnzeigename,
            kopf.VeroeffentlichtAm,
            kopf.BearbeitetAm,
            kopf.OrtId,
            ortName,
            kopf.ElternbeitragId,
            eigenerBeitrag,
            initiativeId,
            initiativeTitel,
            initiativeMitglied,
            kopf.OrtNennung,
            kopf.GeoLat,
            kopf.GeoLon,
            Zeitpunkt.AlsUtcText(kopf.ZeitpunktAm),
            kopf.Kreis,
            kopf.Treffpunktart,
            kopf.Hashtags,
            kopf.Lesungen,
            terminKopf,
            leihangebotKopf,
            kopf.VerfasserKontoId);

        var antworten = new List<BeitragVerlaufAntwort>(verlauf.Antworten.Count);
        foreach (var eintrag in verlauf.Antworten)
        {
            antworten.Add(new BeitragVerlaufAntwort(
                eintrag.BeitragId,
                eintrag.ElternbeitragId,
                eintrag.Art,
                eintrag.Text,
                await AnzeigenameAsync(eintrag.VerfasserKontoId),
                eintrag.VeroeffentlichtAm,
                eintrag.BearbeitetAm,
                eintrag.OrtNennung,
                eintrag.GeoLat,
                eintrag.GeoLon,
                Zeitpunkt.AlsUtcText(eintrag.ZeitpunktAm)));
        }

        return new BeitragVerlaufErgebnis(kopfZeile, antworten);
    }

    private async Task<string?> AnzeigenameAsync(Guid? verfasserKontoId)
    {
        if (verfasserKontoId is not Guid id || id == Guid.Empty)
        {
            return null;
        }

        var konto = await _konten.LadenAsync(id);
        return konto?.Anzeigename;
    }

    private async Task<string?> OrtsnameAsync(Guid ortId)
    {
        if (ortId == Guid.Empty)
        {
            return null;
        }

        var ort = await _orte.LesenAsync(ortId);
        return ort?.Name;
    }

}
