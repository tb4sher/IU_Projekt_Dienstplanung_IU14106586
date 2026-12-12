using System.Globalization;
using System.Text;
using Dienstplanung.Core;

namespace Dienstplanung.Infrastructure;

public static class Planexport
{
    public static void Schreiben(string pfad, Planungsdaten d, Planungswoche w, DateOnly heute)
    {
        Planungsservice.Fordere(w.Abschluss.HasValue, "Nur abgeschlossene Wochen können exportiert werden.");
        var temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(pfad))!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var sw = new StreamWriter(temp,false,new UTF8Encoding(true)))
            {
                sw.WriteLine("Kalenderwoche;Erstellungsdatum;Tag;Schicht;Zugewiesene Personen");
                var tag = w.Montag.ToDateTime(TimeOnly.MinValue);
                foreach (var s in w.Schichten.Where(s => s.Bedarf > 0).OrderBy(s => d.Art(s.Art).Von(s.Tag)))
                {
                    var namen = string.Join(", ", s.Besetzung.Select(z => d.Person(z.Person)).Select(p => $"{p.Vorname} {p.Nachname}"));
                    sw.WriteLine($"{ISOWeek.GetYear(tag)}-W{ISOWeek.GetWeekOfYear(tag):00};{heute:yyyy-MM-dd};{s.Tag:yyyy-MM-dd};{Feld(d.Art(s.Art).Name)};{Feld(namen)}");
                }
            }
            File.Move(temp,pfad,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    private static string Feld(string wert)
    {
        var anfang = wert.TrimStart();
        if (anfang.Length > 0 && "=+-@".Contains(anfang[0])) wert = "'" + wert;
        return "\"" + wert.Replace("\"","\"\"") + "\"";
    }
}
