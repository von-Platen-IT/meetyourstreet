namespace ItKuemmerer.MeetYourStreet.Data;

/// <summary>Eine Gruppe (MYS-13-06, datastructure.md § 59.4).</summary>
public sealed class GruppeEintrag
{
    public Guid GruppeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameNorm { get; set; } = string.Empty;
    public string Sichtbarkeit { get; set; } = string.Empty;
    public Guid ErstellerKontoId { get; set; }
    public Guid OrtId { get; set; }
    public DateTimeOffset AngelegtAm { get; set; }
    public DateTimeOffset? GeloeschtAm { get; set; }
}

/// <summary>Eine Mitgliedschaft in einer Gruppe (MYS-13-06, datastructure.md § 59.4).</summary>
public sealed class GruppeMitgliedEintrag
{
    public Guid GruppeId { get; set; }
    public Guid KontoId { get; set; }
    public string Rolle { get; set; } = string.Empty;
    public DateTimeOffset BeitrittAm { get; set; }
}

/// <summary>Eine Gruppe mit Mitgliederzahl und eigener Mitgliedschaft (Antwortfelder Teil B).</summary>
public sealed record GruppeZeile(
    Guid GruppeId,
    string Name,
    string Sichtbarkeit,
    Guid OrtId,
    int Mitgliederzahl,
    bool Mitglied);

/// <summary>Ein Mitglied einer Gruppe (ohne E-Mail, ohne Ortsangabe).</summary>
public sealed record GruppeMitgliedZeile(
    Guid KontoId,
    string? Anzeigename,
    string Rolle,
    DateTimeOffset BeitrittAm);
