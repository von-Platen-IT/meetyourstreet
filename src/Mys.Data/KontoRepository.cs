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
}
