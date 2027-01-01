using System.Text.Json.Serialization;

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
/// Lesender Ablauf der Pinnwand eines Ortes (README.md § 7.2 M05, § 6.1 A2; uistructure.md § 4;
/// E-MYS-51). Kein Schreibweg, kein RWI-Aufruf, kein SignalR. Die Abfrage liegt in
/// <see cref="BeitragRepository.PinnwandAsync"/>; hier wird nur der Anzeigename je Zeile
/// ueber <see cref="KontoRepository.LadenAsync"/> ergaenzt und das Keyset des letzten Eintrags
/// gebildet. Regeln werden nicht doppelt geschrieben (V2).
/// </summary>
public sealed class PinnwandAblaeufe
{
    private readonly BeitragRepository _beitraege;
    private readonly KontoRepository _konten;

    public PinnwandAblaeufe(BeitragRepository beitraege, KontoRepository konten)
    {
        _beitraege = beitraege;
        _konten = konten;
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

        var letzter = eintraege.Count > 0 ? eintraege[^1] : null;
        return new PinnwandErgebnis(
            zeilen,
            letzter?.VeroeffentlichtAm,
            letzter?.BeitragId);
    }
}
