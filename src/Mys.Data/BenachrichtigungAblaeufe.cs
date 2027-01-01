using System.Text.Json.Serialization;
using Dapper;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Eine verdichtete Benachrichtigungszeile (E-MYS-160, WP-12-16; E-MYS-165, WP-12-21;
/// E-MYS-166, WP-12-22; E-MYS-167, WP-12-23; E-MYS-168, WP-12-24). <c>art</c> ist
/// <c>"nachricht"</c>, <c>"anfrage"</c>, <c>"antwort"</c>, <c>"erinnerung"</c>,
/// <c>"absage"</c> oder <c>"neuigkeit"</c>.
/// </summary>
public sealed record BenachrichtigungZeile(
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("anzahl")] int Anzahl,
    [property: JsonPropertyName("titel")] string Titel,
    [property: JsonPropertyName("zeit")] DateTimeOffset? Zeit);

/// <summary>
/// Antwort der Benachrichtigungsliste (E-MYS-160, WP-12-16; E-MYS-165, WP-12-21;
/// E-MYS-166, WP-12-22; E-MYS-167, WP-12-23; E-MYS-168, WP-12-24). Die Reihenfolge ist
/// strukturell: <c>nachrichten</c> vor <c>anfragen</c> vor <c>antworten</c> vor
/// <c>erinnerungen</c> vor <c>absagen</c> vor <c>neuigkeiten</c>, im Dienst festgelegt.
/// </summary>
public sealed record BenachrichtigungListe(
    [property: JsonPropertyName("gesehen_am")] DateTimeOffset? GesehenAm,
    [property: JsonPropertyName("nachrichten")] IReadOnlyList<BenachrichtigungZeile> Nachrichten,
    [property: JsonPropertyName("anfragen")] IReadOnlyList<BenachrichtigungZeile> Anfragen,
    [property: JsonPropertyName("antworten")] IReadOnlyList<BenachrichtigungZeile> Antworten,
    [property: JsonPropertyName("erinnerungen")] IReadOnlyList<BenachrichtigungZeile> Erinnerungen,
    [property: JsonPropertyName("absagen")] IReadOnlyList<BenachrichtigungZeile> Absagen,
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

    private sealed class AbsageTreffer
    {
        public string Titel { get; set; } = string.Empty;
        public DateTimeOffset AbgesagtAm { get; set; }
    }

    private sealed class ErinnerungTreffer
    {
        public string Titel { get; set; } = string.Empty;
        public DateTimeOffset BeginnAm { get; set; }
    }

    private sealed class AntwortTreffer
    {
        public Guid BeitragId { get; set; }
        public DateTimeOffset VeroeffentlichtAm { get; set; }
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
                Array.Empty<BenachrichtigungZeile>(), Array.Empty<BenachrichtigungZeile>(),
                Array.Empty<BenachrichtigungZeile>(), Array.Empty<BenachrichtigungZeile>(),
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

        var anfragen = new List<BenachrichtigungZeile>();
        var offeneAnfragen = await new KontaktanfrageRepository(_db).EigeneOffeneAsync(kontoId);
        var eingehendeAnfragen = offeneAnfragen
            .Where(f => f.AnKontoId == kontoId && f.ErstelltAm > schwelle)
            .OrderByDescending(f => f.ErstelltAm)
            .ToList();
        if (eingehendeAnfragen.Count > 0)
        {
            anfragen.Add(new BenachrichtigungZeile(
                "anfrage", eingehendeAnfragen.Count, "Neue Kontaktanfragen",
                eingehendeAnfragen[0].ErstelltAm));
        }

        var antworten = new List<BenachrichtigungZeile>();
        using (var connection = _db.Oeffne())
        {
            var treffer = (await connection.QueryAsync<AntwortTreffer>(
                new CommandDefinition(
                    """
                    SELECT a.beitrag_id, a.veroeffentlicht_am
                    FROM beitrag a
                    JOIN beitrag e ON e.beitrag_id = a.elternbeitrag_id
                    WHERE e.verfasser_konto_id = @KontoId
                      AND a.verfasser_konto_id IS NOT NULL
                      AND a.verfasser_konto_id <> @KontoId
                      AND a.zustand = 'veroeffentlicht'
                      AND a.veroeffentlicht_am > @Schwelle
                      AND e.zustand = 'veroeffentlicht'
                      AND NOT EXISTS (
                          SELECT 1 FROM moderationsentscheidung me
                          JOIN meldung m ON m.meldung_id = me.meldung_id
                          WHERE me.entscheidung = 'ausblenden'
                            AND me.gueltig_bis IS NULL
                            AND m.ziel_art = 'beitrag'
                            AND m.ziel_id = a.beitrag_id
                      )
                    ORDER BY a.veroeffentlicht_am DESC;
                    """,
                    new { KontoId = kontoId, Schwelle = schwelle },
                    cancellationToken: cancellationToken))).AsList();
            if (treffer.Count > 0)
            {
                antworten.Add(new BenachrichtigungZeile(
                    "antwort", treffer.Count, "Neue Antworten auf deine Beiträge",
                    treffer[0].VeroeffentlichtAm));
            }
        }

        var erinnerungen = new List<BenachrichtigungZeile>();
        using (var connection = _db.Oeffne())
        {
            var treffer = (await connection.QueryAsync<ErinnerungTreffer>(
                new CommandDefinition(
                    """
                    SELECT t.titel, t.beginn_am
                    FROM termin t
                    JOIN beitrag b ON b.beitrag_id = t.beitrag_id
                    JOIN zusage z ON z.beitrag_id = t.beitrag_id
                    WHERE z.konto_id = @KontoId
                      AND z.zustand = 'zugesagt'
                      AND t.zustand IN ('geplant', 'bestaetigt')
                      AND t.beginn_am > @Jetzt
                      AND t.beginn_am <= @Jetzt + interval '24 hours'
                      AND t.beginn_am - interval '24 hours' > @Schwelle
                      AND b.zustand = 'veroeffentlicht'
                      AND NOT EXISTS (
                          SELECT 1 FROM moderationsentscheidung me
                          JOIN meldung m ON m.meldung_id = me.meldung_id
                          WHERE me.entscheidung = 'ausblenden'
                            AND me.gueltig_bis IS NULL
                            AND m.ziel_art = 'beitrag'
                            AND m.ziel_id = b.beitrag_id
                      )
                    ORDER BY t.beginn_am ASC;
                    """,
                    new { KontoId = kontoId, Jetzt = jetzt, Schwelle = schwelle },
                    cancellationToken: cancellationToken))).AsList();
            if (treffer.Count > 0)
            {
                erinnerungen.Add(new BenachrichtigungZeile(
                    "erinnerung", treffer.Count, "Termin steht bevor", treffer[0].BeginnAm));
            }
        }

        var absagen = new List<BenachrichtigungZeile>();
        using (var connection = _db.Oeffne())
        {
            var treffer = (await connection.QueryAsync<AbsageTreffer>(
                new CommandDefinition(
                    """
                    SELECT t.titel, t.abgesagt_am
                    FROM termin t
                    JOIN beitrag b ON b.beitrag_id = t.beitrag_id
                    JOIN zusage z ON z.beitrag_id = t.beitrag_id
                    WHERE z.konto_id = @KontoId
                      AND z.zustand = 'zugesagt'
                      AND t.zustand = 'abgesagt'
                      AND t.abgesagt_am IS NOT NULL
                      AND t.abgesagt_am > @Schwelle
                      AND b.zustand = 'veroeffentlicht'
                      AND NOT EXISTS (
                          SELECT 1 FROM moderationsentscheidung me
                          JOIN meldung m ON m.meldung_id = me.meldung_id
                          WHERE me.entscheidung = 'ausblenden'
                            AND me.gueltig_bis IS NULL
                            AND m.ziel_art = 'beitrag'
                            AND m.ziel_id = b.beitrag_id
                      )
                    ORDER BY t.abgesagt_am DESC;
                    """,
                    new { KontoId = kontoId, Schwelle = schwelle },
                    cancellationToken: cancellationToken))).AsList();
            if (treffer.Count > 0)
            {
                absagen.Add(new BenachrichtigungZeile(
                    "absage", treffer.Count, "Termin abgesagt", treffer[0].AbgesagtAm));
            }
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

        var gesamt = nachrichten.Sum(z => z.Anzahl) + anfragen.Sum(z => z.Anzahl)
            + antworten.Sum(z => z.Anzahl) + erinnerungen.Sum(z => z.Anzahl)
            + absagen.Sum(z => z.Anzahl) + neuigkeiten.Sum(z => z.Anzahl);
        return new BenachrichtigungListe(
            stand.BenachrichtigungenGesehenAm, nachrichten, anfragen, antworten, erinnerungen,
            absagen, neuigkeiten, gesamt);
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
