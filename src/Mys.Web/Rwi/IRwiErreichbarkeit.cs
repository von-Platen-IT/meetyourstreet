namespace ItKuemmerer.MeetYourStreet.Web.Rwi;

/// <summary>
/// Leichte Erreichbarkeitspruefung des RWI fuer den Zustand im Kopf (M01; E-MYS-54).
/// Bewusst getrennt von <see cref="ItKuemmerer.MeetYourStreet.Core.Rwi.IRwiZugriff"/>.
/// </summary>
public interface IRwiErreichbarkeit
{
    Task<bool> IstErreichbarAsync(CancellationToken cancellationToken = default);
}
