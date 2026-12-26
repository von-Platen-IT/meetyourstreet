using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Zaehlwerte eines Abgleichlaufs (WP-05 Teil 5, datastructure.md § 32).</summary>
public sealed record AbgleichErgebnis(int Widerrufen, int Indexiert, int Veroeffentlicht, int Offen);

/// <summary>
/// Abgleichlauf und Wiederanlauf: holt ausstehende Widerrufe und offene Veroeffentlichungen nach
/// (datastructure.md § 32, E-MYS-17, E-MYS-18). Spricht ausschliesslich ueber die vorhandenen
/// Methoden von BeitragAblaeufe (V3/V4) und ist wiederholbar.
/// </summary>
public sealed class BeitragAbgleich
{
    /// <summary>Obergrenze je Lauf und Abfrage (Vorschlag 200).</summary>
    public const int Obergrenze = 200;

    private readonly BeitragRepository _beitraege;
    private readonly BeitragAblaeufe _ablaeufe;

    public BeitragAbgleich(BeitragRepository beitraege, BeitragAblaeufe ablaeufe)
    {
        _beitraege = beitraege;
        _ablaeufe = ablaeufe;
    }

    /// <summary>
    /// Zuerst die Widerrufe nachholen, danach die Veroeffentlichungen. Ein Beitrag mit
    /// nicht_indexiert/fehlgeschlagen wird indexiert und, wenn danach indexiert gilt,
    /// veroeffentlicht. Entwurf, widerrufen und geloescht werden nie fortgesetzt.
    /// </summary>
    public async Task<AbgleichErgebnis> AbgleichenAsync(CancellationToken cancellationToken = default)
    {
        var widerrufen = 0;
        var indexiert = 0;
        var veroeffentlicht = 0;

        var widerrufe = await _beitraege.AusstehendeWiderrufeAsync(Obergrenze);
        foreach (var beitragId in widerrufe)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await _ablaeufe.WiderrufenAsync(beitragId, cancellationToken))
            {
                widerrufen++;
            }
        }

        var offene = await _beitraege.OffeneVeroeffentlichungenAsync(Obergrenze);
        foreach (var beitragId in offene)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var beitrag = await _beitraege.LesenAsync(beitragId);
            if (beitrag is null)
            {
                continue;
            }

            if (beitrag.VeroeffentlichungsStatus is BeitragRegeln.VeroeffentlichungsStatusNichtIndexiert
                or BeitragRegeln.VeroeffentlichungsStatusFehlgeschlagen)
            {
                if (await _ablaeufe.IndexierenAsync(beitragId, cancellationToken))
                {
                    indexiert++;
                }

                beitrag = await _beitraege.LesenAsync(beitragId);
                if (beitrag is null)
                {
                    continue;
                }
            }

            if (beitrag.VeroeffentlichungsStatus == BeitragRegeln.VeroeffentlichungsStatusIndexiert)
            {
                if (await _ablaeufe.VeroeffentlichenAsync(beitragId))
                {
                    var nachher = await _beitraege.LesenAsync(beitragId);
                    if (nachher is not null
                        && nachher.Zustand == BeitragRegeln.ZustandVeroeffentlicht
                        && nachher.VeroeffentlichungsStatus == BeitragRegeln.VeroeffentlichungsStatusVeroeffentlicht)
                    {
                        veroeffentlicht++;
                    }
                }
            }
        }

        var offen = (await _beitraege.AusstehendeWiderrufeAsync(Obergrenze)).Count
            + (await _beitraege.OffeneVeroeffentlichungenAsync(Obergrenze)).Count;

        return new AbgleichErgebnis(widerrufen, indexiert, veroeffentlicht, offen);
    }
}
