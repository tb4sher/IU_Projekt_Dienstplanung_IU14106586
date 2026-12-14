namespace Dienstplanung.Core;

public static class Planungsservice
{
    public static void Fordere(bool bedingung, string meldung)
    {
        if (!bedingung) throw new Planungsfehler(meldung);
    }

    public static Planungswoche Anlegen(Planungsdaten d, DateOnly tag, DateOnly heute)
    {
        var montag = Planungswoche.Wochenbeginn(tag);
        Fordere(montag.Year is >= 1900 and <= 9900 && montag.AddDays(6) >= heute, "Diese Woche liegt außerhalb des bearbeitbaren Zeitraums.");
        Fordere(!d.Wochen.Any(w => w.Montag == montag), "Diese Planungswoche besteht bereits.");
        var w = new Planungswoche { Montag = montag };
        for (int i = 0; i < 7; i++)
            foreach (var a in d.Arten.Where(a => a.Aktiv))
                w.Schichten.Add(new() { Tag = montag.AddDays(i), Art = a.Id, Bedarf = a.Vorlage[i] });
        d.Wochen.Add(w);
        return w;
    }

    public static void Aenderbar(Planungswoche w, DateOnly heute, bool ausfall = false)
    {
        Fordere(w.Montag.AddDays(6) >= heute, "Diese vergangene Woche ist gesperrt.");
        Fordere(ausfall || !w.Abschluss.HasValue, "Dieser Plan ist bereits abgeschlossen.");
    }

    public static void Erzeugen(Planungsdaten d, Planungswoche w, DateOnly heute, bool ersetzen)
    {
        Aenderbar(w, heute);
        Fordere(w.Schichten.Any(s => s.Bedarf > 0), "Für diese Woche ist kein Personalbedarf hinterlegt.");
        Fordere(ersetzen || !w.Schichten.Any(s => s.Besetzung.Count > 0), "Das Ersetzen vorhandener Zuweisungen muss bestätigt werden.");
        foreach (var s in w.Schichten) s.Besetzung.Clear();
        foreach (var s in w.Schichten.Where(s => s.Bedarf > 0).OrderBy(s => d.Art(s.Art).Von(s.Tag)).ThenBy(s => d.Art(s.Art).Name, StringComparer.Ordinal))
        {
            while (s.Besetzung.Count < s.Bedarf)
            {
                var bester = Regelpruefer.Kandidaten(d, w, s, false).FirstOrDefault();
                if (bester == null) break;
                s.Besetzung.Add(new(bester.Person.Id, false));
            }
        }
    }

    public static void Zuweisen(Planungsdaten d, Planungswoche w, Schicht s, Guid person, DateOnly heute, bool bestaetigt)
    {
        Aenderbar(w, heute, s.Ausfaelle.Count > 0 && s.Ersatzplaetze > 0);
        Fordere(s.Bedarf > s.Besetzung.Count, "Die Schicht ist vollständig besetzt.");
        var k = Regelpruefer.Kandidaten(d, w, s, true).SingleOrDefault(k => k.Person.Id == person);
        Fordere(k != null, "Diese Person steht für die Schicht nicht zur Verfügung.");
        bool overrideNoetig = k!.Hinweise.Length != 0;
        Fordere(!overrideNoetig || bestaetigt, "Regelübersteuerung muss ausdrücklich bestätigt werden.");
        var zuweisung = new Zuweisung(person, overrideNoetig);
        s.Besetzung.Add(w.Abschluss.HasValue ? Freigeben(d, s, zuweisung) : zuweisung);
        if (w.Abschluss.HasValue) s.Ersatzplaetze--;
    }

    public static void Entfernen(Planungswoche w, Schicht s, Guid person, DateOnly heute, bool ausfall)
    {
        Aenderbar(w, heute, ausfall);
        Fordere(s.Besetzung.RemoveAll(z => z.Person == person) == 1, "Zuweisung nicht gefunden.");
        if (ausfall)
        {
            s.Ausfaelle.Add(person);
            if (w.Abschluss.HasValue) s.Ersatzplaetze++;
        }
    }

    private static Zuweisung Freigeben(Planungsdaten d, Schicht s, Zuweisung z) => z with
    {
        AktivBeiFreigabe = d.Person(z.Person).Aktiv,
        ArtAktivBeiFreigabe = d.Art(s.Art).Aktiv
    };

    public static void Abschliessen(Planungsdaten d, Planungswoche w, DateOnly heute, bool bestaetigt)
    {
        Aenderbar(w, heute);
        Fordere(bestaetigt, "Bitte Abschluss ausdrücklich bestätigen.");
        foreach (var schicht in w.Schichten)
        {
            for (int i = 0; i < schicht.Besetzung.Count; i++)
            {
                schicht.Besetzung[i] = Freigeben(d, schicht, schicht.Besetzung[i]);
            }
        }
        w.Abschluss = heute;
    }
}
