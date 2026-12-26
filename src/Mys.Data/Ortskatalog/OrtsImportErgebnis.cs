namespace ItKuemmerer.MeetYourStreet.Data.Ortskatalog;

/// <summary>Zahlen eines Importlaufs fuer das Protokoll.</summary>
public sealed class OrtsImportErgebnis
{
    public string Land { get; set; } = string.Empty;
    public int DumpZeilen { get; set; }
    public int ZipZeilen { get; set; }
    public int NeueOrte { get; set; }
    public int AktualisierteOrte { get; set; }
    public int NeueOrtQuellen { get; set; }
    public int MehrdeutigeDumpZeilen { get; set; }
    public int DeaktivierteOrte { get; set; }
    public int NeueOrtPlz { get; set; }
    public int AktualisierteOrtPlz { get; set; }
    public int AutomatischeOrtPlz { get; set; }
    public int OffeneOrtPlz { get; set; }
    public int DeaktivierteOrtPlz { get; set; }
    public int NachbarZeilen { get; set; }
    public TimeSpan Dauer { get; set; }
}
