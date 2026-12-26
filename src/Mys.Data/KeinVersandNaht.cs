using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>
/// Standard-Versandnaht ohne echten Versand (KONTO-04). Der Klartext-Token wird
/// entgegengenommen und verworfen; ein SMTP-Zugang folgt erst im Betrieb (WP-09).
/// </summary>
public sealed class KeinVersandNaht : IVersandNaht
{
    public Task SendeAsync(VersandAuftrag auftrag, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
