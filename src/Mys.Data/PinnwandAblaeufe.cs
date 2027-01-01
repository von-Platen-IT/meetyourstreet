using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core.Rwi;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Eine Zeile der Pinnwand (README.md § 7.2 M05, § 6.1 A2; uistructure.md § 4; E-MYS-51).
/// Traegt den Anzeigenamen aus <c>konto</c>, aber keine Konto-Kennung.
/// </summary>
public sealed record PinnwandZeile(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("elternbeitrag_id")] Guid? ElternbeitragId,
    [property: JsonPropertyName("ortNennung")] string? OrtNennung,
    [property: JsonPropertyName("geoLat")] double? GeoLat,
    [property: JsonPropertyName("geoLon")] double? GeoLon,
    [property: JsonPropertyName("zeitpunktAm")] string? ZeitpunktAm,
    [property: JsonPropertyName("kreis")] string Kreis,
    [property: JsonPropertyName("treffpunktart")] string Treffpunktart,
    [property: JsonPropertyName("hashtags")] IReadOnlyList<string> Hashtags,
    [property: JsonPropertyName("lesungen")] int Lesungen);

/// <summary>
/// Ergebnis des Pinnwandlesens (README.md § 7.2 M05, § 6.1 A2; uistructure.md § 4; E-MYS-51).
/// <c>VorVeroeffentlichtAm</c>/<c>VorBeitragId</c> sind das Keyset des letzten gelieferten
/// Beitrags (oder beide <c>null</c> bei leerer Liste) fuer "Aeltere laden" ohne Doppeleintraege.
/// </summary>
public sealed record PinnwandErgebnis(
    IReadOnlyList<PinnwandZeile> Beitraege,
    DateTimeOffset? VorVeroeffentlichtAm,
    Guid? VorBeitragId);

/// <summary>
/// Ergebnis der Relevanzliste (MYS-13-05, E-MYS-181): die Zeilen der angefragten Seite und
/// ob eine weitere Seite folgt. Kein Keyset — die Ordnung ist nicht schluesselstabil.
/// </summary>
public sealed record PinnwandRelevanzErgebnis(
    IReadOnlyList<PinnwandZeile> Beitraege,
    bool HatMehr);

/// <summary>
/// Lesender Ablauf der Pinnwand eines Ortes (README.md § 7.2 M05, § 6.1 A2; uistructure.md § 4;
/// E-MYS-51). Kein Schreibweg, kein SignalR. Die Abfrage liegt in
/// <see cref="BeitragRepository.PinnwandAsync"/>; hier wird nur der Anzeigename je Zeile
/// ueber <see cref="KontoRepository.LadenAsync"/> ergaenzt und das Keyset des letzten Eintrags
/// gebildet. Regeln werden nicht doppelt geschrieben (V2).
/// </summary>
public sealed class PinnwandAblaeufe
{
    private const int HoechstensAbrufeJeSeite = 20;

    private readonly BeitragRepository _beitraege;
    private readonly KontoRepository _konten;
    private readonly IRwiVerhaeltnisse? _verhaeltnisse;
    private readonly KontoVerbundenheitRepository? _verbundenheit;

    public PinnwandAblaeufe(
        BeitragRepository beitraege,
        KontoRepository konten,
        IRwiVerhaeltnisse? verhaeltnisse = null,
        KontoVerbundenheitRepository? verbundenheit = null)
    {
        _beitraege = beitraege;
        _konten = konten;
        _verhaeltnisse = verhaeltnisse;
        _verbundenheit = verbundenheit;
    }

    /// <summary>
    /// Liest die Pinnwand eines Ortes (M05, M12, M13; A2). <paramref name="limit"/> muss
    /// groesser 0 und hoechstens 50 sein, sonst <see cref="ArgumentOutOfRangeException"/>.
    /// Ein fehlender Verfasser oder ein nicht ladbares Konto ergibt <c>Anzeigename = null</c>,
    /// ohne die Liste abzubrechen. Die optionalen Filter <paramref name="arten"/>,
    /// <paramref name="von"/> und <paramref name="bis"/> werden unveraendert an die Abfrage
    /// durchgereicht (E-MYS-52).
    /// </summary>
    public async Task<PinnwandErgebnis> PinnwandLesenAsync(
        Guid ortId,
        int limit,
        DateTimeOffset? vorVeroeffentlichtAm,
        Guid? vorBeitragId,
        Guid? leserKontoId = null,
        IReadOnlyList<string>? arten = null,
        DateTimeOffset? von = null,
        DateTimeOffset? bis = null,
        CancellationToken cancellationToken = default)
    {
        if (limit <= 0 || limit > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var eintraege = await _beitraege.PinnwandAsync(
            ortId, vorVeroeffentlichtAm, vorBeitragId, limit, leserKontoId, arten, von, bis);

        var zeilen = await ZeilenBauenAsync(eintraege);

        var letzter = eintraege.Count > 0 ? eintraege[^1] : null;
        return new PinnwandErgebnis(
            zeilen,
            letzter?.VeroeffentlichtAm,
            letzter?.BeitragId);
    }

    /// <summary>
    /// Liest eine Seite der Relevanzliste (MYS-13-05, E-MYS-181, uistructure.md A14) und haelt
    /// den Verbundenheits-Spiegel fuer die Verfasser der gelieferten Seite frisch: hoechstens
    /// 20 verschiedene Verfasser, je ein lesender RWI-Abruf, keine Wiederholung. Ein Ausfall
    /// aendert nichts am gespeicherten Wert und erzeugt keinen Fehler fuer den Leser.
    /// </summary>
    public async Task<PinnwandRelevanzErgebnis> RelevanzLesenAsync(
        Guid ortId,
        int seite,
        int limit,
        Guid? leserKontoId = null,
        IReadOnlyList<string>? arten = null,
        DateTimeOffset? von = null,
        DateTimeOffset? bis = null,
        CancellationToken cancellationToken = default)
    {
        if (seite < 0 || seite > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(seite));
        }

        if (limit <= 0 || limit > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        var jetzt = DateTimeOffset.UtcNow;
        var eintraege = await _beitraege.RelevanzAsync(
            ortId, seite * limit, limit + 1, leserKontoId, arten, von, bis, jetzt);

        var hatMehr = eintraege.Count > limit;
        var geliefert = hatMehr ? eintraege.Take(limit).ToList() : eintraege.ToList();

        await SpiegelFrischhaltenAsync(geliefert, jetzt, cancellationToken);

        var zeilen = await ZeilenBauenAsync(geliefert);
        return new PinnwandRelevanzErgebnis(zeilen, hatMehr);
    }

    private async Task SpiegelFrischhaltenAsync(
        IReadOnlyList<BeitragEintrag> geliefert,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken)
    {
        if (_verhaeltnisse is null || _verbundenheit is null)
        {
            return;
        }

        var verfasser = geliefert
            .Select(e => e.VerfasserKontoId)
            .Where(id => id is Guid g && g != Guid.Empty)
            .Select(id => id!.Value)
            .Distinct()
            .Take(HoechstensAbrufeJeSeite)
            .ToList();

        foreach (var kontoId in verfasser)
        {
            try
            {
                var stand = await _verhaeltnisse.KnotenLesenAsync(
                    KnotenKennung.Konto(kontoId), cancellationToken);
                if (stand.Art == RwiKnotenStandArt.Gefunden)
                {
                    await _verbundenheit.UpsertAsync(kontoId, stand.Verbindungen, jetzt);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                // Ausfall, unlesbare Antwort oder Schreibfehler: der gespeicherte Wert bleibt,
                // der Leser bekommt keinen Fehler (MYS-13-05).
            }
        }
    }

    private async Task<IReadOnlyList<PinnwandZeile>> ZeilenBauenAsync(
        IReadOnlyList<BeitragEintrag> eintraege)
    {
        var zeilen = new List<PinnwandZeile>(eintraege.Count);
        foreach (var eintrag in eintraege)
        {
            string? anzeigename = null;
            if (eintrag.VerfasserKontoId is Guid verfasserId && verfasserId != Guid.Empty)
            {
                var konto = await _konten.LadenAsync(verfasserId);
                anzeigename = konto?.Anzeigename;
            }

            zeilen.Add(new PinnwandZeile(
                eintrag.BeitragId,
                eintrag.Art,
                eintrag.Text,
                anzeigename,
                eintrag.VeroeffentlichtAm,
                eintrag.ElternbeitragId,
                eintrag.OrtNennung,
                eintrag.GeoLat,
                eintrag.GeoLon,
                Zeitpunkt.AlsUtcText(eintrag.ZeitpunktAm),
                eintrag.Kreis,
                eintrag.Treffpunktart,
                eintrag.Hashtags,
                eintrag.Lesungen));
        }

        return zeilen;
    }
}
