# Funktionsprüfung der Windows-Auslieferung

## Abgabestand vom 14.12.2026

Der Release-Build lief ohne Warnungen und Fehler. Mit den ausgelieferten Bibliotheken bestanden alle 13 Prüfgruppen einschließlich der neun WPF-Ansichten. Im ergänzenden Test bestanden 53 von 55 Einzelprüfungen. Die beiden bekannten Grenzen bei erneuerten Unterweisungen und der Zeitumstellung blieben reproduzierbar.

### Nachprüfung der Schichtart (GR-17)

Nach dem Laden des Beispieldepots für die Woche ab dem 14.12. enthielt die abgeschlossene Vorwoche 23 Zuweisungen. Die Deaktivierung der Schichtart „Frühdienst“ erzeugte im früheren Stand 17 rückwirkende Hinweise. Der neue Test reproduzierte den Fehler vor der Korrektur.

Beim Abschluss und bei einer Ersatzzuweisung hält die Anwendung jetzt neben dem Status der Person auch den damaligen Aktivstatus der Schichtart fest. Der erneute Versuch ergab nach der Deaktivierung und dem Neustart 23 unveränderte Zuweisungen und keinen neuen Hinweis. In einer neu angelegten Woche stand ausschließlich der Nachtdienst zur Verfügung.

Die zusätzliche Prüfgruppe kontrolliert außerdem den Entwurf, den abgebrochenen Abschluss, die Sperre bei der Ersatzsuche, die Wiederaktivierung und ältere Datensätze ohne gespeicherten Schichtartstatus. War die Schichtart beim Abschluss bereits deaktiviert, bleibt der damalige Konflikt auch nach der Wiederaktivierung sichtbar.

### Messung zur Abgabe

Im Prüffall mit 30 Beschäftigten dauerte die Planung einschließlich Konfliktbericht im Fachkern 4 ms. Der langsamste der neun Ansichtswechsel benötigte 668 ms. Die Planung der Folgewoche über die Oberfläche einschließlich Speichern, Bericht und Layout dauerte 293 ms. Die Einzelmessungen enden nach dem Layout und erlauben keine Aussage über den Zeitgewinn gegenüber der Tabellenplanung.

## Prüfstand vom 12.12.2026

Der separate Release-Build aus den vier Projektdateien für GitHub lief ohne Warnungen und Fehler. Die Auslieferung enthält die Windows-Anwendung, drei Projektbibliotheken, die Laufzeitkonfiguration, die Abhängigkeitsliste und das Beispieldepot.

Mit den ausgelieferten Bibliotheken bestanden alle zwölf Prüfgruppen einschließlich der neun WPF-Ansichten. Im zusätzlichen Durchlauf bestanden 53 von 55 Einzelprüfungen. Auch nach dem erneuten Öffnen war der importierte Demoentwurf vorhanden. Die unten beschriebenen Befunde zu GR-01 und GR-06 ließen sich reproduzieren. Die spätere Deaktivierung führte zu keinem neuen Konflikt im abgeschlossenen Plan.

| Einzelmessung mit 30 Beschäftigten | Entwicklungsversion vom 12.12. | Windows-Auslieferung vom 12.12. |
| --- | ---: | ---: |
| Fachkern mit Konfliktbericht | 6 ms | 5 ms |
| Langsamster Wechsel zwischen den neun Ansichten | 671 ms | 466 ms |
| Planerzeugung über die Oberfläche einschließlich Speichern, Bericht und Layout | 238 ms | 252 ms |

Die Laufzeiten schwanken zwischen einzelnen Durchläufen. Die Messung endet nach der Layoutberechnung und erfasst weder die Ausgabe auf dem Bildschirm noch die Bearbeitungszeit des Teamleiters.

## Erster Prüfstand vom 19.11.2026

**19.11.2026 · Windows 11 x64 · .NET 10 · deutsche Eingabeformate**

Die korrigierte Windows-Auslieferung bestand alle elf Prüfgruppen des Projekts. Im zusätzlichen Funktionstest bestanden **52 von 54 Einzelprüfungen**. Die zwei bekannten Grenzen betreffen die Zeitumstellung und erneuerte Unterweisungen. Der Release-Build lief mit null Warnungen und null Fehlern. Alle Läufe verwendeten eigene Datenordner mit fiktiven Personen.

## Bekannte Grenzen in Phase 2

| Fall | Reproduktion | Beobachtung und Bedeutung |
| --- | --- | --- |
| Maximale Schichtdauer bei Zeitumstellung (GR-06) | Nachtdienst im deutschen Depot vom 24.10.2026 um 22 Uhr bis 25.10.2026 um 06 Uhr. Keine Pause, Höchstwert 8,5 Stunden. | In der Nacht zur Winterzeit vergehen neun Stunden. Die Regelprüfung rechnet mit acht und meldet keine Überschreitung. Das konkretisiert die in Kapitel 4.4 genannte Grenze der lokalen Zeitrechnung. |
| Erneuerte Unterweisung in einem abgeschlossenen Plan (GR-01) | Person mit gültiger Unterweisung einer Nachtschicht zuweisen, Woche abschließen und später den Stichtag der Unterweisung erneuern. Den Bericht der früheren Woche öffnen. | Vor der Erneuerung ist der Nachweis gültig. Danach kennzeichnet der Bericht dieselbe Zuweisung als harten Verstoß. Die gespeicherte Zuordnung besteht weiter, der frühere Nachweisstichtag ist überschrieben. |

## Nachprüfung der Deaktivierung (GR-08)

Im ersten Lauf bestanden 50 von 53 Einzelprüfungen. Eine Deaktivierung löste damals rückwirkend einen Konflikt in einer abgeschlossenen Woche aus. Im Wiederholungstest wurde die Person über den Beschäftigtendialog deaktiviert. Nach einem Neustart zeigte der Wochenplan weiterhin ihre Zuweisung und den bereits bestätigten Übersteuerungshinweis. Ein neuer GR-08-Konflikt trat nicht auf.

War die Person schon beim Abschluss inaktiv, bleibt dieser Konflikt auch nach einer Reaktivierung sichtbar. Für neue Zuweisungen und Ersatz gilt der aktuelle Status. Bei einer Ersatzzuweisung hält der Plan den Status der Ersatzperson fest. Bei Altplänen ohne gespeicherten Aktivstatus ist der frühere Wert unbekannt. Allein aus einer heutigen Deaktivierung leitet der Bericht dort keinen Verstoß ab. Die übrigen Kriterien von GR-08 gelten weiterhin.

## Prüfweg und Abdeckung

Die Dialogprüfung verwendete das ausgelieferte Hauptfenster, seine Schaltflächen und Formulare sowie die echten Bestätigungs- und Windows-Speicherdialoge. Übernommen wurden die Projektstile und ein festes Testdatum. Ein separater Dateispeicher erlaubte einen Neustart mit denselben Testdaten. Kontrolliert wurden sowohl sichtbare Meldungen als auch gespeicherte Daten und der Inhalt der exportierten CSV. Weitere Grenzfälle wurden direkt mit dem ausgelieferten Fachkern geprüft.

- **Stammdaten und Wünsche.** Pflichtfelder, doppelte Personalnummer mit Leerzeichen und abweichender Großschreibung, Dezimalkomma, Nachweis und Warnfrist, identische Beginn- und Endzeiten, Pause in voller Schichtlänge, negative Stunden, überlappende Abwesenheit, Ersetzen eines Tageswunsches und Inaktivfilter.
- **Wochenplanung.** Kopie der Bedarfsvorlage, Unterbesetzung, Konfliktgruppierung, Abbruch und Bestätigung der Neugenerierung. Ein offener Bedarf führte zum Zuweisungsdialog. Die Rückfrage zur Übersteuerung wurde einmal abgelehnt und einmal bestätigt. Anschließend wurde die dauerhafte Kennzeichnung geprüft.
- **Abschluss und Ausgabe.** Abschluss trotz offenen Bedarfs, Abbruch des Abschlusses, Schutz verwendeter Schichtzeiten, Neustart, CSV mit Umlaut und Semikolon über den Dateiauswahldialog sowie Exportmöglichkeit für eine vergangene abgeschlossene Woche.
- **Fachliche Grenzwerte.** Eintrittsdatum und Aktivstatus bei der Kandidatenauswahl, Nettodauer und Ruhezeit genau an und knapp jenseits der Grenze, Abwesenheit am Folgetag, sieben Arbeitstage über die Wochengrenze, Rangfolge aus Sollrückstand, Wunsch und Personalnummer sowie exakt ein zulässiger Ersatzplatz je Ausfall.
- **Variierte Planungen.** 32 Wochen mit 12 bis 30 Personen, unterschiedlichen Bedarfen und Abwesenheiten. Pro Woche wurde zweimal erzeugt und geprüft, dass die Belegung reproduzierbar bleibt, kein Platz überbesetzt wird und der Bericht keine harten Regelverstöße enthält.

Im erneuten 30-Personen-Test betrug die Zeit bis zum WPF-Layout beim langsamsten Ansichtswechsel 434 ms. Planerzeugung einschließlich Speicherung, Bericht und Layout dauerte 236 ms. Es handelt sich um Einzelmessungen auf dem Testrechner. Die tatsächliche Zeitersparnis bei der Arbeit im Depot, unbegleitete Bedienbarkeit und Windows 10 waren nicht Gegenstand dieses Laufs.

## Zusätzliche Einzelprüfungen mit positivem Ergebnis

1. Leerer Start ohne Daten
2. Pflichtfelder bleiben zur Korrektur geöffnet
3. Negative Wochenstunden abgelehnt
4. Person mit Dezimalkomma gespeichert
5. Doppelte Personalnummer trotz Schreibung/Leerzeichen abgewiesen
6. Nachweis mit Frist zugeordnet
7. Fristwarnung vor Ablauf sichtbar
8. Gleiche Schichtzeiten abgewiesen
9. Pause in voller Schichtlänge abgewiesen
10. Nachtschicht mit Anforderung und Vorlage gespeichert
11. Geänderter Tageswunsch ersetzt ersten Wunsch
12. Umgekehrter Zeitraum abgewiesen
13. Überlappung am gemeinsamen Endtag abgewiesen
14. Nullwert eines Regelparameters abgewiesen
15. Regeländerung gespeichert
16. Vorlagenänderung wirkt erst auf neue Woche
17. Automatik beachtet Nachweis und zeigt offenen Platz
18. Konfliktgruppierung umschaltbar
19. Abbruch vor Neugenerierung lässt Datendatei unverändert
20. Ersetzen nach Bestätigung
21. Offener Bedarf führt zum passenden Dialog mit gekennzeichneter Übersteuerung
22. Abgelehnte Übersteuerung erhält die Besetzung
23. Bestätigte Übersteuerung erscheint in Besetzung und Konfliktbericht
24. Abbruch des Abschlusses belässt Entwurf
25. Abschluss trotz Unterbesetzung mit Datum
26. Verwendete Schichtzeit im abgeschlossenen Plan geschützt
27. Neustart aus derselben Datei
28. CSV enthält Umlaute und korrekt maskiertes Semikolon
29. Abbruch beim Laden von Beispielen schützt Bestand
30. Bestätigtes Laden ersetzt Bestand vollständig
31. Inaktive Person bleibt erhalten und aus Liste ausgeblendet
32. Filter zeigt deaktivierte Beschäftigte
33. Vergangene abgeschlossene Woche bietet Export und keine Planbearbeitung
34. Deaktivierte Schichtart auch manuell ausgeschlossen
35. Deaktivierte Person auch manuell ausgeschlossen
36. Kein Einsatz vor Eintritt
37. Person mit null Wochenstunden nicht planbar
38. Zweite Schicht mit demselben Starttag auch manuell gesperrt
39. Nettodauer genau am Maximum zulässig
40. Nettodauer knapp über Maximum ausgeschlossen
41. Ruhezeit exakt am Grenzwert über Wochengrenze zulässig
42. Ruhezeit knapp unter Grenze erkannt
43. Folgetagsabwesenheit schließt manuelle Nachtschicht aus
44. Manuell eingefügter siebter Arbeitstag zwischen zwei Blöcken erkannt
45. Personalnummer löst vollständigen Gleichstand auf
46. Wunsch schlägt Personalnummer bei gleichem Sollrückstand
47. Fairnessrückstand schlägt Wunsch
48. Auswertung abgeschlossener Wochen ignoriert laufenden Entwurf
49. Ein Ausfall gibt exakt einen Ersatzplatz frei
50. 32 variierte Wochen: harte Regeln, Besetzungsgrenzen, Wiederholbarkeit
51. Spätere Deaktivierung löst im Fachkern keinen rückwirkenden GR-08-Konflikt aus
52. Deaktivierung über den Beschäftigtendialog, Neustart und Anzeige des abgeschlossenen Plans

## Geprüfte Auslieferung vom 19.11.2026

- Dienstplanung.Core.dll · SHA-256 `eff17a13ba99a660098bb1e26182c7c008585caa767263fd4e84539db45853b9`
- Dienstplanung.Desktop.dll · SHA-256 `74210341cd8a9f4008f34b4b39fd98f70042f1fb296affb41ad22a0a07e4f27f`
- Dienstplanung.Infrastructure.dll · SHA-256 `0be0168f8ceb4adcbb164461773a705dbf162f147f2ba345faf56daca0f1681b`

## Nachprüfung des Beispielimports am 21.11.2026

Die Windows-Auslieferung lädt den vollständigen Demobestand aus der mitgelieferten Datei. Geprüft wurden der Abbruch der Rückfrage, das bestätigte Ersetzen des Testbestands und das erneute Öffnen nach einem Neustart. Ein zusätzlicher Test prüfte die Datumsverschiebung über den Jahreswechsel, beide Qualifikationsfristen, drei Qualifikationstypen, zwei abgeschlossene Vorwochen und die Konflikte im aktuellen Entwurf. Ein fehlerhafter Import ließ den gespeicherten Bestand intakt.

Alle zwölf Prüfgruppen bestanden. Im ergänzenden Funktionstest bestanden 53 von 55 Einzelprüfungen. Die zwei Befunde betrafen die oben beschriebenen Grenzen bei Zeitumstellung und Unterweisung.
