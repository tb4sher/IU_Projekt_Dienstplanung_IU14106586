using System.Globalization;
using System.Windows;
using Dienstplanung.Infrastructure;

namespace Dienstplanung.Desktop;

public partial class App : Application
{
    private Dateispeicher? speicher;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var kultur = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("de-DE")));
        try
        {
            string ordner = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DienstplanungDepot");
            speicher = new Dateispeicher(ordner);
            MainWindow = new MainWindow(speicher, new Systemdatum());
            MainWindow.Show();
        }
        catch (Exception)
        {
            MessageBox.Show("Der lokale Datenbestand kann nicht geöffnet werden. Bitte eine zweite laufende Sitzung schließen und Datenzugriff sowie Datei prüfen.", "Dienstplanung");
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e) { speicher?.Dispose(); base.OnExit(e); }
}
