using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Dienstplanung.Core;

namespace Dienstplanung.Desktop;

// Gemeinsamer Dialograhmen für die kleinen Stammdatenformulare. Eine fehlgeschlagene
// Validierung lässt Eingaben stehen, damit die planende Person sie korrigieren kann.
internal sealed class Eingabedialog : Window
{
    private readonly StackPanel inhalt = new();
    private readonly TextBlock fehler = new() { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.DarkRed };
    private Action? speichern;
    public Eingabedialog(Window owner, string titel, string ok = "Speichern")
    {
        Owner = owner; Title = titel; Width = 535; MaxHeight = SystemParameters.WorkArea.Height * .86;
        SizeToContent = SizeToContent.Height; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var rahmen = new DockPanel { Margin = new Thickness(20) };
        var unten = new StackPanel();
        DockPanel.SetDock(unten, Dock.Bottom);
        rahmen.Children.Add(unten);
        unten.Children.Add(fehler);
        var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        unten.Children.Add(knoepfe);
        var abbrechen = new Button { Content = "Abbrechen", IsCancel = true };
        var fertig = new Button { Content = ok, IsDefault = true };
        knoepfe.Children.Add(abbrechen); knoepfe.Children.Add(fertig);
        fertig.Click += (_, _) =>
        {
            try { speichern?.Invoke(); DialogResult = true; }
            catch (Planungsfehler e) { fehler.Text = e.Message; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { fehler.Text = "Speichern fehlgeschlagen. Bitte Dateizugriff und freien Speicher prüfen."; }
        };
        rahmen.Children.Add(new ScrollViewer { Content = inhalt, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = rahmen;
    }
    public void Zeige(Action aktion) { speichern = aktion; ShowDialog(); }
    public void Hinweis(string text) => inhalt.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,3,0,6) });
    private T Feld<T>(string name, T element) where T : Control
    {
        var label = new Label { Content = name, Target = element, Padding = new Thickness(0,5,0,2) };
        inhalt.Children.Add(label);
        inhalt.Children.Add(element);
        return element;
    }
    public TextBox Text(string name, object wert) => Feld(name, new TextBox { Text = Convert.ToString(wert, CultureInfo.CurrentCulture) ?? "" });
    public DatePicker Datum(string name, DateOnly? wert = null) => Feld(name, new DatePicker { SelectedDate = wert?.ToDateTime(TimeOnly.MinValue) });
    public CheckBox Haken(string name, bool wert)
    {
        var box = new CheckBox { Content = name, IsChecked = wert, Margin = new Thickness(0,8,0,3) };
        inhalt.Children.Add(box); return box;
    }
    public ComboBox Wahl<T>(string name, IEnumerable<T> werte, T? aktuell = default)
    {
        var box = Feld(name, new ComboBox { ItemsSource = werte.ToList(), MinWidth = 160 });
        if (aktuell != null) box.SelectedItem = aktuell;
        if (box.SelectedIndex < 0 && box.Items.Count > 0) box.SelectedIndex = 0;
        return box;
    }
    public static T Gewaehlt<T>(ComboBox box) =>
        box.SelectedItem is T t ? t : throw new Planungsfehler("Bitte einen Eintrag wählen.");
    public static DateOnly LiesDatum(DatePicker feld)
    {
        if (DateTime.TryParse(feld.Text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var datum) && datum.Year is >= 1900 and <= 9800)
            return DateOnly.FromDateTime(datum);
        throw new Planungsfehler("Bitte ein gültiges Datum zwischen 1900 und 9800 eingeben.");
    }
    public static int Ganz(TextBox feld, string name)
    {
        if (int.TryParse(feld.Text, out int n)) return n;
        throw new Planungsfehler($"{name}: Bitte eine ganze Zahl eingeben.");
    }
    public static decimal Zahl(TextBox feld, string name)
    {
        if (decimal.TryParse(feld.Text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.CurrentCulture, out var n) && n is >= -1000000 and <= 1000000) return n;
        throw new Planungsfehler($"{name}: Bitte eine gültige Zahl eingeben (Dezimaltrennzeichen Komma).");
    }
    public static TimeOnly Zeit(TextBox feld)
    {
        if (TimeOnly.TryParseExact(feld.Text.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return t;
        throw new Planungsfehler("Die Uhrzeit muss im Format HH:mm angegeben werden.");
    }
}
