# Entwicklung

Eine Änderung pro Branch, möglichst mit reproduzierbarer Testdatei und Beschreibung des erwarteten Ergebnisses. Die Oberfläche unter Windows mit der kleinsten Fensterbreite, 1920 × 1032 und erhöhter Skalierung prüfen. Für neue Funktionen Abbruch, fehlende Rechte und gespeicherten Zustand testen.

- Main.xaml, Main.cs und Shell.cs enthalten Oberfläche, Navigation und Chat.
- Preferences.cs, Sections.cs und Profile.cs definieren Einstellungen und Nutzungswerte.
- Storage.cs nutzt Microsoft.Data.Sqlite. Modellprofile und Inventar liegen in Models.cs und catalog.json.
- Inference.cs überträgt Modellanfragen, Ollama.cs verarbeitet Antwort und Werkzeugschritte. Tools.cs, Coding.cs, Desktop.cs, Agent.cs und Extensions.cs implementieren die Fähigkeiten.
- ConPty.cs verbindet Windows ConPTY und die lokal eingebundenen Terminaldateien. GitReview.cs verwaltet Hunks und Worktrees. Reviewer.cs enthält die Lesewerkzeuge der Prüfer.
- Continuity.cs enthält Kontextzusammenfassungen und Importlogik. Appearance.cs, Bindings.cs, Voice.cs und SideChat.cs enthalten die weiteren Oberflächenmodule.
- Share.cs, Plugins.cs, WindowPreview.cs, PatchWorker.cs, Isolation.cs und DotWorker.cs enthalten lokale Freigaben, Erweiterungen, Desktop-Vorschau, getrennte Dateivorschläge, Sandbox-Export und Hintergrundverarbeitung.
- Die Tests in tests/Smoke.cs, tests/DesktopLive.cs, tests/RealApps.cs, tests/TestNine.cs und tests/TestTen.cs werden nur mit der MSBuild-Eigenschaft Smoke=true eingebunden. Für die Verteilung immer ohne diese Eigenschaft neu bauen. Lokale Daten, Testscreenshots, binäre Modelle und persönliche Zugangsdaten gehören nicht ins Repository.

Fields.cs enthält die feldbezogene Computersteuerung und Devices.cs den verschlüsselten Offline-Austausch. Für Windows-Integrationstests immer eigene Dokumente und ein getrenntes Browserprofil verwenden. Die Testdateien dürfen im regulären Release nicht enthalten sein.

Buildbefehle und Testvoraussetzungen stehen in README.md.
