using static Dienstplanung.Core.Planungsservice;

namespace Dienstplanung.Core;

public static class Datenpruefung
{
    public static void Pruefen(Planungsdaten d)
    {
        Fordere(d.Version == 1, "Die Datei verwendet eine unbekannte Datenversion.");
        var ids = d.Personal.Select(p => p.Id).ToHashSet();
        var qualis = d.Qualifikationen.Select(q => q.Id).ToHashSet();
        var arten = d.Arten.Select(a => a.Id).ToHashSet();
        Fordere(ids.Count == d.Personal.Count && qualis.Count == d.Qualifikationen.Count && arten.Count == d.Arten.Count,
            "Doppelte Kennung in den Stammdaten.");
        var nummern = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var q in d.Qualifikationen)
            Fordere(!string.IsNullOrWhiteSpace(q.Name) && Enum.IsDefined(q.Typ) &&
                (q.Typ != Qualifikationstyp.Unterweisungsgebunden || q.Monate is >= 1 and <= 1200),
                "Qualifikation benötigt einen Namen und ein gültiges Unterweisungsintervall (1–1200 Monate).");
        foreach (var p in d.Personal)
        {
            Fordere(nummern.Add(p.Personalnummer.Trim()), $"Personalnummer {p.Personalnummer} ist bereits vergeben.");
            Fordere(!string.IsNullOrWhiteSpace(p.Personalnummer) && !string.IsNullOrWhiteSpace(p.Vorname) &&
                !string.IsNullOrWhiteSpace(p.Nachname) && p.Eintritt.Year >= 1900 && p.HatGueltigeWochenstunden(),
                $"Grunddaten von {p}: Name, Nummer, Eintritt und positive Wochenstunden sind erforderlich.");
            Fordere(p.Nachweise.All(n => qualis.Contains(n.Key) && n.Value.Year is >= 1900 and <= 9800),
                $"Ungültiger Qualifikationsnachweis bei {p}.");
        }
        foreach (var a in d.Arten)
        {
            var tag = new DateOnly(2000, 1, 1);
            Fordere(!string.IsNullOrWhiteSpace(a.Name) && a.Beginn != a.Ende && a.Pause >= 0 &&
                a.Pause < (a.Bis(tag) - a.Von(tag)).TotalMinutes, $"Schicht „{a.Name}“: Namen, Zeiten und Pause prüfen.");
            Fordere(a.Anforderungen.IsSubsetOf(qualis) && a.Vorlage.Length == 7 && a.Vorlage.All(n => n >= 0),
                $"Schicht „{a.Name}“: ungültiger Bedarf oder unbekannte Qualifikation.");
        }
        Fordere(d.Arten.Select(a => a.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == arten.Count &&
            d.Qualifikationen.Select(q => q.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == qualis.Count,
            "Die Bezeichnung dieser Art ist bereits vergeben.");
        foreach (var gruppe in d.Abwesenheiten.GroupBy(a => a.Person))
        {
            Abwesenheit? vorher = null;
            foreach (var a in gruppe.OrderBy(a => a.Von))
            {
                Fordere(ids.Contains(a.Person) && a.Von <= a.Bis && Enum.IsDefined(a.Art), "Abwesenheit: Person, Zeitraum oder Art ungültig.");
                if (vorher != null && vorher.Bis >= a.Von)
                    throw new Planungsfehler($"{d.Person(a.Person)} hat bereits eine Abwesenheit vom {vorher.Von:dd.MM.yyyy} bis {vorher.Bis:dd.MM.yyyy}; Überschneidung mit {a.Von:dd.MM.yyyy} bis {a.Bis:dd.MM.yyyy}.");
                vorher = a;
            }
        }
        Fordere(d.Wuensche.All(x => ids.Contains(x.Person) && (!x.Schichtart.HasValue || arten.Contains(x.Schichtart.Value))) &&
            d.Wuensche.DistinctBy(x => (x.Person, x.Tag)).Count() == d.Wuensche.Count, "Pro Person und Tag ist genau ein Wunsch möglich.");
        var r = d.Regeln;
        Fordere(r.Ruhezeit > 0 && r.Schichtstunden > 0 && r.Arbeitstage > 0 && r.Wochen > 0 &&
            r.Toleranz > 0 && r.Warnfrist > 0, "Alle sechs Regelparameter müssen positiv sein.");
        Fordere(d.Wochen.DistinctBy(w => w.Montag).Count() == d.Wochen.Count, "Planungswoche mehrfach vorhanden.");
        foreach (var w in d.Wochen)
        {
            Fordere(w.Montag.DayOfWeek == DayOfWeek.Monday && w.Montag.Year is >= 1900 and <= 9900 &&
                w.Schichten.DistinctBy(s => (s.Tag,s.Art)).Count() == w.Schichten.Count, "Wochenbeginn oder Schichtliste ungültig.");
            foreach (var s in w.Schichten)
                Fordere(arten.Contains(s.Art) && s.Tag >= w.Montag && s.Tag < w.Montag.AddDays(7) && s.Bedarf >= s.Besetzung.Count &&
                    s.Besetzung.All(z => ids.Contains(z.Person)) && s.Besetzung.DistinctBy(z => z.Person).Count() == s.Besetzung.Count &&
                    s.Ausfaelle.IsSubsetOf(ids) && s.Ersatzplaetze >= 0 && s.Ersatzplaetze <= s.Bedarf - s.Besetzung.Count,
                    $"Ungültige Besetzung oder Bedarf am {s.Tag:dd.MM.yyyy}.");
        }
    }
}
