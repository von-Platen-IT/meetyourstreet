using System.Text.Json.Serialization;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Eine Zeile der Themenseite (E-MYS-74): beitrag_id, art, veroeffentlicht_am, anzeigename,
/// ort, text_anfang (hoechstens 160 Zeichen). Keine Konto-Kennung.
/// </summary>
public sealed record ThemaBeitragZeile(
    [property: JsonPropertyName("beitrag_id")] Guid BeitragId,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("veroeffentlicht_am")] DateTimeOffset? VeroeffentlichtAm,
    [property: JsonPropertyName("anzeigename")] string? Anzeigename,
    [property: JsonPropertyName("ort")] string? Ort,
    [property: JsonPropertyName("text_anfang")] string? TextAnfang);

/// <summary>
/// Antwort der Themenseite (E-MYS-74): { thema_id, name, anzahl, beitraege }.
/// </summary>
public sealed record Themenseite(
    [property: JsonPropertyName("thema_id")] Guid ThemaId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("anzahl")] int Anzahl,
    [property: JsonPropertyName("beitraege")] IReadOnlyList<ThemaBeitragZeile> Beitraege);

/// <summary>
/// Ablauf fuer das freie Thema (M14; E-MYS-73, E-MYS-74). Kein RWI-Aufruf, kein SignalR.
/// Regeln werden nicht doppelt geschrieben (V2).
/// </summary>
public sealed class ThemaAblaeufe
{
    private const int TextAnfangLaenge = 160;

    private readonly ThemaRepository _themen;

    public ThemaAblaeufe(ThemaRepository themen)
    {
        _themen = themen;
    }

    /// <summary>
    /// Findet ein vorhandenes Thema ueber den normalisierten Namen oder legt es neu an
    /// (zustand = aktiv, erstellt_von_konto_id = zuordnende Person) und liefert die thema_id
    /// (E-MYS-73). Ein ungueltiger Name ist ein <see cref="ArgumentException"/>.
    /// </summary>
    public async Task<Guid> ZuordnenAsync(string? name, Guid kontoId)
    {
        if (!ThemaRegeln.IstGueltig(name))
        {
            throw new ArgumentException("Das Thema muss 2 bis 60 Zeichen haben.", nameof(name));
        }

        var normalisiert = ThemaRegeln.Normalisiere(name);
        var vorhanden = await _themen.FindeNachNameAsync(normalisiert);
        if (vorhanden is not null)
        {
            return vorhanden.ThemaId;
        }

        var eintrag = new ThemaEintrag
        {
            Name = ThemaRegeln.Anzeigeform(name),
            NameNormalisiert = normalisiert,
            ErstelltAm = DateTimeOffset.UtcNow,
            ErstelltVonKontoId = kontoId == Guid.Empty ? null : kontoId,
            Zustand = ThemaRegeln.ZustandAktiv
        };

        var id = await _themen.AnlegenAsync(eintrag);
        if (id != Guid.Empty)
        {
            return id;
        }

        // Paralleles Anlegen desselben Namens: das vorhandene Thema verwenden.
        var nachKonflikt = await _themen.FindeNachNameAsync(normalisiert);
        if (nachKonflikt is not null)
        {
            return nachKonflikt.ThemaId;
        }

        throw new InvalidOperationException("Thema konnte nicht angelegt werden.");
    }

    /// <summary>
    /// Liest die Themenseite (E-MYS-74): { thema_id, name, anzahl, beitraege } oder <c>null</c>,
    /// wenn das Thema unbekannt ist oder keine veroeffentlichten Beitraege hat.
    /// </summary>
    public async Task<Themenseite?> ThemenseiteAsync(Guid themaId)
    {
        if (themaId == Guid.Empty)
        {
            return null;
        }

        var thema = await _themen.LesenAsync(themaId);
        if (thema is null || thema.Zustand != ThemaRegeln.ZustandAktiv)
        {
            return null;
        }

        var eintraege = await _themen.BeitraegeAsync(themaId);
        if (eintraege.Count == 0)
        {
            return null;
        }

        var beitraege = new List<ThemaBeitragZeile>(eintraege.Count);
        foreach (var eintrag in eintraege)
        {
            beitraege.Add(new ThemaBeitragZeile(
                eintrag.BeitragId,
                eintrag.Art,
                eintrag.VeroeffentlichtAm,
                eintrag.Anzeigename,
                eintrag.Ort,
                TextAnfang(eintrag.Text)));
        }

        return new Themenseite(thema.ThemaId, thema.Name, beitraege.Count, beitraege);
    }

    private static string? TextAnfang(string? text)
    {
        if (text is null)
        {
            return null;
        }

        if (text.Length <= TextAnfangLaenge)
        {
            return text;
        }

        return text[..(TextAnfangLaenge - 1)] + "…";
    }
}
