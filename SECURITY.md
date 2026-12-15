# Sicherheit und Meldungen

OpnCodex ist eine lokale Vorabversion. Bitte Hinweise zur Reproduktion ohne echte Tokens, Kontoangaben, Screenshots oder private Dateien an die Projektleitung geben. Es ist kein öffentliches Meldesystem eingerichtet.

- Nur vertrauenswürdige Projekte und Programme öffnen. Die Pfadprüfung gilt für die eingebauten Dateiwerkzeuge. Eine freigegebene PowerShell, das manuelle Terminal, Git-Hooks, MCP-Programme und OpenCode laufen mit den Windows-Benutzerrechten. Sie sind keine isolierte Umgebung.
- Das Chatfenster kommuniziert über eine benutzergebundene Named Pipe mit einem eigenen Prozess für jede Modellanfrage. Das ist keine Prozess-Sandbox. Die Werkzeugausführung wird separat im Desktop-Client bestätigt.
- Das Fenster für Computer Use sichtbar halten. Keine Kennwörter, Passkeys oder vertraulichen Inhalte freigeben. Fokus- und Fenstertests können nicht jede nachträgliche Änderung einer Bildschirmposition erkennen.
- Im Browser sind externe Ziele standardmäßig deaktiviert. Die Navigationseinschränkung ersetzt keine Firewall. Produktive Anmeldungen im eigenen Standardbrowser durchführen. Der App-Ordner ist keine Geheimnisablage.
- Profile sind keine Sicherheitsgrenzen. Datenbank, lokale Protokolle und Exporte als privat behandeln. Temporäre Chats unterdrücken den internen Gesprächsverlauf. Sie verhindern keine durch Werkzeuge entstandenen Dateien oder Protokolle anderer Prozesse.
- Remote-Textanfragen sind optional und werden einzeln bestätigt. Für vertrauliche Aufgaben den lokalen Client verwenden und externe Dienste, Diktat und fremde Programme deaktiviert lassen.
- Kein automatischer Update-Dienst und keine Codesignatur. Archiv gegen die separat bereitgestellten SHA-256-Werte prüfen.
- Links zu lokalen Momentaufnahmen können von Programmen auf demselben Rechner mit Kenntnis der URL aufgerufen werden. Bei Bedarf unter Data controls widerrufen. Vorher gespeicherte Kopien bleiben erhalten.
- Git-Arbeitskopien trennen Dateistände. Nur die gesondert gestartete Windows Sandbox ist eine Gastumgebung. Die WSB-Ausgabe enthält Kopien der ausgewählten Dateien. Nur vertrauenswürdige Ordner verwenden.
- Hintergrundaufträge nach dem Schließen sind standardmäßig aus. Sie laufen auf ausdrücklichen Wunsch ohne Werkzeuge und verarbeiten nur die eingetragenen Aufgaben. Beim Öffnen der App endet der Hintergrundprozess.
- Das Aktivieren mehrerer MCP-Server erlaubt dem Modell Anfragen. Prüfe den vollständigen Dateipfad und die Argumente bei jeder Freigabe.
- Gerätekarten enthalten öffentliche Schlüssel. Vor dem Koppeln auf beiden Seiten den angezeigten Fingerabdruck unabhängig vergleichen. Je Profil wird beim ersten Gebrauch ein eigener P-256-Schlüssel angelegt. Der private Schlüssel wird mit Windows-Datenschutz für das aktuelle Konto gespeichert. Die Austauschdatei verwendet einen aus dem Schlüsselpaar abgeleiteten Schlüssel und AES-GCM. Ein unabhängiges Sicherheitsaudit wurde nicht durchgeführt. Bei Verlust des Profils oder Windows-Kontos können gespeicherte Pakete unlesbar werden. Die lokale Chatdatenbank bleibt unverschlüsselt.
- Das Ausblenden der obersten Pixel ist keine automatische Geheimniserkennung. App-Titel und zugängliche Bezeichnungen können weiterhin sensible Angaben enthalten. Normale Tastaturaktionen richten sich nach dem Fokus im gewählten Fenster. Bei window_fill wird zusätzlich die Identität des Felds kontrolliert.
- Der optionale Review-Zugang übermittelt den geprüften Text. Der konfigurierte Server kann diesen speichern oder weiterverarbeiten. Für private Projekte ausschließlich lokal arbeiten.
