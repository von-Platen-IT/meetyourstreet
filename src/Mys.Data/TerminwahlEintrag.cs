namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Interne Terminwahl einer Initiative (datastructure.md Teil 4 § 42; M36).</summary>
public sealed record TerminwahlEintrag
{
    public Guid TerminwahlId { get; set; }
    public Guid InitiativeId { get; set; }
    public string Zustand { get; set; } = "offen";
    public DateTimeOffset ErstelltAm { get; set; }
    public DateTimeOffset? BestaetigtAm { get; set; }
    public Guid? GewaehlterVorschlagId { get; set; }
}

/// <summary>Vorschlag einer Terminwahl (datastructure.md Teil 4 § 42; M36).</summary>
public sealed record TerminwahlVorschlagEintrag
{
    public Guid VorschlagId { get; set; }
    public Guid TerminwahlId { get; set; }
    public DateTimeOffset BeginnAm { get; set; }
    public DateTimeOffset EndeAm { get; set; }
    public string Zeitzone { get; set; } = string.Empty;
    public DateTimeOffset ErstelltAm { get; set; }
}

/// <summary>Stimme zu einem Vorschlag (datastructure.md Teil 4 § 42; M36).</summary>
public sealed record TerminwahlStimmeEintrag
{
    public Guid VorschlagId { get; set; }
    public Guid KontoId { get; set; }
    public string Stimme { get; set; } = string.Empty;
    public DateTimeOffset GestimmtAm { get; set; }
    public DateTimeOffset? GeaendertAm { get; set; }
}

/// <summary>Getrennte Freigabe eines oeffentlichen Termins (datastructure.md Teil 4 § 42; M36).</summary>
public sealed record TerminwahlFreigabeEintrag
{
    public Guid FreigabeId { get; set; }
    public Guid TerminwahlId { get; set; }
    public Guid TerminId { get; set; }
    public DateTimeOffset FreigegebenAm { get; set; }
    public Guid FreigegebenVonKontoId { get; set; }
    public DateTimeOffset VorschauBestaetigtAm { get; set; }
}

/// <summary>Interne Summe je Vorschlag (datastructure.md Teil 4 § 42, § 46; M36).</summary>
public sealed record TerminwahlSummeEintrag
{
    public Guid VorschlagId { get; set; }
    public int Ja { get; set; }
    public int Nein { get; set; }
}
