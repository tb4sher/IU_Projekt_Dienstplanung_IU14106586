using System.Windows.Controls;
using Dienstplanung.Core;
using static Dienstplanung.Desktop.Eingabedialog;
using static Dienstplanung.Core.Planungsservice;

namespace Dienstplanung.Desktop;

public partial class MainWindow
{
    private static readonly string[] Tage = ["Mo","Di","Mi","Do","Fr","Sa","So"];
    private void Arten()
    {
        var g = Tabelle(Daten.Arten, ("Schichtart","Name"), ("Beginn","Beginn"), ("Ende","Ende"), ("Pause (min)","Pause"), ("Ausgleich","Ausgleich"), ("Aktiv","Aktiv"));
        Inhalt.Content = g;
        Knopf("Neu", () => ArtDialog(null));
        void Edit() => ArtDialog(Auswahl<Schichtart>(g));
        Knopf("Bearbeiten", Edit); Doppel(g, Edit);
    }
    private void ArtDialog(Schichtart? alt)
    {
        var f = new Eingabedialog(this, "Schichtart und Bedarfsvorlage");
        var name = f.Text("Bezeichnung", alt?.Name ?? "");
        var von = f.Text("Beginn (HH:mm)", alt?.Beginn.ToString("HH:mm") ?? "06:00");
        var bis = f.Text("Ende (HH:mm)", alt?.Ende.ToString("HH:mm") ?? "14:00");
        var pause = f.Text("Pause (Minuten)", alt?.Pause ?? 30);
        var fair = f.Haken("Ausgleichspflichtig", alt?.Ausgleich ?? false);
        var aktiv = f.Haken("Für neue Zuweisungen aktiv", alt?.Aktiv ?? true);
        f.Hinweis("Erforderliche Nachweise");
        var nachweise = Daten.Qualifikationen.ToDictionary(q => q.Id, q => f.Haken(q.Name, alt?.Anforderungen.Contains(q.Id) ?? false));
        var bedarf = Tage.Select((t,i) => f.Text($"Bedarf {t}", alt?.Vorlage[i] ?? 0)).ToArray();
        f.Zeige(() => Aendern(d =>
        {
            var a = alt == null ? new Schichtart() : d.Art(alt.Id);
            var neuVon = Zeit(von); var neuBis = Zeit(bis); var neuPause = Ganz(pause,"Pause");
            var neuQ = nachweise.Where(k => k.Value.IsChecked == true).Select(k => k.Key).ToHashSet();
            bool historisch = d.Wochen.Any(w => w.Abschluss.HasValue && w.Schichten.Any(s => s.Art == a.Id && (s.Bedarf > 0 || s.Besetzung.Count > 0)));
            Fordere(!historisch || (a.Name == name.Text.Trim() && a.Beginn == neuVon && a.Ende == neuBis && a.Pause == neuPause &&
                a.Ausgleich == (fair.IsChecked == true) && a.Anforderungen.SetEquals(neuQ)),
                "Diese Schichtart gehört zu einem abgeschlossenen Plan. Für geänderte Eigenschaften eine neue Art anlegen.");
            a.Name = name.Text.Trim(); a.Beginn = neuVon; a.Ende = neuBis; a.Pause = neuPause;
            a.Ausgleich = fair.IsChecked == true; a.Aktiv = aktiv.IsChecked == true; a.Anforderungen = neuQ;
            a.Vorlage = bedarf.Select((b,i) => Ganz(b, $"Bedarf {Tage[i]}")).ToArray();
            if (alt == null) d.Arten.Add(a);
        }));
    }
    private sealed record AbZeile(Abwesenheit Eintrag, string Person, string Von, string Bis, Abwesenheitsart Art);
    private void Abwesenheiten()
    {
        var g = Tabelle(Daten.Abwesenheiten.OrderBy(a => a.Von).Select(a => new AbZeile(a, Daten.Person(a.Person).ToString(), Datum(a.Von), Datum(a.Bis), a.Art)),
            ("Person","Person"), ("Von","Von"), ("Bis","Bis"), ("Art","Art"));
        Inhalt.Content = g;
        void Edit(Abwesenheit? alt)
        {
            var f = new Eingabedialog(this, "Abwesenheit");
            var person = f.Wahl("Person", Daten.Personal, alt == null ? null : Daten.Person(alt.Person));
            var von = f.Datum("Von (einschließlich)", alt?.Von ?? uhr.Heute);
            var bis = f.Datum("Bis (einschließlich)", alt?.Bis ?? uhr.Heute);
            var art = f.Wahl("Art", Enum.GetValues<Abwesenheitsart>(), alt?.Art ?? Abwesenheitsart.Urlaub);
            f.Zeige(() =>
            {
                var a = new Abwesenheit(Gewaehlt<Mitarbeiter>(person).Id,LiesDatum(von),LiesDatum(bis),Gewaehlt<Abwesenheitsart>(art));
                Aendern(d => { if (alt != null) d.Abwesenheiten.Remove(alt); d.Abwesenheiten.Add(a); });
                var treffer = Daten.Wochen.SelectMany(w => w.Schichten).Where(s => s.Besetzung.Any(z => z.Person == a.Person) &&
                    s.Tag <= a.Bis && DateOnly.FromDateTime(Daten.Art(s.Art).Bis(s.Tag).AddTicks(-1)) >= a.Von)
                    .Select(s => $"{Datum(s.Tag)} · {Daten.Art(s.Art).Name}").ToArray();
                if (treffer.Length != 0) Info("Bereits eingeplant:\n" + string.Join("\n",treffer) + "\nAbgeschlossene Wochen über die Ausfallmeldung bearbeiten.");
            });
        }
        Knopf("Neu", () => Edit(null));
        Knopf("Bearbeiten", () => Edit(Auswahl<AbZeile>(g).Eintrag));
        Knopf("Entfernen", () => { var alt = Auswahl<AbZeile>(g).Eintrag; if (Frage("Abwesenheit entfernen?")) Aendern(d => d.Abwesenheiten.Remove(alt)); });
    }
    private sealed record Wunschzeile(Wunsch Eintrag, string Person, string Tag, string Wunsch);
    private sealed record Wunschoption(Guid? Id, string Name) { public override string ToString() => Name; }
    private void Wuensche()
    {
        var g = Tabelle(Daten.Wuensche.OrderBy(x => x.Tag).Select(x => new Wunschzeile(x, Daten.Person(x.Person).ToString(),Datum(x.Tag),
            x.Schichtart is Guid id ? Daten.Art(id).Name : "Freier Tag")), ("Person","Person"),("Tag","Tag"),("Wunsch","Wunsch"));
        Inhalt.Content = g;
        Knopf("Wunsch erfassen / ersetzen", () =>
        {
            var f = new Eingabedialog(this,"Tageswunsch");
            var p = f.Wahl("Person",Daten.Personal.Where(p => p.Aktiv));
            var t = f.Datum("Tag", uhr.Heute);
            var arten = new List<Wunschoption> { new(null,"Freier Tag") };
            arten.AddRange(Daten.Arten.Where(a => a.Aktiv).Select(a => new Wunschoption(a.Id,a.Name)));
            var art = f.Wahl("Wunsch",arten);
            f.Zeige(() => Aendern(d =>
            {
                var eintrag = new Wunsch(Gewaehlt<Mitarbeiter>(p).Id,LiesDatum(t),Gewaehlt<Wunschoption>(art).Id);
                d.Wuensche.RemoveAll(w => w.Person == eintrag.Person && w.Tag == eintrag.Tag);
                d.Wuensche.Add(eintrag);
            }));
        });
        Knopf("Entfernen", () => { var alt = Auswahl<Wunschzeile>(g).Eintrag; if (Frage("Wunsch entfernen?")) Aendern(d => d.Wuensche.Remove(alt)); });
    }
    private void Einstellungen()
    {
        var r = Daten.Regeln; var standard = new Regelparameter();
        (string Name, decimal Wert, decimal Standard)[] parameter = [
            ("Mindestruhezeit (Stunden)",r.Ruhezeit,standard.Ruhezeit),("Max. Arbeitszeit je Schicht (Stunden)",r.Schichtstunden,standard.Schichtstunden),
            ("Arbeitstage in Folge",r.Arbeitstage,standard.Arbeitstage),("Betrachtungszeitraum (Wochen)",r.Wochen,standard.Wochen),
            ("Verteilungstoleranz (Zuweisungen)",r.Toleranz,standard.Toleranz),("Warnvorlauf (Tage)",r.Warnfrist,standard.Warnfrist)];
        Inhalt.Content = Tabelle(parameter.Select(x => new {x.Name,x.Wert,x.Standard}),("Regelparameter","Name"),("Wert","Wert"),("Voreinstellung","Standard"));
        Knopf("Parameter bearbeiten", () =>
        {
            var f = new Eingabedialog(this,"Regelparameter");
            var feld = parameter.Select(x => f.Text(x.Name,x.Wert)).ToArray();
            f.Zeige(() => Aendern(d => d.Regeln = new()
            {
                Ruhezeit = Zahl(feld[0],"Ruhezeit"), Schichtstunden = Zahl(feld[1],"Arbeitszeit"),
                Arbeitstage = Ganz(feld[2],"Arbeitstage"), Wochen = Ganz(feld[3],"Betrachtungszeitraum"),
                Toleranz = Zahl(feld[4],"Toleranz"), Warnfrist = Ganz(feld[5],"Warnvorlauf")
            }));
        });
        Knopf("Voreinstellungen", () => { if (Frage("Alle Regelparameter auf ihre Voreinstellungen setzen?")) Aendern(d => d.Regeln = new()); });
        Knopf("Beispieldaten laden", Beispiel);
    }
    private void Fristen()
    {
        var daten = from p in Daten.Personal from n in p.Nachweise
                    let q = Daten.Qualifikationen.Single(x => x.Id == n.Key)
                    let frist = q.Frist(n.Value)
                    where frist.HasValue && frist.Value.DayNumber <= (long)uhr.Heute.DayNumber + Daten.Regeln.Warnfrist
                    orderby frist
                    select new { Person = p.ToString(), Nachweis = q.Name, Frist = Datum(frist), Status = frist < uhr.Heute ? "Abgelaufen" : "Läuft demnächst ab" };
        Inhalt.Content = Tabelle(daten, ("Person","Person"),("Nachweis","Nachweis"),("Gültig bis","Frist"),("Status","Status"));
    }
    private void Verteilung()
    {
        var daten = Regelpruefer.Verteilung(Daten, Woche ?? new Planungswoche { Montag = montag }, false);
        Inhalt.Content = Tabelle(daten.Select(x => new { Person = x.Person.ToString(), x.Ist, Soll = x.Soll.ToString("0.00"), Differenz = (x.Ist-x.Soll).ToString("+0.00;-0.00;0.00") }),
            ("Person","Person"), ("Ist","Ist"), ("Soll","Soll"), ("Ist − Soll","Differenz"));
        Titel.Text = $"Verteilung · {Daten.Regeln.Wochen} Wochen bis {KW(montag)}";
    }
}
