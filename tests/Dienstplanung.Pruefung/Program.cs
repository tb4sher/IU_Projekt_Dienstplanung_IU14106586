using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Dienstplanung.Core;
using Dienstplanung.Desktop;
using Dienstplanung.Infrastructure;
using static Dienstplanung.Core.Planungsservice;

namespace Dienstplanung.Pruefung;

internal static class Program
{
    private static readonly DateOnly Montag = new(2026,12,28);
    private static void Muss(bool ergebnis, string text)
    {
        if (!ergebnis) throw new InvalidOperationException(text);
    }
    private static void Abgelehnt(Action a)
    {
        try { a(); }
        catch (Planungsfehler) { return; }
        throw new InvalidOperationException("Ungültige Operation wurde angenommen.");
    }
    private static (Planungsdaten Daten, Planungswoche Woche) Basis(int personen = 25)
    {
        var d = Beispieldaten.Erstellen(Montag,personen);
        return (d,d.Woche(Montag));
    }
    [STAThread]
    private static int Main(string[] args)
    {
        (string Name, Action Ablauf)[] faelle = [
            ("Beispieldaten und Konfliktbericht", Beispiel),
            ("Mitgelieferte Beispieldatei laden, verwerfen und erneut öffnen", BeispielimportPruefen),
            ("Nachtschicht: Qualifikation, Abwesenheit, Mitternachtsgrenze", Nacht),
            ("Ruhezeit und Arbeitstage über Jahreswechsel", Jahreswechsel),
            ("Erzeugung, Wiederholung, Übersteuerungsgrenzen", Planung),
            ("Sollanteil mit laufendem Entwurf und abgeschlossener Historie", Fairness),
            ("Abschluss, Ausfall, Ersatz und Vergangenheit", Abschluss),
            ("Aktivstatus der Person im Entwurf, nach Abschluss und bei Ersatz", Aktivstatus),
            ("Schichtart im Entwurf, nach Abschluss, bei Ersatz und in Altplänen", Schichtartstatus),
            ("Bedarfskopie und Eingabevalidierung", Eingaben),
            ("Dateitausch, Neustart, zweite Sitzung und CSV", Speicherung),
            ("30 Personen, sieben Tage und zwei historische Wochen", Laufzeit)
        ];
        try
        {
            foreach (var (name,ablauf) in faelle) { ablauf(); Console.WriteLine($"OK  {name}"); }
            if (args.Contains("--oberflaeche")) { Oberflaeche(); Console.WriteLine("OK  Neun WPF-Ansichten, Wochenwechsel und Planerzeugung über die Oberfläche"); }
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
    private static void Beispiel()
    {
        var (d,w) = Basis();
        Datenpruefung.Pruefen(d);
        var b = Regelpruefer.Bericht(d,w);
        Muss(d.Personal.Count == 25 && d.Wochen.Count(x => x.Abschluss != null) == 2, "Stammdaten/Historie");
        foreach (var g in new[]{"Hart","Bedarf","Übersteuerung"}) Muss(b.Any(k => k.Gruppe == g),g);
    }
    private static void BeispielimportPruefen() => MitTestordner(pfad =>
    {
        var vorlage = Path.Combine(AppContext.BaseDirectory, "Beispieldaten", Beispielimport.Dateiname);
        var sonntag = Montag.AddDays(6); // Der Entwurf liegt im alten ISO-Jahr, der Testtag im neuen Kalenderjahr.
        var d = Beispielimport.Lesen(vorlage, sonntag);
        var entwurf = d.Woche(Montag);
        var vorwochen = new[] { d.Woche(Montag.AddDays(-14)), d.Woche(Montag.AddDays(-7)) };
        Muss(d.Personal.Count == 25 && d.Personal.Select(p => p.Wochenstunden).Distinct().Count() > 1, "Vertragsumfänge.");
        Muss(d.Qualifikationen.Select(q => q.Typ).Distinct().Count() == 3, "Drei Qualifikationstypen.");
        var fristen = d.Personal.SelectMany(p => p.Nachweise.Select(n => d.Qualifikationen.Single(q => q.Id == n.Key).Frist(n.Value))).ToList();
        Muss(fristen.Any(f => f < sonntag) && fristen.Any(f => f >= sonntag && f <= sonntag.AddDays(d.Regeln.Warnfrist)), "Beide Fristfälle.");
        Muss(entwurf.Abschluss == null && vorwochen.All(w => w.Abschluss < Montag && w.Schichten.Any(s => s.Besetzung.Count > 0)),
            "Bearbeitbarer Entwurf und belegte Vorwochen.");
        var bericht = Regelpruefer.Bericht(d, entwurf);
        Muss(bericht.Any(k => k.Gruppe == "Hart") && bericht.Any(k => k.Gruppe == "Bedarf"), "Konflikte und offener Bedarf.");
        var spaeter = Beispielimport.Lesen(vorlage, sonntag.AddDays(7));
        Muss(spaeter.Abwesenheiten[0].Von == d.Abwesenheiten[0].Von.AddDays(7) &&
            spaeter.Wuensche[0].Tag == d.Wuensche[0].Tag.AddDays(7) && spaeter.Woche(Montag.AddDays(7)).Abschluss == null,
            "Auch Abwesenheiten und Wunschtermin müssen mit der Woche wandern.");
        using (var store = new Dateispeicher(pfad))
        {
            store.Speichern(d);
            var kaputt = Path.Combine(pfad, "unvollstaendig.json");
            File.WriteAllText(kaputt, "{}");
            Abgelehnt(() => store.Speichern(Beispielimport.Lesen(kaputt, sonntag)));
        }
        using var neu = new Dateispeicher(pfad);
        Muss(neu.Stand.Wochen.Count == 3 && neu.Stand.Personal[0].Id == d.Personal[0].Id, "Gespeicherter Beispielbestand.");
    });
    private static void Nacht()
    {
        var (d,w) = Basis();
        var s = w.Schichten.Single(s => s.Tag == Montag && d.Art(s.Art).Name == "Nachtdienst");
        var art = d.Art(s.Art); var p = d.Personal[3];
        var q = d.Qualifikationen.Single(q => q.Typ == Qualifikationstyp.Befristet);
        art.Anforderungen.Add(q.Id); p.Nachweise[q.Id] = Montag;
        d.Abwesenheiten.Add(new(p.Id,Montag.AddDays(1),Montag.AddDays(1),Abwesenheitsart.Urlaub));
        var verstoss = Regelpruefer.HarteRegeln(d,s,p);
        Muss(verstoss.Any(k => k.Regel == "GR-01") && verstoss.Any(k => k.Regel == "GR-03"), "Nachtschicht ragt in Folgetag.");
        art.Ende = TimeOnly.MinValue;
        Muss(!Regelpruefer.HarteRegeln(d,s,p).Any(k => k.Regel is "GR-01" or "GR-03"),"Exklusives Ende um Mitternacht.");
    }
    private static void Jahreswechsel()
    {
        var (d,w) = Basis();
        var p = d.Personal[4]; var typ = d.Arten[1];
        var folge = Anlegen(d,Montag.AddDays(7),Montag);
        var danach = folge.Schichten.First(s => s.Tag == folge.Montag && s.Art == d.Arten[0].Id);
        danach.Besetzung.Add(new(p.Id,false));
        var sonntag = w.Schichten.Single(s => s.Tag == Montag.AddDays(6) && s.Art == typ.Id);
        d.Regeln.Arbeitstage = 1;
        var b = Regelpruefer.HarteRegeln(d,sonntag,p);
        Muss(b.Any(k => k.Regel == "GR-05") && b.Any(k => k.Regel == "GR-07"),"Folgewoche fehlt im Kontext.");
    }
    private static void Planung()
    {
        var (d,w) = Basis(); Abgelehnt(() => Erzeugen(d,w,Montag,false));
        Erzeugen(d,w,Montag,true);
        string Signatur() => string.Join("|",w.Schichten.SelectMany(s => s.Besetzung.Select(z => z.Person)));
        var stand = Signatur(); Erzeugen(d,w,Montag,true);
        Muss(Signatur() == stand && !Regelpruefer.Bericht(d,w).Any(k => k.Gruppe == "Hart"),"Automatik erzeugt harten Konflikt oder instabilen Plan.");
        var s = w.Schichten[0]; s.Besetzung.Clear(); var p = d.Personal[0];
        Abgelehnt(() => Zuweisen(d,w,s,p.Id,Montag,true)); // Abwesenheit kann nie übersteuert werden.
        d.Abwesenheiten.Clear();
        Abgelehnt(() => Zuweisen(d,w,s,p.Id,Montag,false));
        Zuweisen(d,w,s,p.Id,Montag,true);
        Muss(s.Besetzung.Single().Uebersteuert,"Dauerhafte Kennzeichnung fehlt.");
    }
    private static void Fairness()
    {
        var (d,w) = Basis(); var s = w.Schichten.First(s => d.Art(s.Art).Ausgleich);
        var person = d.Personal[4];
        var vorher = Regelpruefer.Verteilung(d,w,false);
        s.Besetzung.Add(new(person.Id,false));
        var nachher = Regelpruefer.Verteilung(d,w,true);
        Muss(nachher.Sum(a => a.Ist) == vorher.Sum(a => a.Ist) + 1,"Ist im Entwurf.");
        Muss(Math.Abs(nachher.Sum(a => a.Soll) - vorher.Sum(a => a.Soll) - 1) < 0.00001m,"Soll im Entwurf.");
        Muss(Regelpruefer.Verteilung(d,w,false).SequenceEqual(vorher),"Historische Auswertung berücksichtigt Entwürfe.");
    }
    private static void Abschluss()
    {
        var (d,w) = Basis(); var s = w.Schichten[0]; var p = s.Besetzung[0].Person;
        Abgelehnt(() => Abschliessen(d,w,Montag,false)); Abschliessen(d,w,Montag,true);
        Abgelehnt(() => Entfernen(w,s,p,Montag,false));
        Abgelehnt(() => Zuweisen(d,w,s,d.Personal[2].Id,Montag,true));
        Entfernen(w,s,p,Montag,true); Abgelehnt(() => Zuweisen(d,w,s,p,Montag,true));
        var neu = Regelpruefer.Kandidaten(d,w,s,false)[0].Person.Id;
        Zuweisen(d,w,s,neu,Montag,false);
        Muss(s.Ersatzplaetze == 0 && s.Besetzung.Single().Person == neu,"Ersatzzuweisung.");
        Abgelehnt(() => Entfernen(w,s,neu,Montag.AddDays(7),true));
        w.Abschluss = null; Abgelehnt(() => Erzeugen(d,w,Montag.AddDays(7),true));
    }
    private static void Aktivstatus() => MitTestordner(pfad =>
    {
        var (d,w) = Basis();
        var schicht = w.Schichten[0];
        schicht.Besetzung.Clear();
        var kandidaten = Regelpruefer.Kandidaten(d,w,schicht,false);
        var aktiv = kandidaten[0].Person;
        var inaktiv = kandidaten[1].Person;
        var ersatz = kandidaten[2].Person;
        bool HatStatuskonflikt(Guid id) =>
            Regelpruefer.Bericht(d,w).Any(k => k.Schicht == schicht && k.Person == id && k.Regel == "GR-08");

        Zuweisen(d,w,schicht,aktiv.Id,Montag,false);
        Zuweisen(d,w,schicht,inaktiv.Id,Montag,false);
        inaktiv.Aktiv = false;
        Abgelehnt(() => Abschliessen(d,w,Montag,false));
        Muss(schicht.Besetzung.All(z => z.AktivBeiFreigabe is null) && HatStatuskonflikt(inaktiv.Id),
            "Abgebrochener Abschluss muss den aktuellen Entwurf erhalten.");
        Abschliessen(d,w,Montag,true);
        aktiv.Aktiv = false;
        inaktiv.Aktiv = true;
        Muss(!HatStatuskonflikt(aktiv.Id) && HatStatuskonflikt(inaktiv.Id), "Status beim Abschluss maßgeblich.");

        var folgewoche = Anlegen(d,Montag.AddDays(7),Montag);
        var neu = folgewoche.Schichten[0];
        Muss(!Regelpruefer.Kandidaten(d,folgewoche,neu,false).Any(k => k.Person.Id == aktiv.Id),
            "Automatik bietet inzwischen deaktivierte Person an.");
        Abgelehnt(() => Zuweisen(d,folgewoche,neu,aktiv.Id,Montag,true));
        Entfernen(w,schicht,inaktiv.Id,Montag,true);
        ersatz.Aktiv = false;
        Abgelehnt(() => Zuweisen(d,w,schicht,ersatz.Id,Montag,true));
        ersatz.Aktiv = true;
        Zuweisen(d,w,schicht,ersatz.Id,Montag,false);
        ersatz.Aktiv = false;

        using (var speicher = new Dateispeicher(pfad)) speicher.Speichern(d);
        using var geladen = new Dateispeicher(pfad);
        d = geladen.Stand;
        w = d.Woche(Montag);
        schicht = w.Schichten[0];
        Muss(schicht.Besetzung.All(z => z.AktivBeiFreigabe == true) &&
            !HatStatuskonflikt(aktiv.Id) && !HatStatuskonflikt(ersatz.Id), "Abschluss und Ersatz nach Neustart.");

        var alterEintrag = System.Text.Json.JsonSerializer.Deserialize<Zuweisung>(
            $$"""{"Person":"{{aktiv.Id}}","Uebersteuert":false}""")!;
        schicht.Besetzung[0] = alterEintrag;
        Muss(alterEintrag.AktivBeiFreigabe is null && !HatStatuskonflikt(aktiv.Id), "Unbekannter Altstatus.");
        d.Person(aktiv.Id).Eintritt = schicht.Tag.AddDays(1);
        Muss(HatStatuskonflikt(aktiv.Id), "Eintrittsdatum muss auch bei älteren Plänen geprüft werden.");
    });
    private static void Schichtartstatus() => MitTestordner(pfad =>
    {
        var (d,w) = Basis();
        Erzeugen(d,w,Montag,true);
        var s = w.Schichten.First(x => x.Besetzung.Count >= 2);
        var art = d.Art(s.Art);
        bool Konflikt() => Regelpruefer.Bericht(d,w).Any(k => k.Schicht == s && k.Regel == "GR-17");

        art.Aktiv = false;
        Muss(Konflikt(), "Im Entwurf muss eine deaktivierte Schichtart auffallen.");
        Abgelehnt(() => Abschliessen(d,w,Montag,false));
        art.Aktiv = true;
        Muss(!Konflikt(), "Nach abgebrochenem Abschluss zählt der aktuelle Status.");
        Abschliessen(d,w,Montag,true);
        art.Aktiv = false;
        Muss(!Konflikt(), "Spätere Deaktivierung der Schichtart wirkt rückwirkend.");

        Entfernen(w,s,s.Besetzung[0].Person,Montag,true);
        Muss(Regelpruefer.Kandidaten(d,w,s,false).Count == 0 &&
            Regelpruefer.Kandidaten(d,w,s,true).Count == 0, "Deaktivierte Art bietet Ersatz an.");
        art.Aktiv = true;
        var ersatz = Regelpruefer.Kandidaten(d,w,s,false).First().Person.Id;
        art.Aktiv = false;
        Abgelehnt(() => Zuweisen(d,w,s,ersatz,Montag,true));
        art.Aktiv = true;
        Zuweisen(d,w,s,ersatz,Montag,false);
        art.Aktiv = false;
        using (var speichern = new Dateispeicher(pfad)) speichern.Speichern(d);
        using var geladen = new Dateispeicher(pfad);
        d = geladen.Stand;
        w = d.Woche(Montag);
        var tag = s.Tag;
        s = w.Schichten.Single(x => x.Art == art.Id && x.Tag == tag);
        Muss(s.Besetzung.Any(z => z.Person == ersatz) &&
            s.Besetzung.All(z => z.ArtAktivBeiFreigabe == true) && !Konflikt(), "Ersatz nach Neustart.");

        // Ältere Dateien kennen den Status der Schichtart bei Freigabe noch nicht.
        s.Besetzung[0] = new Zuweisung(s.Besetzung[0].Person,false);
        Muss(!Konflikt(), "Unbekannter Altstatus darf keinen rückwirkenden Verstoß erzeugen.");

        (d,w) = Basis();
        Erzeugen(d,w,Montag,true);
        s = w.Schichten.First(x => x.Besetzung.Count > 0);
        d.Art(s.Art).Aktiv = false;
        Abschliessen(d,w,Montag,true);
        d.Art(s.Art).Aktiv = true;
        Muss(Konflikt(), "Eine bei Abschluss inaktive Schichtart muss erkennbar bleiben.");
    });
    private static void Eingaben()
    {
        var (d,w) = Basis(); var a = d.Arten[0]; var zuvor = w.Schichten.First().Bedarf;
        a.Vorlage[0]++; Muss(w.Schichten.First().Bedarf == zuvor,"Bedarf der Woche geändert.");
        Abgelehnt(() => Anlegen(d,Montag.AddDays(2),Montag));
        d.Regeln.Toleranz = 0; Abgelehnt(() => Datenpruefung.Pruefen(d)); d.Regeln.Toleranz = 1;
        d.Abwesenheiten.Add(d.Abwesenheiten[0]); Abgelehnt(() => Datenpruefung.Pruefen(d)); d.Abwesenheiten.RemoveAt(1);
        d.Personal[1].Personalnummer = d.Personal[0].Personalnummer; Abgelehnt(() => Datenpruefung.Pruefen(d));
    }
    private static void MitTestordner(Action<string> test)
    {
        var dir = Directory.CreateTempSubdirectory("Dienstplanung-Pruefung-");
        try { test(dir.FullName); }
        finally
        {
            // Der Test legt ausschließlich flache Dateien im eigenen Zufallsverzeichnis an.
            foreach (var datei in dir.EnumerateFiles()) datei.Delete();
            dir.Delete();
        }
    }
    private static void Speicherung() => MitTestordner(pfad =>
    {
        var (d,w) = Basis();
        using (var store = new Dateispeicher(pfad))
        {
            store.Speichern(d);
            try { using var parallel = new Dateispeicher(pfad); throw new InvalidOperationException("Zweite Sitzung zugelassen."); }
            catch (IOException) { }
            Abgelehnt(() => store.Aendern(kopie => kopie.Personal[0].Wochenstunden = -1));
            Muss(store.Stand.Personal[0].Wochenstunden > 0,"Ungültige Daten übernommen.");
            // Offene Datei ohne Schreibfreigabe simuliert ein gescheitertes Ersetzen.
            using (File.Open(Path.Combine(pfad,"dienstplanung.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                try { store.Aendern(kopie => kopie.Personal[0].Vorname = "Fehlversuch"); throw new InvalidOperationException("Dateitausch trotz Sperre."); }
                catch (IOException) { }
            }
            Muss(store.Stand.Personal[0].Vorname != "Fehlversuch","Speicherfehler hat den angezeigten Stand verändert.");
            store.Aendern(kopie => kopie.Personal[0].Vorname = "Ada");
        }
        using var neu = new Dateispeicher(pfad);
        Muss(neu.Stand.Personal[0].Vorname == "Ada" && neu.Stand.Wochen.Count == 3,"Neustart");
        var csv = Path.Combine(pfad,"export.csv");
        Abgelehnt(() => Planexport.Schreiben(csv,d,w,Montag));
        Abschliessen(d,w,Montag,true); Planexport.Schreiben(csv,d,w,Montag);
        var text = File.ReadAllText(csv);
        Muss(text.Contains("2026-W53;") && !text.Contains("GR-16"),"CSV");
    });
    private static void Laufzeit()
    {
        var (d,w) = Basis(30);
        var sw = Stopwatch.StartNew(); Erzeugen(d,w,Montag,true); var konflikte = Regelpruefer.Bericht(d,w); sw.Stop();
        Console.WriteLine($"    {w.Schichten.Count} Schichteinträge, {w.Schichten.Sum(s => s.Besetzung.Count)} Zuweisungen, {konflikte.Count} Hinweise: {sw.Elapsed.TotalMilliseconds:0} ms (Fachkern inkl. Bericht).");
        Muss(sw.Elapsed < TimeSpan.FromSeconds(10),"Zeitgrenze überschritten.");
    }
    private sealed class Testdatum : IHeutigesDatum { public DateOnly Heute => Montag; }
    private static void Oberflaeche() => MitTestordner(dir =>
    {
        var app = new App(); app.InitializeComponent();
        using var speicher = new Dateispeicher(dir); speicher.Speichern(Basis(30).Daten);
        var fenster = new MainWindow(speicher,new Testdatum());
        var navigation = (ListBox)fenster.FindName("Navigation"); var inhalt = (ContentControl)fenster.FindName("Inhalt");
        var wurzel = (FrameworkElement)fenster.Content;
        var max = TimeSpan.Zero;
        for (int i = 0; i < navigation.Items.Count; i++)
        {
            var sw = Stopwatch.StartNew();
            navigation.SelectedIndex = i; wurzel.Measure(new Size(1230,850)); wurzel.Arrange(new Rect(0,0,1230,850));
            wurzel.UpdateLayout(); Muss(inhalt.Content != null,"Fehlende Ansicht.");
            if (sw.Elapsed > max) max = sw.Elapsed;
        }
        Console.WriteLine($"    Ansichtswechsel inkl. WPF-Layout (ohne Bildschirmaufbau): maximal {max.TotalMilliseconds:0} ms.");
        navigation.SelectedIndex = 0;
        var panel = (WrapPanel)fenster.FindName("Aktionen");
        void Klicken(string name) => panel.Children.OfType<Button>().Single(b => Equals(b.Content,name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Klicken("Folgewoche ›");
        Muss(((TextBlock)fenster.FindName("Status")).Text.Contains("01/2027"),"ISO-Jahreswechsel in der Oberfläche.");
        Klicken("Woche anlegen");
        var zeit = Stopwatch.StartNew();
        Klicken("Plan erzeugen");
        wurzel.Measure(new Size(1230,850)); wurzel.Arrange(new Rect(0,0,1230,850)); wurzel.UpdateLayout();
        zeit.Stop();
        Muss(speicher.Stand.Woche(Montag.AddDays(7)).Schichten.Sum(s => s.Besetzung.Count) > 0,"Kein Plan über die Oberfläche gespeichert.");
        Console.WriteLine($"    Wochenplan erzeugen über WPF inkl. Speicherung, Bericht und Layout: {zeit.Elapsed.TotalMilliseconds:0} ms.");
        fenster.Close();
    });
}
