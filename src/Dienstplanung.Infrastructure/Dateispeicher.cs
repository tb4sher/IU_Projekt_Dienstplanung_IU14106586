using System.Text.Json;
using Dienstplanung.Core;

namespace Dienstplanung.Infrastructure;

public sealed class Dateispeicher : IDisposable
{
    private readonly FileStream sperre;
    private readonly string pfad;
    private readonly JsonSerializerOptions optionen = new() { WriteIndented = true };
    public Planungsdaten Stand { get; private set; } = new();

    public Dateispeicher(string ordner)
    {
        Directory.CreateDirectory(ordner);
        pfad = Path.Combine(ordner, "dienstplanung.json");
        sperre = new FileStream(Path.Combine(ordner, "sitzung.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            if (File.Exists(pfad))
            {
                using var quelle = File.OpenRead(pfad);
                Stand = JsonSerializer.Deserialize<Planungsdaten>(quelle) ?? throw new InvalidDataException();
                Datenpruefung.Pruefen(Stand);
            }
        }
        catch { sperre.Dispose(); throw; }
    }

    // Jede Aktion verändert eine Arbeitskopie. Erst nach dem erfolgreichen Dateitausch
    // wird diese Kopie zur Grundlage der nächsten Aktion und der Oberfläche.
    public void Aendern(Action<Planungsdaten> aktion)
    {
        var kopie = JsonSerializer.Deserialize<Planungsdaten>(JsonSerializer.SerializeToUtf8Bytes(Stand))!;
        aktion(kopie);
        Speichern(kopie);
    }

    public void Speichern(Planungsdaten neu)
    {
        Datenpruefung.Pruefen(neu);
        var temp = pfad + ".neu";
        try
        {
            using (var ausgabe = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(ausgabe, neu, optionen);
                ausgabe.Flush(true);
            }
            if (File.Exists(pfad)) File.Replace(temp, pfad, null);
            else File.Move(temp, pfad);
            Stand = neu;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void Dispose() => sperre.Dispose();
}
