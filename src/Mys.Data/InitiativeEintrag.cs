using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Initiative (datastructure.md Teil 4 § 40; M33, M37).</summary>
public sealed class InitiativeEintrag
{
    public Guid InitiativeId { get; set; }
    public Guid UrsprungBeitragId { get; set; }
    public string Titel { get; set; } = string.Empty;
    public string Ziel { get; set; } = string.Empty;
    public string Zustand { get; set; } = InitiativeRegeln.ZustandAktiv;
    public Guid LeitungKontoId { get; set; }
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? AbgeschlossenAm { get; set; }
    public DateTimeOffset? GeschlossenAm { get; set; }
    public Guid? ErgebnisBeitragId { get; set; }
}

/// <summary>Mitgliedschaft in einer Initiative (datastructure.md Teil 4 § 40).</summary>
public sealed class InitiativeMitgliedEintrag
{
    public Guid InitiativeId { get; set; }
    public Guid KontoId { get; set; }
    public string Rolle { get; set; } = InitiativeRegeln.RolleMitglied;
    public DateTimeOffset GueltigVon { get; set; }
    public DateTimeOffset? GueltigBis { get; set; }
    public DateTimeOffset? AusgetretenAm { get; set; }
    public DateTimeOffset BeitrittAm { get; set; }
}
