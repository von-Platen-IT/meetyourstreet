using Dapper;
using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

public sealed class KontoRepository
{
    private readonly MysDb _db;

    public KontoRepository(MysDb db)
    {
        _db = db;
    }

    /// <summary>
    /// Legt ein Konto an. Doppelte E-Mail wird abgewiesen (M02); ohne Ortswahl kein Abschluss (M02).
    /// Bei betriebsart = wirt bleibt passwort_hash leer.
    /// </summary>
    public async Task<Guid> AnlegenAsync(KontoEintrag konto)
    {
        if (!KontoRegeln.IstBetriebsart(konto.Betriebsart))
        {
            throw new ArgumentException("Unbekannte Betriebsart.", nameof(konto));
        }

        if (!KontoRegeln.IstZustand(konto.Zustand))
        {
            throw new ArgumentException("Unbekannter Zustand.", nameof(konto));
        }

        if (konto.ErstelltAm == default)
        {
            konto.ErstelltAm = DateTimeOffset.UtcNow;
        }

        if (konto.Zustand != KontoRegeln.ZustandGeloescht)
        {
            if (!KontoRegeln.DarfAbschliessen(konto.OrtId))
            {
                throw new InvalidOperationException("Ohne Ortswahl kein Abschluss (M02).");
            }

            if (string.IsNullOrWhiteSpace(konto.Anzeigename))
            {
                throw new ArgumentException("Anzeigename fehlt.", nameof(konto));
            }

            if (string.IsNullOrWhiteSpace(konto.SicherheitsStempel))
            {
                throw new ArgumentException("Sicherheitsstempel fehlt.", nameof(konto));
            }

            if (!KontoRegeln.IstOrtszugehoerigkeitStatus(konto.OrtszugehoerigkeitStatus))
            {
                throw new ArgumentException("Ortszugehoerigkeit-Status fehlt oder ist ungueltig.", nameof(konto));
            }
        }

        if (KontoRegeln.BrauchtPasswort(konto.Betriebsart))
        {
            if (string.IsNullOrWhiteSpace(konto.Email) || string.IsNullOrWhiteSpace(konto.PasswortHash))
            {
                throw new ArgumentException("Lokales Konto braucht E-Mail und Passwort-Hash.", nameof(konto));
            }

            konto.EmailNormalisiert = EmailNormalisierer.Normalisiere(konto.Email);
            konto.PasswortGeaendertAm ??= konto.ErstelltAm;
        }
        else
        {
            if (!string.IsNullOrEmpty(konto.PasswortHash))
            {
                throw new InvalidOperationException("Bei betriebsart = wirt bleibt passwort_hash leer.");
            }

            if (!string.IsNullOrWhiteSpace(konto.Email))
            {
                konto.EmailNormalisiert = EmailNormalisierer.Normalisiere(konto.Email);
            }
        }

        using var connection = _db.Oeffne();

        if (KontoRegeln.BrauchtPasswort(konto.Betriebsart) && !string.IsNullOrEmpty(konto.EmailNormalisiert))
        {
            var vorhanden = await connection.ExecuteScalarAsync<long>(
                "SELECT count(*) FROM konto WHERE betriebsart = 'eigenstaendig' AND email_normalisiert = @EmailNormalisiert;",
                new { konto.EmailNormalisiert });
            if (vorhanden > 0)
            {
                throw new InvalidOperationException("Doppelte E-Mail wird abgewiesen (M02).");
            }
        }

        return await connection.ExecuteScalarAsync<Guid>(
            """
            INSERT INTO konto (betriebsart, email, email_normalisiert, email_bestaetigt_am, anzeigename,
                               passwort_hash, passwort_geaendert_am, sicherheits_stempel, ort_id,
                               ortszugehoerigkeit_status, zustand, gesperrt_am, sperrgrund, geloescht_am,
                               erstellt_am, zuletzt_angemeldet_am)
            VALUES (@Betriebsart, @Email, @EmailNormalisiert, @EmailBestaetigtAm, @Anzeigename,
                    @PasswortHash, @PasswortGeaendertAm, @SicherheitsStempel, @OrtId,
                    @OrtszugehoerigkeitStatus, @Zustand, @GesperrtAm, @Sperrgrund, @GeloeschtAm,
                    @ErstelltAm, @ZuletztAngemeldetAm)
            RETURNING konto_id;
            """, konto);
    }

    public async Task<KontoEintrag?> LadenAsync(Guid kontoId)
    {
        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<KontoEintrag>(
            "SELECT * FROM konto WHERE konto_id = @KontoId;", new { KontoId = kontoId });
    }

    /// <summary>Laedt ein lokales Konto ueber die normalisierte E-Mail (Anmeldung).</summary>
    public async Task<KontoEintrag?> LadenNachEmailAsync(string email)
    {
        var normalisiert = EmailNormalisierer.Normalisiere(email);
        if (normalisiert.Length == 0)
        {
            return null;
        }

        return await LadenNachEmailNormalisiertAsync(normalisiert);
    }

    public async Task<KontoEintrag?> LadenNachEmailNormalisiertAsync(string emailNormalisiert)
    {
        if (string.IsNullOrWhiteSpace(emailNormalisiert))
        {
            return null;
        }

        using var connection = _db.Oeffne();
        return await connection.QuerySingleOrDefaultAsync<KontoEintrag>(
            """
            SELECT * FROM konto
            WHERE betriebsart = 'eigenstaendig' AND email_normalisiert = @EmailNormalisiert;
            """, new { EmailNormalisiert = emailNormalisiert });
    }

    public async Task SetzeZuletztAngemeldetAsync(Guid kontoId, DateTimeOffset zeitpunkt)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            "UPDATE konto SET zuletzt_angemeldet_am = @Zeitpunkt WHERE konto_id = @KontoId;",
            new { KontoId = kontoId, Zeitpunkt = zeitpunkt });
    }

    public async Task SetzeEmailBestaetigtAsync(Guid kontoId, DateTimeOffset zeitpunkt)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            "UPDATE konto SET email_bestaetigt_am = @Zeitpunkt WHERE konto_id = @KontoId;",
            new { KontoId = kontoId, Zeitpunkt = zeitpunkt });
    }

    public async Task AktualisierePasswortAsync(
        Guid kontoId,
        string passwortHash,
        string sicherheitsStempel,
        DateTimeOffset geaendertAm)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            UPDATE konto
            SET passwort_hash = @PasswortHash,
                sicherheits_stempel = @SicherheitsStempel,
                passwort_geaendert_am = @GeaendertAm
            WHERE konto_id = @KontoId;
            """, new
            {
                KontoId = kontoId,
                PasswortHash = passwortHash,
                SicherheitsStempel = sicherheitsStempel,
                GeaendertAm = geaendertAm
            });
    }

    public async Task AktualisiereAnzeigenameAsync(
        Guid kontoId,
        string anzeigename,
        CancellationToken cancellationToken = default)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE konto SET anzeigename = @Anzeigename WHERE konto_id = @KontoId;",
            new { KontoId = kontoId, Anzeigename = anzeigename },
            cancellationToken: cancellationToken));
    }

    public async Task AktualisiereOrtAsync(Guid kontoId, Guid ortId, string ortszugehoerigkeitStatus)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            UPDATE konto
            SET ort_id = @OrtId, ortszugehoerigkeit_status = @Status
            WHERE konto_id = @KontoId;
            """, new { KontoId = kontoId, OrtId = ortId, Status = ortszugehoerigkeitStatus });
    }

    public async Task SperrenAsync(Guid kontoId, string sperrgrund, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        await connection.ExecuteAsync(
            """
            UPDATE konto
            SET zustand = 'gesperrt', gesperrt_am = @Jetzt, sperrgrund = @Grund
            WHERE konto_id = @KontoId;
            """, new { KontoId = kontoId, Grund = sperrgrund, Jetzt = jetzt });
    }

    /// <summary>
    /// Kontoloeschung (datastructure.md Teil 2 § 14, § 20): personenbezogene Felder leeren,
    /// Sitzungen, Bestaetigungen, Rollen und externe Zuordnungen loeschen; konto_id bleibt
    /// pseudonym (KONTO-02). Keine Frist im Programm.
    /// </summary>
    public async Task<bool> LoeschenAsync(Guid kontoId, DateTimeOffset jetzt)
    {
        using var connection = _db.Oeffne();
        using var tx = connection.BeginTransaction();

        var betroffen = await connection.ExecuteAsync(
            """
            UPDATE konto
            SET zustand = 'geloescht',
                geloescht_am = @Jetzt,
                email = NULL,
                email_normalisiert = NULL,
                email_bestaetigt_am = NULL,
                anzeigename = NULL,
                passwort_hash = NULL,
                passwort_geaendert_am = NULL,
                sicherheits_stempel = NULL,
                ort_id = NULL,
                ortszugehoerigkeit_status = NULL,
                gesperrt_am = NULL,
                sperrgrund = NULL,
                zuletzt_angemeldet_am = NULL
            WHERE konto_id = @KontoId AND zustand <> 'geloescht';
            """, new { KontoId = kontoId, Jetzt = jetzt }, tx);

        await connection.ExecuteAsync(
            "DELETE FROM sitzung WHERE konto_id = @KontoId;", new { KontoId = kontoId }, tx);
        await connection.ExecuteAsync(
            "DELETE FROM konto_bestaetigung WHERE konto_id = @KontoId;", new { KontoId = kontoId }, tx);
        await connection.ExecuteAsync(
            "DELETE FROM konto_rolle WHERE konto_id = @KontoId;", new { KontoId = kontoId }, tx);
        await connection.ExecuteAsync(
            "DELETE FROM konto_extern WHERE konto_id = @KontoId;", new { KontoId = kontoId }, tx);
        await connection.ExecuteAsync(
            "DELETE FROM konto_voreinstellung WHERE konto_id = @KontoId;", new { KontoId = kontoId }, tx);

        tx.Commit();
        return betroffen > 0;
    }
}
