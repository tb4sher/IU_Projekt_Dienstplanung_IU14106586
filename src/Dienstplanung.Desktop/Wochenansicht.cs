using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Dienstplanung.Core;
using Dienstplanung.Infrastructure;
using Microsoft.Win32;
using static Dienstplanung.Desktop.Eingabedialog;
using static Dienstplanung.Core.Planungsservice;

namespace Dienstplanung.Desktop;

public partial class MainWindow
{
    private sealed record Matrixzeile(Mitarbeiter Person, string[] Tage);
    private sealed record Bedarfzeile(Schicht Schicht, string Tag, string Name, int Soll, int Offen);
    private sealed record Meldung(Konflikt Konflikt, string Gruppe, string Regel, string Schicht, string Person, string Text);
    private void Wochenansicht(List<Konflikt> bericht)
    {
        var w = Woche;
        Knopf("‹ Vorwoche", () => WocheWaehlen(montag.AddDays(-7)));
        Knopf(KW(montag) + " wählen", () =>
        {
            var f = new Eingabedialog(this, "Planungswoche wählen", "Öffnen");
            var t = f.Datum("Ein Tag der gewünschten Woche", montag);
            f.Zeige(() => WocheWaehlen(Planungswoche.Wochenbeginn(LiesDatum(t))));
        });
        Knopf("Folgewoche ›", () => WocheWaehlen(montag.AddDays(7)));
        if (w == null)
        {
            Knopf("Woche anlegen", () => Aendern(d => Anlegen(d, montag, uhr.Heute)));
            Knopf("Beispieldaten laden", Beispiel);
            Inhalt.Content = Text("Für diese Kalenderwoche gibt es noch keinen Plan. Beim Anlegen übernimmt die Anwendung den Bedarf aus den Schichtarten.");
            return;
        }
        bool offen = !w.Abschluss.HasValue && montag.AddDays(6) >= uhr.Heute;
        if (offen)
        {
            Knopf("Plan erzeugen", () =>
            {
                var belegt = w.Schichten.Any(s => s.Besetzung.Count > 0);
                if (belegt && !Frage("Alle bisherigen Zuweisungen dieses Entwurfs einschließlich manueller Änderungen ersetzen?")) return;
                Aendern(d => Erzeugen(d,d.Woche(montag),uhr.Heute,belegt));
            });
            Knopf("Wochenbedarf", BedarfDialog);
            Knopf("Abschließen", () =>
            {
                int frei = w.Schichten.Sum(s => s.Bedarf - s.Besetzung.Count);
                var hart = bericht.Where(k => k.Gruppe == "Hart").ToList();
                string details = string.Join("\n", hart.GroupBy(k => k.Regel).Select(g => $"{g.Key}: {g.Count()}"));
                if (Frage($"{frei} offene Plätze, {hart.Count} harte Regelverstöße.\n{details}\nDiesen Wochenplan verbindlich abschließen?"))
                    Aendern(d => Abschliessen(d,d.Woche(montag),uhr.Heute,true));
            });
            Knopf("Entwurf löschen", () =>
            {
                if (Frage($"Entwurf für {KW(montag)} mit allen Zuweisungen löschen?"))
                    Aendern(d => { var plan = d.Woche(montag); Aenderbar(plan,uhr.Heute); d.Wochen.Remove(plan); });
            });
        }
        if (w.Abschluss.HasValue) Knopf("CSV exportieren", Export);
        var seite = new Grid();
        foreach (var anteil in new[] { 3, 0, 1, 0, 2 })
            seite.RowDefinitions.Add(new RowDefinition { Height = anteil == 0 ? GridLength.Auto : new GridLength(anteil, GridUnitType.Star) });
        void Einsetzen(UIElement ui, int zeile) { Grid.SetRow(ui,zeile); seite.Children.Add(ui); }
        var personen = Daten.Personal.Where(p => p.Aktiv || w.Schichten.Any(s => s.Besetzung.Any(z => z.Person == p.Id))).OrderBy(p => p.Personalnummer);
        var matrix = Tabelle(personen.Select(p => new Matrixzeile(p,Enumerable.Range(0,7).Select(i => Zelle(p,w,montag.AddDays(i),bericht)).ToArray())),("Beschäftigte","Person"));
        for (int i = 0; i < 7; i++) matrix.Columns.Add(new DataGridTextColumn
        { Header = $"{Tage[i]} {montag.AddDays(i):dd.MM.}", Binding = new Binding($"Tage[{i}]"), Width = new DataGridLength(1,DataGridLengthUnitType.Star), MinWidth = 75 });
        matrix.SelectionUnit = DataGridSelectionUnit.CellOrRowHeader;
        void MatrixOeffnen()
        {
            var person = (matrix.CurrentCell.Item as Matrixzeile)?.Person;
            if (person == null) return;
            int spalte = matrix.Columns.IndexOf(matrix.CurrentCell.Column);
            if (spalte < 1) { PersonDialog(person); return; }
            var tag = montag.AddDays(spalte-1);
            var s = w.Schichten.FirstOrDefault(s => s.Tag == tag && s.Besetzung.Any(z => z.Person == person.Id));
            if (s == null)
            {
                var f = new Eingabedialog(this,$"Schicht am {Datum(tag)}","Anzeigen");
                var arten = w.Schichten.Where(s => s.Tag == tag && s.Bedarf > 0).Select(s => Daten.Art(s.Art));
                var a = f.Wahl("Schichtart",arten);
                f.Zeige(() => s = w.Schichten.Single(s => s.Tag == tag && s.Art == Gewaehlt<Schichtart>(a).Id));
                if (s == null) return;
            }
            SchichtDialog(s, person.Id);
        }
        Doppel(matrix, MatrixOeffnen);
        Einsetzen(matrix,0);
        Einsetzen(Text("! harter Verstoß   ·   ~ weiche Abweichung   ·   * manuelle Übersteuerung   ·   A abwesend     |     Offener Bedarf"),1);
        var bedarf = Tabelle(w.Schichten.Where(s => s.Bedarf > s.Besetzung.Count).OrderBy(s => s.Tag).Select(s =>
            new Bedarfzeile(s, Datum(s.Tag), Daten.Art(s.Art).Name, s.Bedarf, s.Bedarf - s.Besetzung.Count)),
            ("Tag","Tag"),("Schicht","Name"),("Soll","Soll"),("Offen","Offen"));
        Doppel(bedarf, () => SchichtDialog(Auswahl<Bedarfzeile>(bedarf).Schicht,null));
        Einsetzen(bedarf,2);
        var leiste = new StackPanel { Orientation = Orientation.Horizontal };
        leiste.Children.Add(Text("Konfliktbericht gruppieren nach   "));
        var gruppen = new ComboBox { ItemsSource = new[]{"Regelart","Schicht","Person"}, SelectedItem = gruppierung };
        leiste.Children.Add(gruppen);
        Einsetzen(leiste,3);
        var meldungen = bericht.Select(k => new Meldung(k,k.Gruppe,k.Regel,
            k.Schicht == null ? "Ohne Schicht" : $"{k.Schicht.Tag:dd.MM.} {Daten.Art(k.Schicht.Art).Name}",
            k.Person is Guid id ? Daten.Person(id).ToString() : "Ohne Person", k.Meldung)).ToList();
        var kg = Tabelle(meldungen,("Regel","Regel"),("Schicht","Schicht"),("Person","Person"),("Beschreibung","Text"));
        var view = CollectionViewSource.GetDefaultView(kg.ItemsSource);
        void Gruppieren()
        {
            gruppierung = (string)gruppen.SelectedItem;
            view.GroupDescriptions.Clear();
            view.GroupDescriptions.Add(new PropertyGroupDescription(gruppierung == "Regelart" ? "Gruppe" : gruppierung));
        }
        gruppen.SelectionChanged += (_,_) => Gruppieren();
        var kopf = new FrameworkElementFactory(typeof(TextBlock));
        kopf.SetBinding(TextBlock.TextProperty,new Binding("Name")); kopf.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);
        kg.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = kopf } });
        Gruppieren();
        Doppel(kg, () =>
        {
            var k = Auswahl<Meldung>(kg).Konflikt;
            if (k.Schicht != null) SchichtDialog(k.Schicht,k.Person);
            else if (k.Person is Guid id) PersonDialog(Daten.Person(id));
        });
        Einsetzen(kg,4);
        Inhalt.Content = seite;
    }
    private void WocheWaehlen(DateOnly tag)
    {
        Fordere(tag.Year is >= 1900 and <= 9800, "Diese Woche liegt außerhalb des unterstützten Zeitraums.");
        montag = tag; Zeigen();
    }
    private string Zelle(Mitarbeiter p, Planungswoche w, DateOnly tag, List<Konflikt> bericht)
    {
        var s = w.Schichten.FirstOrDefault(s => s.Tag == tag && s.Besetzung.Any(z => z.Person == p.Id));
        bool abwesend = Daten.Abwesenheiten.Any(a => a.Person == p.Id && a.Von <= tag && a.Bis >= tag);
        if (s == null) return abwesend ? "A" : "";
        var k = bericht.Where(k => k.Schicht == s && k.Person == p.Id).Select(k => k.Gruppe).ToHashSet();
        return (k.Contains("Hart") ? "! " : "") + (k.Contains("Weich") ? "~ " : "") + (k.Contains("Übersteuerung") ? "* " : "") +
            (abwesend ? "A " : "") + Daten.Art(s.Art).Name;
    }
    private void BedarfDialog()
    {
        var f = new Eingabedialog(this,"Bedarf dieser Woche");
        var tag = f.Datum("Tag innerhalb der Planungswoche", montag);
        var art = f.Wahl("Schichtart", Daten.Arten.Where(a => a.Aktiv || Woche!.Schichten.Any(s => s.Art == a.Id)));
        var anzahl = f.Text("Benötigte Personen",0);
        void Anzeigen()
        {
            if (art.SelectedItem is Schichtart a && tag.SelectedDate is DateTime datum)
                anzahl.Text = (Woche!.Schichten.FirstOrDefault(s => s.Tag == DateOnly.FromDateTime(datum) && s.Art == a.Id)?.Bedarf ?? 0).ToString();
        }
        art.SelectionChanged += (_,_) => Anzeigen(); tag.SelectedDateChanged += (_,_) => Anzeigen(); Anzeigen();
        f.Zeige(() => Aendern(d =>
        {
            var w = d.Woche(montag); Aenderbar(w,uhr.Heute);
            var t = LiesDatum(tag); var id = Gewaehlt<Schichtart>(art).Id; int n = Ganz(anzahl,"Bedarf");
            Fordere(t >= montag && t <= montag.AddDays(6), "Tag gehört nicht zur gewählten Woche.");
            var s = w.Schichten.SingleOrDefault(s => s.Tag == t && s.Art == id);
            if (s == null) { s = new() { Tag = t, Art = id }; w.Schichten.Add(s); }
            Fordere(n >= s.Besetzung.Count, "Bedarf darf die bestehende Besetzung nicht unterschreiten.");
            s.Bedarf = n;
        }));
    }
    private void SchichtDialog(Schicht alt, Guid? vorauswahl)
    {
        var w = Woche!; var a = Daten.Art(alt.Art);
        var f = new Eingabedialog(this,$"{a.Name} · {Datum(alt.Tag)}","Übernehmen");
        f.Hinweis($"{a.Beginn:HH:mm} – {a.Ende:HH:mm} · Bedarf {alt.Bedarf} · besetzt {alt.Besetzung.Count}");
        var besetzt = alt.Besetzung.Select(z => Daten.Person(z.Person)).ToList();
        if (besetzt.Count > 0) f.Hinweis("Eingeteilt: " + string.Join(", ",besetzt));
        if (w.Montag.AddDays(6) < uhr.Heute) { f.Zeige(() => {}); return; }
        var aktionen = new List<string>();
        if ((!w.Abschluss.HasValue || alt.Ersatzplaetze > 0) && alt.Bedarf > besetzt.Count) aktionen.Add("Zuweisen");
        if (besetzt.Count != 0) { if (!w.Abschluss.HasValue) aktionen.Add("Entfernen"); aktionen.Add("Ausfall melden"); }
        if (aktionen.Count == 0) { f.Zeige(() => {}); return; }
        var modus = f.Wahl("Aktion",aktionen);
        var bisher = f.Wahl("Bisher eingeteilt",besetzt,besetzt.FirstOrDefault(p => p.Id == vorauswahl));
        var kandidaten = Regelpruefer.Kandidaten(Daten,w,alt,true);
        var neu = f.Wahl("Verfügbare Personen (nach Eignung)",kandidaten,kandidaten.FirstOrDefault(k => k.Person.Id == vorauswahl));
        void Aktivieren() { bool zuweisen = modus.SelectedItem as string == "Zuweisen"; bisher.IsEnabled = !zuweisen; neu.IsEnabled = zuweisen; }
        modus.SelectionChanged += (_,_) => Aktivieren(); Aktivieren();
        bool ersatzAnbieten = false;
        f.Zeige(() =>
        {
            var aktion = Gewaehlt<string>(modus);
            bool bestaetigt = false;
            Kandidat? k = null;
            if (aktion == "Zuweisen")
            {
                k = Gewaehlt<Kandidat>(neu);
                if (k.Hinweise.Length > 0)
                {
                    bestaetigt = Frage(string.Join("\n", k.Hinweise) + "\nTrotzdem dauerhaft als Übersteuerung zuweisen?");
                    Fordere(bestaetigt, "Übersteuerung verworfen.");
                }
            }
            else
            {
                var person = Gewaehlt<Mitarbeiter>(bisher);
                Fordere(Frage($"{aktion} für {person} am {Datum(alt.Tag)} bestätigen?"), "Änderung verworfen.");
            }
            Aendern(d =>
            {
                var plan = d.Woche(montag);
                var s = plan.Schichten.Single(s => s.Tag == alt.Tag && s.Art == alt.Art);
                if (k != null) Zuweisen(d,plan,s,k.Person.Id,uhr.Heute,bestaetigt);
                else Entfernen(plan,s,Gewaehlt<Mitarbeiter>(bisher).Id,uhr.Heute,aktion == "Ausfall melden");
            });
            ersatzAnbieten = aktion == "Ausfall melden";
        });
        if (ersatzAnbieten && Frage("Ausfall gespeichert. Jetzt eine Ersatzperson auswählen?"))
            SchichtDialog(Woche!.Schichten.Single(s => s.Tag == alt.Tag && s.Art == alt.Art),null);
    }
    private void Export()
    {
        var dlg = new SaveFileDialog { Filter = "CSV-Datei (*.csv)|*.csv", FileName = $"Dienstplan-{montag:yyyy-MM-dd}.csv" };
        if (dlg.ShowDialog(this) == true) Planexport.Schreiben(dlg.FileName,Daten,Woche!,uhr.Heute);
    }
}
