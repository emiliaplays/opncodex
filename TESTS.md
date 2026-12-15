# OpnCodex 0.10.0 · Stand und Prüfgrenzen

16. Dezember 2026 · Windows x64, WPF, .NET 10, Ollama 0.40.6, RTX 3060 mit 12 GiB VRAM und 32 GB RAM. Lokale Vorabversion. Die Namen Sol und Astra stehen für lokale Gemma-Profile. Der folgende Stand aktualisiert den ursprünglichen Bauplan.

| Phase | Verfügbar | Einschränkungen |
|---|---|---|
| P0 | Getrenntes Programm und Datenverzeichnis, JSON-Import mit Kopien und Ergebnis, ZIP-Import mit Rücknahme bei Fehler, SQLite, Quellen und Lizenz | Manueller Import. ZIP stellt Chattexte ohne Dateiverknüpfungen wieder her. Ein WPF-Projekt mit separaten Modulen. |
| P1 | 34 Ansichten inklusive Einstellungen, Modelle, Profil und Credits. Modellkatalog, Downloads mit gespeichertem Status, Befehlsmenü, 18 änderbare Kürzel, helle und dunkle Farben, Systemmodus und Zoom | Hauptsprache Englisch. Optionaler Neustart fehlender, unterbrochener Downloads. Windows Sandbox lässt sich separat vorbereiten. Keine Isolation sämtlicher Prozesse. |
| P2 | Chat, Entwürfe, temporäre Chats, Archiv, Verzweigung ab Antwort, Seitenchat, Profile, Kennzahlen, Export, Ereignisprotokoll, Inferenzprozess und lokale Kontextzusammenfassung | Hauptauftrag plus ein separater Textchat. Unterbrochene Aufträge manuell fortsetzen. Freigaben als Datei oder temporärer Link auf dem eigenen PC. Kein öffentlicher Profilserver. |
| P3 | Projektwerkzeuge, Suche, Dateivergleich, Undo, Git mit einzelnen Textänderungen, Worktree-Verwaltung mit Wiederherstellungsreferenzen, GitHub-CLI-Anbindung, interaktives Terminal, Fenstersteuerung, Appshots und zwei parallele lokale Prüfer | Prüfer arbeiten lesend. PowerShell und Git laufen unter dem Windows-Konto. Zusätzlicher Editor für einzelne Dateien in separater Arbeitskopie mit Freigabe. Keine unbeaufsichtigten Desktop-Eingaben. |
| P4 | Stdio-MCP manuell oder auf Modellanfrage mit Prüfung, Markdown-Skills, bestätigter Abschlussbefehl, Browser mit Suchanfrage und Zitaten, Notizen, Dots, lokaler Sprachdialog | Lokaler Skill-Katalog mit sechs Vorlagen und mehrere gespeicherte MCP-Programme. Kein externer Marktplatz. Spracheingabe einzeln starten und prüfen. Optionaler lokaler Hintergrundprozess für Text und Entwürfe. |
| P5 | Mini-Eingabe, animierter Begleiter, Windows-Tresorverweis, Start von WSL und SSH, Zoom und reduzierte Bewegung | Verschlüsselte Textübergabe mit beidseitigen Gerätekarten. Kein eingehender Fernzugriff und kein eigener Passworttresor. |
| P6 | Gespeicherte Zielprofile für eigenes Ollama mit bestätigtem Textversand und Diff-Review, lokale Kontaktfelder, Verweis auf Windows-Familieneinstellungen | Kein gehosteter Worker, kein Cloud-Browser, kein Familien- oder Alarmdienst, keine Kontoverknüpfung, keine Abo-Abrechnung und kein öffentlicher Freigabedienst. |

## Prüfumfang

Die Tests in tests/Smoke.cs, tests/DesktopLive.cs, tests/RealApps.cs, tests/TestNine.cs und tests/TestTen.cs laufen mit separater Datenbank, temporärem Projekt und eigenen Testfenstern. Die Anzahl zählt einzelne Prüfungen. Die Prüfung einer Seite kontrolliert, ob der Client ihren Inhalt aufbauen und anzeigen kann. Sie deckt nicht jede Schaltfläche oder mögliche Kombination ab.

- 34 Ansichten, Filter, Konfliktprüfung für 18 Kürzel, Umschalten zwischen Dunkel und Hell, 125 Prozent App-Zoom. Sichtprüfung realer Ansichtsaufnahmen von Oberfläche und Info-Seite.
- JSON mit gültigen und defekten Dateien, Sicherung, Duplikaterkennung, ZIP-Wiederherstellung und Rücknahme eines teilweise eingelesenen Archivs. Profildaten getrennt, Abbruchmarkierung einmalig, Verzweigung, Archiv, Entwurf und temporärer Chat.
- Git-Repository mit Commit, weiterer Arbeitskopie und zwei getrennten Änderungen. Nur eine Änderung vorgemerkt und wieder zurückgenommen. Prüfung sauberer und geänderter Verzeichnisse. PowerShell, ConPTY mit Sitzungszustand und Beenden, WebView2 mit eingebettetem xterm.
- Interne Dateiprüfungen, Projektgrenzen, verweigerte und erlaubte Schreibvorgänge, Neuladen gespeicherter Änderungen, Ablehnen von Undo bei fremder Bearbeitung und Wiederherstellung der ursprünglichen Bytes. Appshot eines Testfensters und Ablehnung eines inzwischen geschlossenen Fensters.
- Eigener Stdio-MCP-Testserver mit Werkzeugliste, Aufruf, simuliertem Absturz und Sperre im Lesemodus. Offline-HTML, Kodierung einer Suchanfrage, installierte Sprachausgabe, Begleiter, fällige, pausierte und verpasste Zeitpläne sowie Abbruch eines Worker-Starts.
- Downloadstream gegen lokalen HTTP-Testserver mit Erfolg, Fehler, defekter JSON-Antwort und Abbruch. Doppelklick, Speicherprüfung mit Testwerten und Wiedererkennung eines unterbrochenen Auftrags. Ein temporäres lokales Ollama-Profil aus Gemma 4 wurde erstellt, geprüft und unter seinem eigenen zufälligen Tag entfernt.
- Die drei lokalen Profile mussten read_file verwenden und den unbekannten Inhalt einer Testdatei zurückgeben. Dazu kamen ein zweiter Textchat während eines Hauptlaufs, lokale Zusammenfassung eines künstlichen langen Verlaufs, zwei lokale Prüfer, Ereignisse und Nutzungswerte. Die Modelltests belegen die Funktion in diesen Fällen. Sie erlauben keinen Leistungsvergleich mit offiziellen GPT-Modellen.
- Deaktivierte Remote-Verbindung blockiert, lokales Zielprofil gespeichert. Keine Veröffentlichung und kein Zugriff auf fremde Konten.

## Computer Use in Notepad und Edge

In einem separaten Testlauf erhielten die drei lokalen Ollama-Profile je einen echten Notepad-Auftrag und einen Auftrag im Edge-Browser. Das Ergebnis des Laufs ist unter tests/real-apps.txt dokumentiert. Jede der sechs Aufgaben hat zwei Prüfungen. Zuerst wird der Werkzeugaufruf auf das erlaubte Ziel und den vorgegebenen Text geprüft. Danach folgt die Kontrolle der tatsächlich angekommenen Eingabe.

| Lokales Profil | Notepad-Datei nach dem Speichern | Bestätigtes Edge-Feld |
|---|---|---|
| local-sol:6.2 | Test-Lime-721 | Lime · Test-Lime-721 |
| local-astra:6.2 | Test-Pear-722 | Pear · Test-Pear-722 |
| local-astra:6.3 | Test-Mint-723 | Mint · Test-Mint-723 |

- Die Programme liefen auf dem Windows-Desktop. Edge lief mit einem separaten Profil im App-Modus auf einem lokalen HTML-Formular ohne externen Versand. Notepad öffnete drei neue leere Dateien. Es stellte auch frühere Tabs wieder her. In die Nachweise wurden keine Notepad-Fensterbilder aufgenommen.
- Jedes Modell erhielt das aktuelle Fensterbild, eine Liste der erkannten Eingabefelder und den Auftrag mit festem Testtext. Es wählte mittels window_fill das Feld und lieferte den einzugebenden Text. Die Teststeuerung erlaubte nur den erwarteten Feldindex, den exakten Text, die zugehörige Anwendung und das Testfenster. Sie bestätigte die Testdialoge. Beim Wechsel der Programme wurde die Fensteraktivierung unterstützt.
- OpnCodex setzte den Mauszeiger, klickte, prüfte die UI-Automation-Kennung und den Tastaturfokus und sendete Windows-Tastaturereignisse. In Notepad löste der Test danach Strg+S aus und verglich die gespeicherte Datei. Die lokale Edge-Seite meldete Feld und empfangenen Wert über das Eingabeereignis im Fenstertitel zurück.
- Dieses Ergebnis belegt die jeweilige Eingabe in beiden Anwendungen. Die drei Modelle haben weder frei navigiert noch das Speichern selbst geplant. Die Option zum Abdecken der oberen Fensterleiste wurde separat mit Testpixeln geprüft.

## Weiterer Computer-Use-Test unter Windows

Der Test lief gegen eine eigene Windows-Anwendung in einem separaten Prozess mit zufälliger Kennung. Der Test-Runner wurde zunächst in den Vordergrund geholt. Ein vorangegangener Versuch scheiterte am fehlenden Fokus. Der Schutz brach die Aktion ab. Die Teststeuerung prüfte Prozess, Fenster und Zielkennung und beantwortete die Testdialoge. Im ausgelieferten Build ist diese Steuerung ausgeschlossen.

- OpnCodex sendete mit der normalen Computer-Use-Routine echte Windows-Ereignisse. Das Testprogramm zählte Mausklicks, Tasten, Radbewegungen und Doppelklicks. Die Kontrolle des Feldinhalts erfolgte über Windows UI Automation.
- Eingabefeld angeklickt, Strg+A gedrückt, „Grüße 742!“ getippt, mit Backspace das letzte Zeichen entfernt und Verify angeklickt. Die Anwendung bestätigte „Grüße 742“. Danach wurden Scrollen, Rechtsklick, Doppelklick und Hover überprüft.
- Für den Modelltest bekam local-sol:6.2 zusätzlich zum Bild die zugänglichen Bedienelemente mit ihren Koordinaten. Der Test ließ nur einen Klick im bekannten Bereich des Verify-Buttons zu. Das Modell lieferte einen gültigen Werkzeugaufruf. Der Klickzähler stieg auf fünf. Die übrigen Aktionen waren vorgegebene Testschritte. Eine rein visuelle Zielerkennung ohne Bedienelementliste wurde nicht gemessen.
- Bei einer abgelehnten Freigabe und einer Trennung direkt nach der Freigabe blieb der Zähler unverändert. Tests mit einer echten Passwort- oder Anmeldemaske wurden bewusst ausgelassen.

## Neue Integrationsprüfungen

- Zwei getrennte Testprofile, erneutes Öffnen des Geräteschlüssels, verschlüsselte Übergabe, falscher Empfänger, widerrufener Absender und manipulierte Datei. Kein zweiter physischer PC beteiligt.
- Maskierte und unveränderte Pixel, Ablehnung nicht freigegebener Feldnummern, Ablehnung ungeeigneter Serveradressen und tatsächliche Übertragung an einen lokalen Testserver mit Kontrolle des empfangenen JSON-Inhalts.

- Aktive HTML-Inhalte als Text maskiert. Den lokalen HTTP-Link wirklich abgerufen, falsche URL, Widerruf, Ablauf und Antwortheader geprüft. Der Server lauscht nur auf der IPv4-Loopback-Adresse.
- Mehrere MCP-Einträge mit Testserver, werkzeugbezogene Zuordnung und Entzug der Freigabe. Katalog und Download-Wiederanlauf mit Testdaten geprüft.
- WSB-Datei erstellt, Netzwerkeinstellung, Zwischenablage, nur lesbare Zuordnung und Auswahl der Kopien geprüft. Windows Sandbox ist auf dem Testrechner nicht installiert.
- Saubere temporäre Git-Arbeitskopie entfernt und aus einer Sicherungsreferenz wiederhergestellt. Geänderte Kopie vor Entfernung geschützt. Konflikt und Mehrdeutigkeit der vorgeschlagenen Ersetzung abgefangen. Ein lokaler Modellauftrag änderte ausschließlich die Testkopie nach zwei Testfreigaben.
- Geplante Aufgaben mit ausgeschaltetem und eingeschaltetem Hintergrundmodus, Schutz vor doppelter Übernahme und lokale Textgenerierung direkt über die Verarbeitungsroutine des Workers geprüft.

## Nicht live geprüft

Großer Registry-Download und Wiederaufnahme nach einem echten Neustart, physisch volles Laufwerk, produktive Updates, echte Git-Pushes, entfernte PRs, produktive Worktree-Bereinigung außerhalb des Testprojekts, fremde MCP-Server, SSH, WSL, Remote-Ollama, externe Websuche, Mikrofon, weitere Drittanwendungen über Notepad und Edge hinaus, Start des optionalen Dot-Prozesses beim Beenden, Sandbox-Gastsitzung, zweites Windows-Konto, mehrere Monitore und Windows-DPI-Wechsel. 125 Prozent App-Zoom und die Prüfung eines geschlossenen Fensters erfassen davon nur Teilaspekte. Die App besitzt keine vollständige Codex-Funktionsgleichheit.

## Ergebnis

Die allgemeine Testsuite endete mit DONE und 200 bestandenen Einzelprüfungen. Der separate Anwendungstest endete mit REAL DONE und 12 bestandenen Einzelprüfungen für sechs Aufgaben. Bereinigte Protokolle stehen unter tests/results.txt und tests/real-apps.txt.
