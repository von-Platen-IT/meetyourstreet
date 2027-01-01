using System.Text.Json.Serialization;
using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Eine verdichtete Benachrichtigungszeile (E-MYS-160, WP-12-16).
/// <c>art</c> ist <c>"nachricht"</c> oder <c>"neuigkeit"</c>.
/// </summary>
public sealed record BenachrichtigungZeile(
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("anzahl")] int Anzahl,
    [property: JsonPropertyName("titel")] string Titel,
    [property: JsonPropertyName("zeit")] DateTimeOffset? Zeit);

/// <summary>
/// Antwort der Benachrichtigungsliste (E-MYS-160, WP-12-16). Die Reihenfolge ist
/// strukturell: <c>nachrichten</c> steht vor <c>neuigkeiten</c>, im Dienst festgelegt.
/// </summary>
public sealed record BenachrichtigungListe(
    [property: JsonPropertyName("gesehen_am")] DateTimeOffset? GesehenAm,
    [property: JsonPropertyName("nachrichten")] IReadOnlyList<BenachrichtigungZeile> Nachrichten,
    [property: JsonPropertyName("neuigkeiten")] IReadOnlyList<BenachrichtigungZeile> Neuigkeiten,
    [property: JsonPropertyName("gesamt")] int Gesamt);

/// <summary>
/// Lesender Ablauf der Hinweiszeile „Neu seit deinem letzten Besuch" (E-MYS-160, WP-12-16).
/// Schwelle ist <c>konto.benachrichtigungen_gesehen_am</c>, sonst <c>konto.erstellt_am</c>.
/// Nachrichten kommen aus <see cref="GespraechRepository.EigeneAktiveAsync"/>, Neuigkeiten aus
/// <see cref="PinnwandAblaeufe.PinnwandLesenAsync"/>. Kein Schreibweg ausser dem Lesestand.
/// </summary>
public sealed class BenachrichtigungAblaeufe
{
    private readonly MysDb _db;
    private readonly GespraechRepository _gespraeche;
    private readonly PinnwandAblaeufe _pinnwand;

    public BenachrichtigungAblaeufe(MysDb db, GespraechRepository gespraeche, PinnwandAblaeufe pinnwand)
    {
        _db = db;
        _gespraeche = gespraeche;
        _pinnwand = pinnwand;
    }

    private sealed class KontoStand
    {
        public DateTimeOffset ErstelltAm { get; set; }
        public DateTimeOffset? BenachrichtigungenGesehenAm { get; set; }
        public Guid? OrtId { get; set; }
    }

    public async Task<BenachrichtigungListe> BenachrichtigungenLesenAsync(
        Guid kontoId,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken = default)
    {
        KontoStand? stand;
        using (var connection = _db.Oeffne())
        {
            stand = await connection.QuerySingleOrDefaultAsync<KontoStand>(
                new CommandDefinition(
                    """
                    SELECT erstellt_am, benachrichtigungen_gesehen_am, ort_id
                    FROM konto WHERE konto_id = @KontoId;
                    """,
                    new { KontoId = kontoId },
                    cancellationToken: cancellationToken));
        }

        if (stand is null)
        {
            return new BenachrichtigungListe(null, Array.Empty<BenachrichtigungZeile>(),
                Array.Empty<BenachrichtigungZeile>(), 0);
        }

        var schwelle = stand.BenachrichtigungenGesehenAm ?? stand.ErstelltAm;

        var nachrichten = new List<BenachrichtigungZeile>();
        var gespraeche = await _gespraeche.EigeneAktiveAsync(kontoId, cancellationToken);
        var ungelesen = gespraeche.Where(g => g.Ungelesen > 0).ToList();
        if (ungelesen.Count > 0)
        {
            var summe = ungelesen.Sum(g => g.Ungelesen);
            var letzte = ungelesen
                .Where(g => g.LetzteNachrichtAm is not null)
                .Select(g => g.LetzteNachrichtAm)
                .DefaultIfEmpty(null)
                .Max();
            nachrichten.Add(new BenachrichtigungZeile(
                "nachricht", summe, "Neue Nachrichten", letzte));
        }

        var neuigkeiten = new List<BenachrichtigungZeile>();
        if (stand.OrtId is Guid ortId)
        {
            var ergebnis = await _pinnwand.PinnwandLesenAsync(
                ortId, 50, null, null, kontoId, von: schwelle, cancellationToken: cancellationToken);
            var neu = ergebnis.Beitraege
                .Where(b => b.VeroeffentlichtAm is not null && b.VeroeffentlichtAm > schwelle)
                .ToList();
            if (neu.Count > 0)
            {
                var juengster = neu
                    .Select(b => b.VeroeffentlichtAm)
                    .Where(z => z is not null)
                    .Max();
                neuigkeiten.Add(new BenachrichtigungZeile(
                    "neuigkeit", neu.Count, "Neue Beiträge in deiner Nachbarschaft", juengster));
            }
        }

        var gesamt = nachrichten.Sum(z => z.Anzahl) + neuigkeiten.Sum(z => z.Anzahl);
        return new BenachrichtigungListe(
            stand.BenachrichtigungenGesehenAm, nachrichten, neuigkeiten, gesamt);
    }

    public async Task GesehenMarkierenAsync(
        Guid kontoId,
        DateTimeOffset jetzt,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE konto SET benachrichtigungen_gesehen_am = @Jetzt
                WHERE konto_id = @KontoId;
                """,
                new { KontoId = kontoId, Jetzt = jetzt },
                cancellationToken: cancellationToken));
    }
}
