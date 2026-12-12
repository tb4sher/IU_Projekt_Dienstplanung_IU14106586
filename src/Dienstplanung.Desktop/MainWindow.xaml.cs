using System.Windows;
using System.IO;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Dienstplanung.Core;
using Dienstplanung.Infrastructure;

namespace Dienstplanung.Desktop;

public partial class MainWindow : Window
{
    private readonly Dateispeicher speicher;
    private readonly IHeutigesDatum uhr;
    private Planungsdaten Daten => speicher.Stand;
    private DateOnly montag;
    private Planungswoche? Woche => Daten.Wochen.FirstOrDefault(x => x.Montag == montag);
    private readonly string[] seiten = ["Wochenplan", "Beschäftigte", "Qualifikationen", "Schichtarten und Bedarf", "Abwesenheiten", "Schichtwünsche", "Qualifikationsübersicht", "Verteilungsübersicht", "Einstellungen"];
    private bool inaktive;
    private string gruppierung = "Regelart";
    public MainWindow(Dateispeicher speicher, IHeutigesDatum uhr)
    {
        InitializeComponent();
        this.speicher = speicher; this.uhr = uhr;
        montag = Planungswoche.Wochenbeginn(uhr.Heute);
        Navigation.ItemsSource = seiten;
        Navigation.SelectedIndex = 0;
    }
    private void AnsichtWechseln(object sender, SelectionChangedEventArgs e)
    {
        if (Navigation.SelectedItem != null) Sicher(Zeigen);
    }
    private void Sicher(Action aktion)
    {
        try { aktion(); }
        catch (Planungsfehler e) { Info(e.Message); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Info("Dateizugriff fehlgeschlagen. Bitte freien Speicher und Zugriffsrechte prüfen."); }
    }
    private void Info(string meldung) => MessageBox.Show(this, meldung, "Dienstplanung", MessageBoxButton.OK, MessageBoxImage.Information);
    private bool Frage(string meldung) => MessageBox.Show(this, meldung, "Dienstplanung", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    private void Aendern(Action<Planungsdaten> a) { speicher.Aendern(a); Zeigen(); }
    private void Knopf(string name, Action aktion) => Taste(Aktionen, name, () => Sicher(aktion));
    private static void Taste(Panel panel, string name, Action aktion)
    {
        var b = new Button { Content = name }; b.Click += (_, _) => aktion(); panel.Children.Add(b);
    }
    private static DataGrid Tabelle<T>(IEnumerable<T> zeilen, params (string Titel, string Pfad)[] spalten)
    {
        var grid = new DataGrid { ItemsSource = zeilen.ToList(), MinHeight = 55 };
        foreach (var (titel, pfad) in spalten)
            grid.Columns.Add(new DataGridTextColumn { Header = titel, Binding = new Binding(pfad), Width = DataGridLength.SizeToCells, MinWidth = 76 });
        return grid;
    }
    private static T Auswahl<T>(DataGrid grid) =>
        grid.SelectedItem is T t ? t : throw new Planungsfehler("Bitte zuerst eine Zeile auswählen.");
    private void Doppel(DataGrid g, Action aktion)
    {
        g.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject z && ItemsControl.ContainerFromElement(g,z) is DataGridRow) Sicher(aktion);
        };
        g.KeyDown += (_, e) => { if (e.Key == Key.Enter && g.SelectedItem != null) { e.Handled = true; Sicher(aktion); } };
    }
    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,5) };
    private static string Datum(DateOnly? d) => d?.ToString("dd.MM.yyyy") ?? "–";
    private static string KW(DateOnly tag) => ViewModels.MainWindowViewModel.Wochenkennung(tag);
    private void Zeigen()
    {
        Aktionen.Children.Clear(); Inhalt.Content = null;
        var seite = Navigation.SelectedItem as string ?? seiten[0];
        Titel.Text = seite;
        var w = Woche;
        var konflikte = w == null ? [] : Regelpruefer.Bericht(Daten, w);
        Status.Text = $"{KW(montag)}  ·  {Datum(montag)} – {Datum(montag.AddDays(6))}  ·  " +
            (w == null ? "Woche noch nicht angelegt" : $"{(w.Abschluss.HasValue ? "Abgeschlossen am " + Datum(w.Abschluss) : "Entwurf")}  ·  {w.Schichten.Sum(s => s.Bedarf - s.Besetzung.Count)} offene Plätze  ·  {konflikte.DistinctBy(k => k.Gruppe).Count()} Konfliktgruppen");
        switch (seite)
        {
            case "Wochenplan": Wochenansicht(konflikte); break;
            case "Beschäftigte": Personen(); break;
            case "Qualifikationen": Qualifikationen(); break;
            case "Schichtarten und Bedarf": Arten(); break;
            case "Abwesenheiten": Abwesenheiten(); break;
            case "Schichtwünsche": Wuensche(); break;
            case "Qualifikationsübersicht": Fristen(); break;
            case "Verteilungsübersicht": Verteilung(); break;
            case "Einstellungen": Einstellungen(); break;
        }
    }
    private void Beispiel()
    {
        if (!Frage("Der Beispieldatensatz ersetzt alle gespeicherten Daten. Fortfahren?")) return;
        var pfad = Path.Combine(AppContext.BaseDirectory, "Beispieldaten", Beispielimport.Dateiname);
        speicher.Speichern(Beispielimport.Lesen(pfad, uhr.Heute));
        montag = Planungswoche.Wochenbeginn(uhr.Heute);
        Navigation.SelectedIndex = 0; Zeigen();
    }
    private void Personen()
    {
        var g = Tabelle(Daten.Personal.Where(p => inaktive || p.Aktiv).OrderBy(p => p.Personalnummer),
            ("Nr.", "Personalnummer"), ("Vorname", "Vorname"), ("Nachname", "Nachname"), ("Std./Woche", "Wochenstunden"), ("Eintritt", "Eintritt"), ("Aktiv","Aktiv"));
        Inhalt.Content = g;
        Knopf("Neu", () => PersonDialog(null));
        void Edit() => PersonDialog(Auswahl<Mitarbeiter>(g));
        Knopf("Bearbeiten", Edit); Doppel(g, Edit);
        Knopf("Nachweise", () => Nachweise(Auswahl<Mitarbeiter>(g)));
        Knopf(inaktive ? "Nur aktive zeigen" : "Inaktive einblenden", () => { inaktive = !inaktive; Zeigen(); });
    }
    private void PersonDialog(Mitarbeiter? alt)
    {
        var f = new Eingabedialog(this, alt == null ? "Beschäftigte Person anlegen" : "Beschäftigte Person bearbeiten");
        var nr = f.Text("Personalnummer", alt?.Personalnummer ?? "");
        var vor = f.Text("Vorname", alt?.Vorname ?? "");
        var nach = f.Text("Nachname", alt?.Nachname ?? "");
        var ein = f.Datum("Eintritt", alt?.Eintritt ?? uhr.Heute);
        var stunden = f.Text("Wochenstunden", alt?.Wochenstunden ?? 37.5m);
        var aktiv = f.Haken("Aktiv und planbar", alt?.Aktiv ?? true);
        f.Zeige(() => Aendern(d =>
        {
            var p = alt == null ? new Mitarbeiter() : d.Person(alt.Id);
            p.Personalnummer = nr.Text.Trim(); p.Vorname = vor.Text.Trim(); p.Nachname = nach.Text.Trim();
            p.Eintritt = Eingabedialog.LiesDatum(ein); p.Wochenstunden = Eingabedialog.Zahl(stunden, "Wochenstunden"); p.Aktiv = aktiv.IsChecked == true;
            if (alt == null) d.Personal.Add(p);
        }));
    }
    private void Nachweise(Mitarbeiter p)
    {
        var f = new Eingabedialog(this, $"Nachweise · {p}");
        foreach (var (id, stichtag) in p.Nachweise)
        {
            var art = Daten.Qualifikationen.Single(x => x.Id == id);
            f.Hinweis($"{art.Name} · Stichtag {Datum(stichtag)} · {Fristtext(art, stichtag)}");
        }
        var q = f.Wahl("Qualifikationsart", Daten.Qualifikationen);
        var tag = f.Datum("Stichtag (Ablauf bzw. letzte Unterweisung)", uhr.Heute);
        var entfernen = f.Haken("Gewählten Nachweis entfernen", false);
        f.Zeige(() => Aendern(d =>
        {
            var id = Eingabedialog.Gewaehlt<Qualifikationsart>(q).Id;
            if (entfernen.IsChecked == true) d.Person(p.Id).Nachweise.Remove(id);
            else d.Person(p.Id).Nachweise[id] = Eingabedialog.LiesDatum(tag);
        }));
    }
    private string Fristtext(Qualifikationsart q, DateOnly stichtag)
    {
        var frist = q.Frist(stichtag);
        return frist is null ? "unbefristet" : (frist < uhr.Heute ? "abgelaufen am " : "gültig bis ") + Datum(frist);
    }
    private void Qualifikationen()
    {
        var g = Tabelle(Daten.Qualifikationen, ("Bezeichnung","Name"),("Typ","Typ"),("Intervall (Monate)","Monate"));
        Inhalt.Content = g;
        Knopf("Neu", () => QualiDialog(null));
        void Edit() => QualiDialog(Auswahl<Qualifikationsart>(g));
        Knopf("Bearbeiten", Edit); Doppel(g, Edit);
    }
    private void QualiDialog(Qualifikationsart? alt)
    {
        var f = new Eingabedialog(this, "Qualifikationsart");
        var name = f.Text("Bezeichnung", alt?.Name ?? "");
        var typ = f.Wahl("Typ", Enum.GetValues<Qualifikationstyp>(), alt?.Typ ?? Qualifikationstyp.Unbefristet);
        var monate = f.Text("Intervall in Monaten (nur Unterweisung)", alt?.Monate ?? 12);
        f.Zeige(() => Aendern(d =>
        {
            var q = alt == null ? new Qualifikationsart() : d.Qualifikationen.Single(q => q.Id == alt.Id);
            q.Name = name.Text.Trim(); q.Typ = Eingabedialog.Gewaehlt<Qualifikationstyp>(typ);
            q.Monate = q.Typ == Qualifikationstyp.Unterweisungsgebunden ? Eingabedialog.Ganz(monate,"Intervall") : 0;
            if (alt == null) d.Qualifikationen.Add(q);
        }));
    }
}
