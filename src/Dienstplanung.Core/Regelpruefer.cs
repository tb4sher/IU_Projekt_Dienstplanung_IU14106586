namespace Dienstplanung.Core;

public static class Regelpruefer
{
    public static bool Uebersteuerbar(string regel) => regel is "GR-01" or "GR-05" or "GR-06" or "GR-07";

    public static List<Konflikt> HarteRegeln(Planungsdaten d, Schicht s, Mitarbeiter p) =>
        HarteRegeln(d, s, p, null);

    private static List<Konflikt> HarteRegeln(Planungsdaten d, Schicht s, Mitarbeiter p, Zuweisung? freigabe)
    {
        var treffer = new List<Konflikt>();
        void Melden(string regel, string text) => treffer.Add(new("Hart", regel, text, s, p.Id));
        var art = d.Art(s.Art);
        var von = art.Von(s.Tag);
        var bis = art.Bis(s.Tag);
        var letzterTag = DateOnly.FromDateTime(bis.AddTicks(-1));
        // Niemals einen unbekannten früheren Status aus dem heutigen Stammdatensatz ableiten.
        var artAktiv = freigabe is null ? art.Aktiv : freigabe.ArtAktivBeiFreigabe;
        var personAktiv = freigabe is null ? p.Aktiv : freigabe.AktivBeiFreigabe;
        if (artAktiv == false) Melden("GR-17", "Schichtart ist deaktiviert.");
        if (personAktiv == false || !p.HatGueltigeWochenstunden() || p.Eintritt > s.Tag)
            Melden("GR-08", "Person ist am Schichtbeginn nicht planbar.");
        foreach (var id in art.Anforderungen)
        {
            var q = d.Qualifikationen.Single(x => x.Id == id);
            if (!p.Nachweise.TryGetValue(id, out var datum) || q.Frist(datum) < letzterTag ||
                (q.Typ == Qualifikationstyp.Unterweisungsgebunden && datum > s.Tag))
                Melden("GR-01", $"Nachweis „{q.Name}“ fehlt oder gilt nicht während der ganzen Schicht.");
        }
        if (s.Ausfaelle.Contains(p.Id) || d.Abwesenheiten.Any(a => a.Person == p.Id && a.Von <= letzterTag && a.Bis >= s.Tag))
            Melden("GR-03", "Person ist abwesend oder für diese Schicht ausgefallen.");
        var weitere = d.Wochen.SelectMany(w => w.Schichten)
            .Where(x => x != s && x.Besetzung.Any(z => z.Person == p.Id)).ToList();
        if (weitere.Any(x => x.Tag == s.Tag))
            Melden("GR-04", "Bereits einer anderen Schicht mit diesem Startdatum zugewiesen.");
        if ((decimal)(bis - von).TotalMinutes - art.Pause > d.Regeln.Schichtstunden * 60)
            Melden("GR-06", "Nettoarbeitszeit dieser Schicht überschreitet den Höchstwert.");
        foreach (var andere in weitere)
        {
            var typ = d.Art(andere.Art);
            var start = typ.Von(andere.Tag);
            var abstand = start < von ? von - typ.Bis(andere.Tag) : start - bis;
            if ((decimal)abstand.TotalMinutes < d.Regeln.Ruhezeit * 60)
            {
                Melden("GR-05", $"Ruhezeit zur Schicht am {andere.Tag:dd.MM.yyyy} unterschritten.");
                break;
            }
        }
        // Beide Richtungen zählen, damit eine manuelle Einfügung zwischen zwei Blöcken korrekt bleibt.
        var tage = weitere.Select(x => x.Tag.DayNumber).ToHashSet();
        int links = s.Tag.DayNumber, rechts = links;
        while (tage.Contains(links - 1)) links--;
        while (tage.Contains(rechts + 1)) rechts++;
        if (rechts - links + 1 > d.Regeln.Arbeitstage)
            Melden("GR-07", "Zu viele Arbeitstage in Folge.");
        return treffer;
    }

    public static List<Anteil> Verteilung(Planungsdaten d, Planungswoche w, bool entwurf, DateOnly? stichtag = null)
    {
        var von = w.Montag.DayNumber - 7L * (d.Regeln.Wochen - 1);
        var stand = stichtag ?? w.Montag.AddDays(6);
        var personen = d.Personal.Where(p => p.Aktiv && p.Wochenstunden > 0 && p.Eintritt <= stand).ToList();
        var summe = personen.Sum(p => p.Wochenstunden);
        var belegung = d.Wochen.Where(x => x.Montag.DayNumber >= von && x.Montag <= w.Montag &&
                (x.Abschluss.HasValue || (entwurf && x == w)))
            .SelectMany(x => x.Schichten).Where(s => d.Art(s.Art).Ausgleich)
            .SelectMany(s => s.Besetzung).ToList();
        var zahlen = belegung.CountBy(z => z.Person).ToDictionary();
        return personen.Select(p => new Anteil(p, zahlen.GetValueOrDefault(p.Id), belegung.Count * p.Wochenstunden / summe)).ToList();
    }

    private static int Wunschwert(Planungsdaten d, Schicht s, Guid person)
    {
        var w = d.Wuensche.FirstOrDefault(x => x.Person == person && x.Tag == s.Tag);
        return w is null ? 0 : w.Schichtart == s.Art ? 1 : -1;
    }

    public static List<Kandidat> Kandidaten(Planungsdaten d, Planungswoche w, Schicht s, bool manuell)
    {
        var anteile = d.Art(s.Art).Ausgleich ? Verteilung(d, w, true, s.Tag).ToDictionary(x => x.Person.Id) : null;
        var liste = new List<Kandidat>();
        foreach (var p in d.Personal.Where(p => !s.Besetzung.Any(z => z.Person == p.Id)))
        {
            var hart = HarteRegeln(d, s, p);
            if (hart.Any(x => !manuell || !Uebersteuerbar(x.Regel))) continue;
            liste.Add(new(p, hart.Select(x => $"{x.Regel} {x.Meldung}").ToArray(),
                anteile?.GetValueOrDefault(p.Id)?.Rueckstand ?? 0, Wunschwert(d, s, p.Id)));
        }
        return liste.OrderBy(k => k.Hinweise.Length > 0).ThenByDescending(k => k.Rueckstand)
            .ThenByDescending(k => k.Wunschwert).ThenBy(k => k.Person.Personalnummer, StringComparer.Ordinal).ToList();
    }

    public static List<Konflikt> Bericht(Planungsdaten d, Planungswoche w)
    {
        var ergebnis = new List<Konflikt>();
        foreach (var s in w.Schichten)
        {
            int offen = s.Bedarf - s.Besetzung.Count;
            if (offen > 0) ergebnis.Add(new("Bedarf", "Offen", $"{offen} Platz/Plätze frei.", s, null));
            foreach (var z in s.Besetzung)
            {
                var person = d.Person(z.Person);
                ergebnis.AddRange(HarteRegeln(d, s, person, w.Abschluss.HasValue ? z : null));
                if (z.Uebersteuert) ergebnis.Add(new("Übersteuerung", "GR-16", "Manuell bestätigt.", s, z.Person));
                if (Wunschwert(d, s, z.Person) < 0)
                    ergebnis.Add(new("Weich", "GR-10", "Zuweisung weicht vom Tageswunsch ab.", s, z.Person));
            }
        }
        foreach (var wunsch in d.Wuensche.Where(x => x.Schichtart.HasValue && x.Tag >= w.Montag && x.Tag <= w.Montag.AddDays(6)))
        {
            if (!w.Schichten.Any(s => s.Tag == wunsch.Tag && s.Besetzung.Any(z => z.Person == wunsch.Person)))
                ergebnis.Add(new("Weich", "GR-10", $"Wunschschicht am {wunsch.Tag:dd.MM.} nicht zugewiesen.", null, wunsch.Person));
        }
        foreach (var a in Verteilung(d, w, true).Where(a => Math.Abs(a.Rueckstand) > d.Regeln.Toleranz))
            ergebnis.Add(new("Weich", "GR-09", $"Soll {a.Soll:0.##}, zugewiesen {a.Ist}.", null, a.Person.Id));
        return ergebnis;
    }
}
