# 07 — Sicherheitsmodell und bekannte Warnungen

## Sicherheitsmerkmale der Anwendung

* **Host-Key-Prüfung vor Passwortübertragung.** Der SSH-Hostschlüssel wird in einer
  absichtlich abgewiesenen Vorabverbindung erfasst; der Fingerabdruck wird dem Nutzer
  **vor** dem Senden des Passworts zur Bestätigung gezeigt. Neue oder geänderte
  Schlüssel werden erst danach akzeptiert.
* **Passwortspeicherung optional und gebunden.** Nur bei gesetztem Haken, verschlüsselt
  über **Windows-DPAPI** und an das aktuelle Windows-Benutzerkonto gebunden.
* **Sudo-Passwort flüchtig.** Ein abweichendes `sudo`-/`doas`-Kennwort wird nur an den
  laufenden Vorgang gesendet, nicht gespeichert und nicht protokolliert.
* **Keine Zugangsdaten im Repository.** Es liegen keine Schlüssel, Tokens oder
  Zugangsdaten in diesem Repo (siehe `scripts/secret-scan.sh`).

## SSH.NET

Version 1.2.41 aktualisiert SSH.NET von 2025.1.0 auf 2026.0.1. Die früheren NU1903-Warnungen (GHSA-q939-rpr3-3284 und GHSA-mggc-4xg6-vcxf) traten beim Restore nicht mehr auf.

## Angriffsfläche

* Die Anwendung spricht über SSH mit dem Zielsystem und führt dort die **fest
  eingebetteten** Skripte aus `Programm/Programm/*.txt` aus. Es kann kein beliebiger
  Remote-Code „eingeschleust" werden, ohne den Quellcode zu ändern.
* `repair.txt` und `iobroker-install.txt` laden Skripte von offiziellen Quellen
  (`raw.githubusercontent.com/ioBroker/…`, `iobroker.net/install.sh`). Diese Aufrufe
  laufen als Teil des offiziellen Reparatur-/Installationsablaufs.
* Die Legacy-Batch-Variante (`Programm/*.bat`) übergibt Zugangsdaten als
  Kommandozeilenparameter an `plink.exe`/`pscp.exe`; das ist eine bekannte Schwäche der
  alten Variante, die von der neuen Anwendung (SSH.NET) nicht mehr genutzt wird.

## Scannen

```bash
./scripts/secret-scan.sh   # prüft auf übliche Geheimnis-Muster
./scripts/verify-integrity.sh
```

## Nächster Schritt

→ [docs/08-build-nachweis.md](08-build-nachweis.md)
