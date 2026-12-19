ioBroker Studio 1.2.43
===================

Studio-Updates
--------------
Beim Start sucht Studio auf GitHub nach einer neuen stabilen Version.
Neben der Hilfe kannst du die Suche wiederholen oder ein Update bestätigen.
Schließe weitere Studio-Fenster und beende laufende Terminalarbeiten vorher.
Die Installation benötigt einen beschreibbaren Ordner und den ursprünglichen
EXE-Namen. Nur Studio wird aktualisiert, nicht dein ioBroker-Server.
Bei Problemen: aktuelles ZIP in einen neuen Ordner entpacken und starten.


Start
-----
1. Den gesamten Ordner "ioBroker Studio" auf einen Windows-x64-Rechner kopieren.
2. "ioBroker Studio.exe" starten.
3. IP/Hostname, SSH-Benutzer, Port und Passwort eintragen.
4. Einmal "Verbinden" wählen und den SSH-Fingerabdruck kontrollieren.

Eine Installation von .NET, Python, PuTTY oder anderen Laufzeiten ist nicht nötig.

Der Button "HILFE & ANLEITUNG" erklärt alle Funktionen in einfacher Sprache.
Zusätzlich besitzt jeder Button, jedes Eingabefeld und jede Checkbox einen
Hinweis, der beim Verweilen mit dem Mauszeiger angezeigt wird.

Integriertes Terminal
---------------------
Die rechte obere Karte ist ein vollständiges SSH-Terminal. Nach "Verbinden"
wird sie automatisch mit dem Zielsystem verbunden. In die schwarze Fläche
klicken und Linux-Befehle direkt eingeben. Farben, Cursor, Pfeiltasten,
Scrollback und interaktive Konsolenprogramme werden unterstützt. Rechtsklick
kopiert markierten Text oder fügt Text aus der Zwischenablage ein.
Zum Kopieren Text markieren und rechtsklicken. Ist nichts markiert, fügt ein
Rechtsklick den Inhalt der Windows-Zwischenablage ein. Strg+C behält seine
normale Linux-Funktion zum Abbrechen eines laufenden Befehls.
Mit dem Pfeilbutton oben rechts kann das laufende Terminal in ein eigenes
Fenster gelöst werden. Hauptprogramm und Terminal bleiben gleichzeitig
bedienbar. Beim Schließen des Terminalfensters wird dieselbe Sitzung
automatisch wieder in die Karte eingebettet.

Zugangsdaten
------------
Mit "Passwort merken" wird das Passwort über Windows-DPAPI verschlüsselt und an
das aktuelle Windows-Benutzerkonto gebunden. Ohne Haken wird kein Passwort
gespeichert. Der bestätigte SSH-Hostschlüssel wird gespeichert und bei späteren
Verbindungen kontrolliert. Bei einer Erstverbindung wird der Fingerabdruck vor
der Passwortübertragung abgerufen und bestätigt.

Fordert Linux während einer Aktion zusätzlich ein sudo- oder doas-Passwort an,
öffnet ioBroker Studio automatisch einen sicheren Eingabedialog. Dieses
Administratorkennwort darf vom SSH-Passwort abweichen. Es wird nur an
den laufenden Vorgang gesendet, nicht gespeichert und nicht protokolliert.

Backups
-------
Backups landen standardmäßig unter:
  Dokumente\ioBroker Backups

Beim Restore wird die Datei hochgeladen und direkt nach /opt/iobroker entpackt.
Die vorhandenen ioBroker-Daten werden währenddessen nur vorübergehend umbenannt,
damit ein Entpackfehler den zuvor laufenden Zustand nicht vernichtet.

Protokolle
----------
Alle längeren Aktionen erscheinen im Live-Protokoll und können als .log-Datei
gespeichert werden. Remote-Protokolle liegen zusätzlich unter /tmp auf dem
Linux-Zielsystem.

Reparatur & Upgrade
-------------------
Nach dem Anklicken erscheint eine Auswahl für Basisreparatur, Node.js,
JS-Controller, native Module und Adapter. Alle Haken sind vorausgewählt und
führen zusammen den vollständigen bisherigen Reparaturlauf aus. Einzelne
Stufen können gezielt abgewählt werden. Systemdiagnose, kontrolliertes Stoppen,
Endkontrolle und Wiederstart bleiben immer aktiv.

Die Option "Systempakete aktualisieren" ist standardmäßig abgewählt.
Nach einem Paket-Update kann ein Neustart des Linux-Systems nötig sein.

Rückfragen des offiziellen ioBroker-Fixers werden ohne Eingabe mit "Nein"
beantwortet, damit der Lauf nicht auf eine Tastatureingabe wartet.

Systemvoraussetzungen
---------------------
- Windows 10/11, 64-Bit
- Netzwerkzugriff auf das Linux-/ioBroker-Ziel
- aktivierter SSH-Zugang
- für Systemänderungen root, sudo oder doas auf dem Zielsystem

Wichtiger Hinweis
-----------------
Reparaturen, Updates, Restore und Neuinstallation verändern das Zielsystem.
Die Anwendung zeigt vor diesen Aktionen eine ausdrückliche Bestätigung.

Copyright
---------
ioBroker Studio: Elzershark
Hinweise zu verwendeten Open-Source-Komponenten stehen in
THIRD-PARTY-NOTICES.txt.
