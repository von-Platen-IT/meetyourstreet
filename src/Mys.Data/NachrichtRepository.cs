using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Nachricht in einem Gespraech (datastructure.md Teil 4 § 39).</summary>
public sealed class NachrichtEintrag
{
    public Guid NachrichtId { get; set; }
    public Guid GespraechId { get; set; }
    public Guid AbsenderKontoId { get; set; }
    public string? Text { get; set; }
    public DateTimeOffset GesendetAm { get; set; }
    public DateTimeOffset? BearbeitetAm { get; set; }
    public DateTimeOffset? GeloeschtAm { get; set; }
    public string Zustand { get; set; } = PrivatRegeln.NachrichtGesendet;
    public string IdempotenzSchluessel { get; set; } = string.Empty;
    public int Sequenz { get; set; }
}

public enum NachrichtSendeStatus
{
    Neu,
    Wiederholt,
    Konflikt
}

public sealed record NachrichtSendeErgebnis(NachrichtSendeStatus Status, Guid NachrichtId, int Sequenz);

public sealed class NachrichtRepository
{
    private readonly MysDb _db;

    public NachrichtRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// E-MYS-22: vergibt die Sequenz als max(sequenz)+1 je Gespraech innerhalb derselben
    /// Transaktion. Derselbe Idempotenzschluessel liefert dieselbe Nachricht; abweichender
    /// Inhalt ist ein Konflikt.
    /// </summary>
    public async Task<NachrichtSendeErgebnis> SendenAsync(
        Guid gespraechId,
        Guid absenderKontoId,
        string text,
        string idempotenzSchluessel,
        DateTimeOffset jetzt)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text fehlt.", nameof(text));
        }

        if (string.IsNullOrWhiteSpace(idempotenzSchluessel))
        {
            throw new ArgumentException("Idempotenzschluessel fehlt.", nameof(idempotenzSchluessel));
        }

        using var connection = _db.Oeffne();
        using var transaction = connection.BeginTransaction();

        var vorhanden = await connection.QuerySingleOrDefaultAsync<NachrichtEintrag>(
            """
            SELECT * FROM nachricht
            WHERE absender_konto_id = @Absender AND idempotenz_schluessel = @Schluessel;
            """, new { Absender = absenderKontoId, Schluessel = idempotenzSchluessel }, transaction);

        if (vorhanden is not null)
        {
            if (vorhanden.GespraechId != gespraechId || vorhanden.Text != text)
            {
                transaction.Rollback();
                return new NachrichtSendeErgebnis(NachrichtSendeStatus.Konflikt, vorhanden.NachrichtId, vorhanden.Sequenz);
            }

            transaction.Rollback();
            return new NachrichtSendeErgebnis(NachrichtSendeStatus.Wiederholt, vorhanden.NachrichtId, vorhanden.Sequenz);
        }

        // Gespraech sperren, damit die Sequenzvergabe je Gespraech serialisiert ist.
        await connection.ExecuteScalarAsync<Guid?>(
            "SELECT gespraech_id FROM gespraech WHERE gespraech_id = @Id FOR UPDATE;",
            new { Id = gespraechId }, transaction);

        var sequenz = await connection.ExecuteScalarAsync<int>(
            "SELECT COALESCE(max(sequenz), 0) + 1 FROM nachricht WHERE gespraech_id = @Id;",
            new { Id = gespraechId }, transaction);

        var nachrichtId = await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO nachricht (gespraech_id, absender_konto_id, text, gesendet_am,
                                   zustand, idempotenz_schluessel, sequenz)
            VALUES (@GespraechId, @Absender, @Text, @Jetzt, @Zustand, @Schluessel, @Sequenz)
            RETURNING nachricht_id;
            """, new
        {
            GespraechId = gespraechId,
            Absender = absenderKontoId,
            Text = text,
            Jetzt = jetzt,
            Zustand = PrivatRegeln.NachrichtGesendet,
            Schluessel = idempotenzSchluessel,
            Sequenz = sequenz
        }, transaction);

        transaction.Commit();
        return new NachrichtSendeErgebnis(NachrichtSendeStatus.Neu, nachrichtId, sequenz);
    }

    public async Task<NachrichtEintrag?> LesenAsync(Guid nachrichtId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<NachrichtEintrag>(
            "SELECT * FROM nachricht WHERE nachricht_id = @Id;",
            new { Id = nachrichtId });
    }

    public async Task<bool> BearbeitenAsync(Guid nachrichtId, string text, DateTimeOffset jetzt)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text fehlt.", nameof(text));
        }

        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE nachricht
            SET text = @Text, zustand = @Zustand, bearbeitet_am = @Jetzt
            WHERE nachricht_id = @Id AND zustand IN ('gesendet', 'bearbeitet');
            """, new
        {
            Id = nachrichtId,
            Text = text,
            Zustand = PrivatRegeln.NachrichtBearbeitet,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    public async Task<bool> LoeschenAsync(Guid nachrichtId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        var geaendert = await connection.ExecuteAsync(
            """
            UPDATE nachricht
            SET zustand = @Zustand, text = NULL, geloescht_am = @Jetzt
            WHERE nachricht_id = @Id AND zustand <> 'geloescht';
            """, new
        {
            Id = nachrichtId,
            Zustand = PrivatRegeln.NachrichtGeloescht,
            Jetzt = jetzt
        });
        return geaendert > 0;
    }

    /// <summary>
    /// M26: Eine aktive Moderationsentscheidung ausblenden zu einer entschiedenen Meldung mit
    /// ziel_art = 'nachricht' blendet den Text beim Lesen aus (Platzhalter, Sequenz bleibt).
    /// </summary>
    private const string Ausblendung = """
        EXISTS (
            SELECT 1 FROM meldung m
            JOIN moderationsentscheidung me ON me.meldung_id = m.meldung_id
            WHERE m.ziel_art = 'nachricht'
              AND m.ziel_id = nachricht.nachricht_id
              AND m.zustand = 'entschieden'
              AND me.entscheidung = 'ausblenden'
              AND me.gueltig_bis IS NULL
        )
        """;

    private const string LesendeSpalten = """
        nachricht_id, gespraech_id, absender_konto_id,
        CASE WHEN {0} THEN NULL ELSE text END AS text,
        gesendet_am, bearbeitet_am, geloescht_am,
        CASE WHEN {0} THEN 'geloescht' ELSE zustand END AS zustand,
        idempotenz_schluessel, sequenz
        """;

    /// <summary>Vorwaerts: neuere Nachrichten nach der letzten bekannten Sequenz.</summary>
    public async Task<IReadOnlyList<NachrichtEintrag>> NachholenAsync(Guid gespraechId, int nachSequenz, int limit)
    {
        using var connection = _db.Oeffne();
        var spalten = string.Format(LesendeSpalten, Ausblendung);
        var liste = await connection.QueryAsync<NachrichtEintrag>(
            $"""
            SELECT {spalten} FROM nachricht
            WHERE gespraech_id = @GespraechId AND sequenz > @NachSequenz
            ORDER BY sequenz ASC
            LIMIT @Limit;
            """, new { GespraechId = gespraechId, NachSequenz = nachSequenz, Limit = limit });
        return liste.ToList();
    }

    /// <summary>Rueckwaerts: aeltere Nachrichten vor der ersten bekannten Sequenz, absteigend.</summary>
    public async Task<IReadOnlyList<NachrichtEintrag>> VerlaufAsync(Guid gespraechId, int? vorSequenz, int limit)
    {
        using var connection = _db.Oeffne();
        var spalten = string.Format(LesendeSpalten, Ausblendung);
        var liste = await connection.QueryAsync<NachrichtEintrag>(
            $"""
            SELECT {spalten} FROM nachricht
            WHERE gespraech_id = @GespraechId
              AND (@VorSequenz IS NULL OR sequenz < @VorSequenz)
            ORDER BY sequenz DESC
            LIMIT @Limit;
            """, new { GespraechId = gespraechId, VorSequenz = vorSequenz, Limit = limit });
        return liste.ToList();
    }

    /// <summary>Neuabgleich eines geladenen Ausschnitts (Aenderungen und Loeschungen).</summary>
    public async Task<IReadOnlyList<NachrichtEintrag>> AusschnittAsync(Guid gespraechId, int vonSequenz, int bisSequenz)
    {
        using var connection = _db.Oeffne();
        var spalten = string.Format(LesendeSpalten, Ausblendung);
        var liste = await connection.QueryAsync<NachrichtEintrag>(
            $"""
            SELECT {spalten} FROM nachricht
            WHERE gespraech_id = @GespraechId AND sequenz BETWEEN @Von AND @Bis
            ORDER BY sequenz ASC;
            """, new { GespraechId = gespraechId, Von = vonSequenz, Bis = bisSequenz });
        return liste.ToList();
    }
}
