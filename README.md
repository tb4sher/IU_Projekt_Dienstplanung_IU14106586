# Dienstplanung für ein regionales Zustelldepot

Mit der Windows-Anwendung plant der Teamleiter die Dienste für rund 25 Beschäftigte. Aus Personalbedarf, Abwesenheiten und Qualifikationen entsteht ein Wochenvorschlag. Offene Plätze und Konflikte lassen sich direkt im Plan prüfen. Nach dem Abschluss kann der Teamleiter bei einem Ausfall Ersatz zuweisen und den Plan als CSV exportieren.

[Gesamtdokumentation für Phase 2 (PDF)](docs/phase2/Acar-Emre_IU14106586_PSE_P2_Abgabe.pdf) · [Windows-Anwendung](Auslieferung/Windows) · [Beispieldaten](Auslieferung/Windows/Beispieldaten/Beispieldepot.json)

## Anwendung starten

1. Das Repository über **Code → Download ZIP** herunterladen und vollständig entpacken.
2. Unter Windows 10 oder 11 (x64) mit installierter **.NET 10 Desktop Runtime (x64)** im Ordner `Auslieferung/Windows` die Datei **Dienstplanung.Desktop.exe** starten. Die Bibliotheken und der Unterordner `Beispieldaten` müssen neben der Anwendung bleiben.

## Einen Planungskonflikt nachvollziehen

**Achtung** – das Laden der Beispieldaten ersetzt nach Bestätigung den gesamten lokalen Datenbestand. Bei vorhandenen Plänen zuerst die unten beschriebene Sicherung erstellen.

1. Unter **Einstellungen** auf **Beispieldaten laden** klicken. Die drei Beispielwochen werden am aktuellen Datum ausgerichtet. Die beiden Vorwochen sind abgeschlossen.
2. Im Konfliktbericht den Hinweis **GR-03** zu Alex Alster doppelt anklicken. Alex ist am Montag trotz Urlaubs im Frühdienst eingetragen.
3. Im Wochenplan **Plan erzeugen** wählen und das Ersetzen des Entwurfs bestätigen. Prüfen, ob der Frühdienst jetzt den Urlaub berücksichtigt. Bei Bedarf die Besetzung per Doppelklick ändern.
4. **Abschließen** wählen, die Zahl der Konflikte und offenen Plätze prüfen und bestätigen. Anschließend den Plan über **CSV exportieren** speichern.

## Lokale Daten sichern

Der Datenbestand liegt unter `%LOCALAPPDATA%\DienstplanungDepot\dienstplanung.json`. Für eine Sicherung die Anwendung schließen und die Datei kopieren. Sie enthält personenbezogene Daten und gehört nicht in die Versionsverwaltung. Die Sitzungsdatei verhindert parallele Bearbeitung. Beschädigte Bestände werden beim Start zurückgewiesen.

## Projekt bauen und prüfen

Für die Entwicklung wird das .NET-10-SDK unter Windows benötigt. Die folgenden Befehle im Ordner mit `Dienstplanung.slnx` ausführen.

```powershell
dotnet build Dienstplanung.slnx -c Release
dotnet run --project tests/Dienstplanung.Pruefung -c Release -- --oberflaeche
dotnet run --project src/Dienstplanung.Desktop
```

Das Prüfprogramm verwendet ein festes Datum am Jahreswechsel und getrennte temporäre Daten. Der Schalter `--oberflaeche` prüft zusätzlich alle neun Ansichten im WPF-Layout und den Wochenwechsel. Für eine neue Windows-Auslieferung ohne lokale Debugpfade auf Windows x64 den folgenden Befehl ausführen.

```powershell
dotnet publish src/Dienstplanung.Desktop -c Release --self-contained false -p:DebugType=None -p:DebugSymbols=false -o Auslieferung/Windows
```

## Aufbau

- `src/Dienstplanung.Core` enthält Datenmodell, Validierung, Kandidatenauswahl, Konfliktbericht und Zustandsübergänge.
- `src/Dienstplanung.Infrastructure` übernimmt Dateispeicherung, Systemdatum und CSV-Ausgabe.
- `src/Dienstplanung.Desktop` enthält Hauptfenster, Navigation und Eingabedialoge.
- `tests/Dienstplanung.Pruefung` enthält die automatisierten Prüfgruppen.
- [Diagramme](docs/diagrams) und [Phase 2](docs/phase2) enthalten die fachlichen Modelle, die Architekturdiagramme und die Projektdokumentation.

## Bekannte Grenzen

Die Berechnung verwendet lokale Uhrzeiten und berücksichtigt die Zeitumstellung bei Nachtschichten bisher nicht. Erneuerte Unterweisungen können die Anzeige früherer Konflikte verändern. Geänderte Wochenstunden wirken sich rückwirkend auf die Sollanteile aus. Abschnitt 4.4 der Gesamtdokumentation beschreibt die Auswirkungen.
