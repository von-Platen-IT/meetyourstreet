namespace ItKuemmerer.MeetYourStreet.Data.Umzug;

/// <summary>
/// Eine Zeile der Weiterleitungstabelle (datastructure.md § 50, README § 5.6, E22):
/// alte Ortsadresse eines oeffentlichen Objekts -> neue Adresse und neue RWI-Kennung.
/// </summary>
public sealed class WeiterleitungEintrag
{
    public string AlteAdresse { get; set; } = string.Empty;
    public string NeueAdresse { get; set; } = string.Empty;
    public string? NeueKennung { get; set; }
    public Guid? BeitragId { get; set; }
    public DateTimeOffset AngelegtAm { get; set; }
}
