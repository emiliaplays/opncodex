# OpnCodex 0.10.0

OpnCodex ist ein unabhängiger Windows-Client für lokale Ollama-Modelle. Du kannst im Chat an einem Projekt arbeiten, Änderungen in Git prüfen und nach Freigabe mit Maus und Tastatur ein ausgewähltes Fenster bedienen. OpnCodex läuft ohne Anmeldung und ist keine offizielle OpenAI-App.

**[Windows x64 herunterladen · Vorabversion 0.10.0](https://github.com/emiliaplays/opncodex/releases/tag/v0.10.0)** · [Sicherheit](SECURITY.md) · [Tests und Grenzen](TESTS.md) · [Mitwirken](CONTRIBUTING.md)

## Entwickler

- glitchbyemilia (Emilia Blau) · Entwicklung und Projektleitung
- codex (GPT-6.3 Astra) · KI-Entwicklungsassistenz

Die Credits stehen im Programm unter Help → About OpnCodex und unten im Einstellungsmenü.

## Start

1. Windows x64, .NET 10 Desktop Runtime und Ollama werden benötigt. WebView2 Runtime ist für das interaktive Terminal und den eingebauten Browser erforderlich. Git für Windows, PowerShell, SSH, WSL und OpenCode werden je nach Funktion aufgerufen.
2. `OpnCodex-0.10.0-win-x64.zip` vollständig entpacken und `OpnCodex.exe` starten. Bei einem zweiten Start bitte das bereits geöffnete Fenster verwenden.
3. Einstellungen mit Strg+Komma öffnen. Unter Coding → Models zeigt Installed die tatsächlichen lokalen Tags. Discover bietet Downloads an. Die App startet eigenständig und erfordert keine Anmeldung. Sie ändert keine OpenAI- oder Codex-Anmeldedaten.
4. Unten rechts ein installiertes Modell auswählen oder die [optionalen Profile](#modelle) einrichten. Über Open project einen vertrauenswürdigen Ordner wählen. Zum Einstieg eine Frage stellen, etwa „Welche Dateien gehören zu diesem Projekt?“. Für reinen Chat den Projektzugriff ausschalten.

## Neu in 0.10.0

### Eingabefelder mit Computer Use bedienen

Unter Settings → Computer use die Option Accessible text einschalten und ein Fenster verbinden. Über den Fensternamen links die Vorschau öffnen. Controls liest zugängliche Elemente nach Prüfung ein. Ein erkanntes Feld im Auswahlmenü wählen, eine Zeile Text eingeben und Fill field verwenden. Klick und Tastatureingabe werden getrennt geprüft. Das Modell kann diese Funktion nach window_controls über window_fill anfordern.

In einem leeren Testdokument kannst du zum Beispiel schreiben „Ermittle die Eingabefelder und trage in das Dokument mit window_fill den Text Test 123 ein.“ OpnCodex prüft vor der Eingabe erneut, ob derselbe Steuerelementbezeichner am erwarteten Ort den Fokus hat. Bei einer Änderung erneut Controls verwenden. Die Texteingabe ersetzt vorhandenen Inhalt nur dann, wenn dieser markiert war. In dieser Version sind bis zu 500 Zeichen ohne Zeilenumbruch erlaubt.

Hide top of capture deckt die oberen 48, 96 oder 144 Pixel des skalierten Fensterbildes ab. Aktionen mit Mauskoordinaten sind dort gesperrt. Die Option betrifft auch Appshots über die Fensterwahl. Sie kann Tabtitel verdecken. Vor dem Senden die Vorschau und freizugebende Namen prüfen. Die Option filtert weder sämtliche Metadaten noch alle Tastatureingaben.

### Geräte offline koppeln

1. Auf beiden Windows-PCs unter Connections die öffentliche Karte des eigenen Profils exportieren und die Dateien zwischen den Geräten austauschen.
2. Auf jedem Gerät über Pair die Gegenkarte auswählen. Den angezeigten Fingerabdruck über einen getrennten, vertrauenswürdigen Weg vergleichen. Erst danach einen lokalen Namen vergeben.
3. Einen gespeicherten Chat auswählen. Unter Connections → Export chat den Text prüfen und als verschlüsselte .opnchat-Datei speichern. Die Übertragung der Datei erfolgt manuell.
4. Über Open file auf der Gegenseite als Text ansehen. Die App startet keine Programme und erteilt keine Fernsteuerungsrechte. Unpair entfernt das Gerät aus der Liste akzeptierter Absender. Bereits ausgehändigte Kopien bleiben beim Empfänger.

### Eigener Review-Server

Unter Codex Cloud ein eigenes Ollama-Ziel konfigurieren und externe Aufträge erlauben. Unter Code Review → Own Ollama reviewer den Diff gegen HEAD auswählen. Der Text ist auf 25.500 Zeichen Diff begrenzt. Er kann vertrauliche Daten enthalten. Vor dem Senden prüfen und bearbeiten. Erst die zweite Freigabe übermittelt den sichtbaren Text an den oben genannten Server. Dessen Antwort wird als Text angezeigt.

## Weitere Funktionen seit 0.9.0

| Einstieg | Funktion |
|---|---|
| Computer Use | Sichtbares Fenster nach Titel filtern und verbinden. Den Fensternamen unter „Fenster trennen“ anklicken, um die Vorschau zu öffnen. |
| Computer use → Accessible text | Gibt nach Prüfung zugängliche Namen und Mittelpunkte in Bildkoordinaten an das Modell weiter. |
| Configuration → Isolated edits | Ein lokaler Modellaufruf schlägt eine Alternative für eine Datei vor. Vor dem Anlegen der Git-Arbeitskopie und vor dem Schreiben ist je eine Freigabe erforderlich. |
| Plugins | Sechs integrierte Skills, Vorschau, Suche, eigene Markdown-Dateien und mehrere gespeicherte MCP-Programme. |
| Chatmenü → Share snapshot oder Profile → Share | Vorschau, eigenständige HTML-Datei oder zeitlich begrenzter Link für diesen PC. |
| Data controls | Links widerrufen oder automatisches Fortsetzen unterbrochener Modelldownloads aktivieren. Vorhandene Tags und abgebrochene Downloads werden übersprungen. |
| Automations → Continue Dots after exit | Optionaler lokaler Hintergrundprozess für das aktive Profil. Ohne Autostart oder Systemdienst. |
| General → Windows Sandbox | Projektdateien für eine eigene schreibgeschützte Gastumgebung vorbereiten. |

### Computer Use

In der Vorschau zuerst die Aktion und dann den Punkt wählen. Verfügbar sind Links-, Doppel- und Rechtsklick, Mausbewegung und Scrollen in beide Richtungen. Über das Textfeld lassen sich einzeilige Eingaben testen. Refresh aktualisiert das Bild. Die Vorschau sendet selbst keine Modellanfrage. Das Modell kann diese Werkzeuge bei verbundenem Fenster im Hauptchat anfordern. Jede Eingabe separat prüfen. Ein veralteter Dialog, ein geändertes Fenster oder fehlender Fokus können eine Aktion abbrechen. Die Aufnahme ist keine Garantie für einen unveränderten Fensterinhalt. Vor Anmeldungen und privaten Eingaben trennen.

### Isolierte Bearbeitung

Im Stammverzeichnis eines Git-Projekts nach Aktivierung beispielsweise „Erstelle in einer separaten Arbeitskopie mit isolated_edit eine Alternative für README.md, die den Startbefehl erklärt“ eingeben. Die Datei muss dem eingecheckten Stand entsprechen und darf höchstens 14.000 Zeichen enthalten. Die Aufgabe erzeugt einen eigenen Chat. Dort lassen sich Diff und Undo prüfen. Bei Abbruch nach dem Anlegen bleibt die Arbeitskopie zur Kontrolle bestehen. Die App führt keine automatische Zusammenführung durch.

Windows Sandbox ist eine getrennte manuelle Option. Export erzeugt unter dem lokalen Datenordner in sandbox eine Session.wsb und Kopien der ausgewählten Dateien. Die Konfiguration bindet diese unter C:\Work schreibgeschützt ein und deaktiviert Netzwerk und Zwischenablage. Für den Start wird die Windows-Sandbox-Komponente benötigt. Der gespeicherte Hostpfad gilt für diesen PC. Die normalen Werkzeuge bleiben im Windows-Benutzerkonto. [Microsoft-Dokumentation zur WSB-Konfiguration](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file).

### Datenfreigabe

Der lokale Link ist 15 Minuten gültig. Er ist mit einem zufälligen Pfad nur unter 127.0.0.1 abrufbar. Wer auf dem PC den Link besitzt, kann die Momentaufnahme bis zum Widerruf, Ablauf, Profilwechsel oder Beenden der App lesen. Bereits gespeicherte Kopien bleiben erhalten. Chattexte können Dateiinhalte enthalten. Es findet kein Upload statt. Für die Weitergabe an andere Personen die HTML-Datei vorab prüfen.

## Weitere Bedienfunktionen

| Einstieg | Funktion |
|---|---|
| Strg+Umschalt+K | Befehle und Einstellungen durchsuchen. 18 Kürzel unter Keyboard shortcuts ändern. |
| Strg+Umschalt+J | Zweiten Textchat öffnen, während der Hauptauftrag läuft. Strg+Enter sendet. Der Seitenchat verwendet das gewählte lokale Modell und bis zu zwölf vorherige Nachrichten. Ollama kann Anfragen nacheinander ausführen. |
| Unter einer Antwort | Kopieren, als Markdown speichern, vorlesen oder über das Menü an dieser Stelle verzweigen. Retry übernimmt die letzte Frage als bearbeitbaren Entwurf ohne Anhänge. |
| Configuration | Lokale Zusammenfassung älterer Beiträge, Rückfragen und freiwillige unabhängige Codeprüfung. Parallel checks erlaubt zwei angefragte Prüfer mit Lese- und Suchwerkzeugen im Projekt. |
| Appearance | Graphite, Black, Midnight, Light und Windows-Farbschema. Skalierung von 90 bis 125 Prozent. |
| Dot | Lokale Zeitpläne, Vorschau, Pause, einmalige Ausführung, Benachrichtigungen und letzte Ergebnisse. |
| General → Keep tasks running | Beim Schließen mit aktiven Aufgaben oder Zeitplänen minimieren. File → Exit beendet den Prozess. |

Die Zusammenfassung startet vor dem nächsten Auftrag, wenn ältere Nachrichten aus der Kontextauswahl fallen. Sie wird mit dem aktuellen Modell erzeugt und kann Fehler enthalten. Unter dem Chattitel zeigt Context summary die Notizen an. Die Originalnachrichten bleiben erhalten. Bei einem unerwarteten Abbruch kann die App den markierten Chat öffnen. Änderungen vor dem Fortsetzen prüfen. Keine automatische Wiederholung von Befehlen.

## Modelle

Der lokale Dienst wird unter http://127.0.0.1:11434 erwartet. Bei Offline-Anzeige Ollama starten und unter Model Providers auf Check klicken. Der aktive Chat merkt sich das Modell. Über das Dreipunktmenü und Set as default wird separat die Voreinstellung neuer Chats geändert.

Die drei getesteten Profile liegen als Modelfiles im Ordner `profiles`. Die Modellgewichte sind separat über Ollama erhältlich. Für die beiden 6.2-Profile in PowerShell im entpackten Ordner oder im Stammverzeichnis des Repositorys ausführen. Vorher mit `ollama list` prüfen, ob gleichnamige Profile bereits existieren. `ollama create` kann diese ersetzen.

```powershell
ollama pull gemma4:26b
ollama create local-astra:6.2 -f ./profiles/local-astra-6.2.Modelfile
ollama create local-sol:6.2 -f ./profiles/local-sol-6.2.Modelfile
```

Für das größere Profil Astra 6.3 zusätzlich ausführen.

```powershell
ollama pull gemma4:31b
ollama create local-astra:6.3 -f ./profiles/local-astra-6.3.Modelfile
```

- local-astra:6.2 ist der Standard und verwendet Gemma 4 26B.
- local-sol:6.2 verwendet dieselben Gewichte mit direkteren Vorgaben.
- local-astra:6.3 verwendet Gemma 4 31B und reagierte auf der getesteten RTX 3060 deutlich langsamer.
- Die GPT-Namen sind lokale Preset-Namen. Eine Gleichwertigkeit mit OpenAI-Modellen wird nicht vorausgesetzt. Für die eigenen Profile ist die echte Modell-ID im Tooltip sichtbar.
- Klick rechts unten auf den Namen öffnet den Regler, Klick in der Karte auf den Modellnamen die Auswahl. Minimal und Low deaktivieren Thinking bei unterstützten booleschen Modellen, höhere Stufen erhöhen das Ausgabelimit und aktivieren Thinking. Die Ausgabe wird zusätzlich auf den halben Kontext begrenzt. GPT-OSS erhält benannte Denkstufen.
- Ein Download kontaktiert die Ollama-Registry. Vorher Größe, Lizenz und freien Platz prüfen. Die Anzeige nennt den aktuellen Layer und verarbeitete Bytes. Bei Abbruch erneut Download wählen. Downloads merkt sich die Bibliotheksaufträge pro Profil. Unterbrochene Aufträge lassen sich manuell erneut starten. Die Wiederverwendung vorhandener Teildaten übernimmt Ollama. Ein Update kann mit einem eigenen Backup-Tag gesichert werden.
- Ein Profil lässt sich aus einem vorhandenen Modell erstellen. Der neue Name beginnt mit opn-. Vorhandene lokale Tags sind auch für andere Ollama-Programme sichtbar. Remove entfernt den ausgewählten Tag aus Ollama. Nicht benötigte Modelle können alternativ entladen werden.
- Wer OpenCode separat startet, muss den Ollama-Anbieter und die gewünschten Tags auch dort einrichten.

## Bedienung

Strg+N startet einen Chat. Strg+Umschalt+N öffnet einen temporären Chat, Strg+K die Suche, Strg+B die Seitenleiste. Das Menü am Titel enthält Umbenennen, Verzweigen, Aktivitäten, Archiv und Export. Mit Umschalt+Enter entsteht ein Zeilenumbruch. Während einer Antwort reiht Enter eine Nachricht ein. Strg+Enter liefert eine Korrektur beim nächsten Werkzeugschritt oder als Folgeanfrage. Esc stoppt die aktuelle Aufgabe. Ausgeführte Änderungen bleiben bestehen.

Das Plusmenü öffnet Dateien, Skills, Appshots, Browser, Review und Computer Use. Bilder per Strg+V oder als Anhang hinzufügen. Der Anhang wird mit dem nächsten Auftrag verarbeitet. Die Bilddaten selbst liegen nur im laufenden Auftrag, während Pfade und Antworttexte im Verlauf stehen können. Textanhänge werden Teil der Nutzernachricht.

Bei Computer Use ein sichtbares Fenster auswählen. Bilder dieses Fensters gehen bis zur Trennung mit den Anfragen an das lokale Modell. Eingaben einzeln prüfen. Eine markierte Position kann durch nachträgliche Änderungen der Anwendung veralten. Vor geheimen Eingaben die Verbindung trennen. Ein einzelner Appshot lässt sich ohne dauerhafte Steuerung anhängen. Die optionale Windows-UI-Automation liefert zugängliche Namen nach Freigabe. Geschützte und minimierte Fenster können leer sein.

View → Terminal öffnet eine interaktive PowerShell- oder cmd-Sitzung im Projekt. Variablen und Arbeitsordner bleiben bis zum Schließen des Terminalfensters erhalten. View → Single command führt einen Einzelbefehl aus. Git bietet Status, Branches, Diff, Stage, Commit, Fetch, Push und neue Worktrees. Git → Hunks merkt einzelne Textänderungen vor und nimmt sie aus dem Index. Manage trees bietet das Entfernen sauberer, von dieser App verwalteter Arbeitskopien mit Git-Wiederherstellungsreferenz. Pull requests verwendet die installierte und angemeldete GitHub CLI. Das Erstellen eines Entwurfs veröffentlicht nach der Bestätigung Daten auf GitHub. Für Review werden verfolgte Änderungen gegenüber HEAD in den Entwurf übernommen. Prüfen und erst danach senden. Die Änderungskarte und Undo gelten für Änderungen der internen Dateiwerkzeuge. Shell und Git haben eigene Auswirkungen.

## Lokale Daten

Die SQLite-Datenbank liegt unter %LOCALAPPDATA%/OpnCodex/opncodex.db. Historie, Anhangpfade, Wiederherstellungskopien, lokale Notizen und Statistiken sind dort unverschlüsselt. Profile teilen dasselbe Windows-Konto und sind keine Zugriffssperre. Der App-Ordner ist unabhängig von Lokalwerk und Codex. Vor einem Backup die App schließen und den ganzen Datenordner sichern.

Import liest die alten JSON-Dateien manuell und überspringt vorhandene IDs. Die ursprünglichen Dateien bleiben unverändert. Kopien erfolgreicher JSON-Importe liegen unter legacy-backups im lokalen App-Ordner und müssen bei Bedarf separat gelöscht werden. Import → Choose ZIP übernimmt vertrauenswürdige Chats aus dem OpnCodex-Export ohne lokale Dateiverknüpfungen, Projektzugriff, Statistiken und Einstellungen. Nur vertrauenswürdige Quellen verwenden. Der ZIP-Export enthält Chatdaten und Nutzungswerte. Er ist keine vollständige Wiederherstellungssicherung und kann vertrauliche Texte enthalten. Browserdaten können separat im Browser gelöscht werden. Die Kontolöschung für weitere Profile bereinigt die Datenbankeinträge, nicht externe Projektdateien oder Browserordner.

## Optionale Integrationen

Der WebView2-Browser ist für lokale Vorschauen gedacht. Externe Navigation separat aktivieren. Web search sendet die eingegebene Suchanfrage an DuckDuckGo. Quote text übernimmt nach Prüfung eine Markierung oder einen Textauszug in den Entwurf. Der Browserfilter ist keine Netzwerksandbox. Windows-Diktat kann Microsoft-Dienste nutzen. Vorlesen verwendet die Windows-Sprachausgabe. Voice chat bietet einen temporären Dialog mit lokalem Ollama, optionaler Windows-Offlinespracherkennung und Vorlesen. Listen startet jeweils eine Aufnahme. Den erkannten Text vor dem Senden prüfen. Lokale Skills sind wiederverwendbare Anweisungen. Stdio-MCP unterstützt mehrere eigenständig startbare lokale Programme ohne Startargumente und manuelle Werkzeugaufrufe. Das gewählte Programm und weitere ausdrücklich aktivierte Einträge sind für Modellanfragen verfügbar, wenn Allow agent requests eingeschaltet ist. Unter Plugins kann auch das Modell eine Ausführung anfragen. Start und Werkzeugargumente einzeln prüfen. Nur bekannte Programme verwenden.

Automations legt mit eingeschalteter Planung zur fälligen Zeit einen Entwurf an, solange die App im Chatfenster offen und frei ist. Automatische Textgenerierung ist optional und arbeitet ohne Projektwerkzeuge. Neue Dots merken sich bei der Erstellung den Modus Entwurf oder automatische Textgenerierung. Wiederholungen verwenden feste Minutenintervalle. Verpasste Intervalle werden zusammengefasst. Im Normalfall laufen Zeitpläne nur in der geöffneten App. Continue Dots after exit startet bei aktiven Zeitplänen einen eigenen Prozess mit dem Argument --dots. Er läuft bis zum erneuten Öffnen der App, bis alle Aufgaben erledigt oder pausiert sind oder die Windows-Sitzung endet. Der Prozess verarbeitet ausschließlich Entwürfe und freigegebene lokale Textaufträge ohne Werkzeuge. Scheitert die Modellantwort, bleibt ein Entwurf erhalten. Hooks sind nach Bestätigung ausführbare Befehle nach Projektaufträgen.

Unter Codex Cloud kann man eigene HTTPS-Ollama-Ziele oder eine lokale Loopback-Adresse speichern. Die Funktion sendet nur einen ausdrücklich bestätigten Text an den gewählten Endpunkt. Sie stellt keine gehosteten Codex-Worker bereit. Der normale Chat wechselt nicht auf diese Verbindung.

## Quellcode und Test

Mit .NET-10-SDK im Quellpaket ausführen.

```powershell
dotnet publish src/OpnCodex.csproj -c Release -r win-x64 --self-contained false -o build/app
Copy-Item README.md build/app/Start.md
Copy-Item profiles build/app/ -Recurse -Force
Copy-Item src/TerminalAssets/*-LICENSE.txt build/app
Copy-Item LICENSE, NOTICE.md, TESTS.md, SECURITY.md, WebView2-LICENSE.txt, WebView2-NOTICE.txt build/app
```

Der Windows-Integrationstest verwendet ein separates Datenverzeichnis und ein temporäres Git-Repository. Er benötigt Ollama mit den drei oben genannten Profilen und Git für Windows im Standardpfad. Das Prüfprotokoll und eigene Ansichtsaufnahmen werden im Testausgabeordner gespeichert. Das temporäre Datenverzeichnis liegt unter %TEMP%/OpnTests. Die Tests erzeugen keine öffentlichen Uploads.

```powershell
dotnet publish src/OpnCodex.csproj -p:Smoke=true -c Release -r win-x64 --self-contained false -o build/test
$env:OPN_TEST_DIR = (Resolve-Path build/test).Path
Start-Process build/test/OpnCodex.exe -Wait
Get-Content build/test/opn-tests.log
```

Erfolg ist an DONE in der letzten Zeile erkennbar. OPN_QUICK=1 prüft nur Sol im Agentenlauf. OPN_PROFILE_TEST=1 erstellt einen temporären Ollama-Tag, entfernt ihn nach der Prüfung und prüft eine getrennte Dateibearbeitung im Test-Repository.

Für den zusätzlichen Windows-Livetest im Testbuild OPN_DESKTOP=1 setzen, mit OPN_VISION=1 außerdem Sol einbeziehen. Nach dem Start das Fenster OpnCodex Input Test Runner innerhalb von 90 Sekunden aktivieren. Hände von Maus und Tastatur nehmen. Der Testprozess öffnet ein eigenes Ziel in einem separaten Prozess, gibt nur zu diesem Ziel passende Testdialoge frei und prüft die angekommenen Ereignisse. Eine störende Eingabe kann den Test abbrechen. Der normale Build enthält weder die Teststeuerung noch die automatische Bestätigung.

Für den separaten Test mit echten Programmen im Testbuild ausschließlich OPN_REAL_APPS=1 setzen. Ein entsperrter Windows-Desktop, Notepad, Microsoft Edge und die drei lokalen Profile werden benötigt. Den Test-Runner in den Vordergrund holen. Notepad kann frühere Tabs wiederherstellen. Deshalb nur in einer geeigneten Testsitzung ohne vertrauliche Inhalte ausführen. Der Test legt neue Dateien und ein eigenes Edge-Profil im Testordner an. Sind Testfenster nicht im Vordergrund, zeigen ACTIVATE-Zeilen im Log den Titel an. Nur das passende Testfenster aktivieren. Die App bestätigt im Testbuild ausschließlich auf das Testziel begrenzte Aktionen. Das Protokoll endet bei Erfolg mit REAL DONE.

Die Dokumentation [TESTS.md](TESTS.md) listet den genauen Prüfumfang und offene Funktionslücken. [LICENSE](LICENSE) und [NOTICE.md](NOTICE.md) beschreiben die Lizenzierung.
