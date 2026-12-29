namespace ItKuemmerer.MeetYourStreet.Core;

/// <summary>
/// Versandnaht (KONTO-04, docs/entscheidungen.md). Der Kern gibt den Klartext-Token
/// genau einmal an diese Naht zurueck. In diesem Paket gibt es keinen echten Versand.
/// </summary>
public sealed record VersandAuftrag(string Zweck, string? Empfaenger, string Token);

public interface IVersandNaht
{
    Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default);
}

public sealed record RegistrierungAuftrag(string Email, string Passwort, string Anzeigename, Guid? OrtId);

public sealed record RegistrierungErgebnis(Guid KontoId, Guid BestaetigungId);

public sealed record AnmeldungAuftrag(
    string Email,
    string Passwort,
    string? GeraeteKennungRoh = null,
    DateTimeOffset? GueltigBis = null);

public sealed record AnmeldungErgebnis(
    Guid KontoId,
    Guid SitzungId,
    string Sitzungsschluessel,
    DateTimeOffset GueltigBis);

public sealed record WohnortwechselAuftrag(Guid KontoId, Guid NeueOrtId, string? Weg = null);

public sealed record WohnortwechselErgebnis(Guid KontoId, Guid BestaetigungId);

/// <summary>Eigenes Konto samt Ortsname (E-MYS-56); fehlender Ort ergibt null-Werte.</summary>
public sealed record KontoLesenErgebnis(
    Guid KontoId,
    string? Anzeigename,
    Guid? OrtId,
    string? Ort,
    string? OrtszugehoerigkeitStatus,
    string Zustand,
    Guid? OrtsbestaetigungId = null);

/// <summary>
/// Fachliche Ablaeufe aus datastructure.md Teil 2 § 20. Die Datenhaltung implementiert
/// diese Schnittstelle des Kerns (V2).
/// </summary>
public interface IKontoAblaeufe
{
    Task<RegistrierungErgebnis> RegistrierungAbschliessenAsync(
        RegistrierungAuftrag auftrag,
        CancellationToken cancellationToken = default);

    /// <summary>Liefert null bei falschem Passwort, gesperrtem oder geloeschtem Konto.</summary>
    Task<AnmeldungErgebnis?> AnmeldenAsync(
        AnmeldungAuftrag auftrag,
        CancellationToken cancellationToken = default);

    Task<bool> EmailBestaetigenAsync(string token, CancellationToken cancellationToken = default);

    Task<Guid> PasswortResetAnfordernAsync(Guid kontoId, CancellationToken cancellationToken = default);

    Task<bool> PasswortResetAbschliessenAsync(
        string token,
        string neuesPasswort,
        CancellationToken cancellationToken = default);

    Task<WohnortwechselErgebnis> WohnortWechselnAsync(
        WohnortwechselAuftrag auftrag,
        CancellationToken cancellationToken = default);

    /// <summary>Bestaetigt die Ortszugehoerigkeit nur fuer die passende ort_id (Gegenbeispiel 9).</summary>
    Task<bool> OrtszugehoerigkeitBestaetigenAsync(
        Guid bestaetigungId,
        Guid ortId,
        CancellationToken cancellationToken = default);

    Task SperrenAsync(Guid kontoId, string sperrgrund, CancellationToken cancellationToken = default);

    Task<bool> LoeschenAsync(Guid kontoId, CancellationToken cancellationToken = default);

    /// <summary>Liest das eigene Konto samt Ortsname (E-MYS-56); null, wenn es nicht besteht.</summary>
    Task<KontoLesenErgebnis?> KontoLesenAsync(Guid kontoId, CancellationToken cancellationToken = default);

    Task<bool> AbmeldenAsync(Guid sitzungId, CancellationToken cancellationToken = default);

    Task<int> AlleAbmeldenAsync(Guid kontoId, CancellationToken cancellationToken = default);
}
