namespace Dienstplanung.Core;

public static class Beispieldaten
{
    public static Planungsdaten Erstellen(DateOnly heute, int anzahl = 25)
    {
        var d = new Planungsdaten();
        var mo = Planungswoche.Wochenbeginn(heute);
        var fahr = new Qualifikationsart { Name = "Fahrberechtigung", Typ = Qualifikationstyp.Befristet };
        var einw = new Qualifikationsart { Name = "Depoteinweisung" };
        var sicher = new Qualifikationsart { Name = "Sicherheitsunterweisung", Typ = Qualifikationstyp.Unterweisungsgebunden };
        d.Qualifikationen.AddRange([fahr, einw, sicher]);
        string[] namen = ["Alster", "Bach", "Berg", "Blume", "Born", "Busch", "Dahl", "Eck", "Feld", "Fink",
            "Forst", "Garten", "Hain", "Heide", "Hof", "Kern", "Linde", "Moor", "Nord", "Rain", "See", "Stein", "Tal", "Wald", "West"];
        for (int i = 0; i < anzahl; i++)
        {
            var p = new Mitarbeiter { Personalnummer = $"D{i+1:000}", Vorname = i % 2 == 0 ? "Alex" : "Kim",
                Nachname = namen[i % namen.Length], Eintritt = mo.AddYears(-2), Wochenstunden = i % 3 == 0 ? 20 : 37.5m };
            p.Nachweise[fahr.Id] = i == 0 ? heute.AddDays(-2) : i == 1 ? heute.AddDays(10) : heute.AddYears(1);
            p.Nachweise[einw.Id] = mo.AddYears(-2);
            p.Nachweise[sicher.Id] = mo.AddMonths(-3);
            d.Personal.Add(p);
        }
        var frueh = new Schichtart { Name = "Frühdienst", Anforderungen = [fahr.Id, einw.Id], Vorlage = [3,3,3,3,3,2,0] };
        var nacht = new Schichtart { Name = "Nachtdienst", Beginn = new(22,0), Ende = new(6,0),
            Ausgleich = true, Anforderungen = [sicher.Id], Vorlage = [1,1,1,1,1,1,0] };
        d.Arten.AddRange([frueh, nacht]);
        for (int i = 2; i >= 0; i--)
        {
            var tag = mo.AddDays(-7*i);
            var w = Planungsservice.Anlegen(d, tag, tag);
            if (i > 0)
            {
                Planungsservice.Erzeugen(d, w, tag, false);
                Planungsservice.Abschliessen(d, w, tag.AddDays(5), true);
            }
            else
            {
                var s = w.Schichten.First(x => x.Art == frueh.Id && x.Tag == tag);
                s.Besetzung.Add(new(d.Personal[0].Id, true));
                d.Abwesenheiten.Add(new(d.Personal[0].Id, tag, tag, Abwesenheitsart.Urlaub));
                d.Wuensche.Add(new(d.Personal[1].Id, tag, nacht.Id));
            }
        }
        return d;
    }
}
