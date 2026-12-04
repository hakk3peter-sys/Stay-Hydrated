# 💧 Trinkerinnerung

Eine kleine App für **macOS** und **Windows**, die dich alle 30 Minuten ans Trinken erinnert – nicht mit nervigen Pop-ups, sondern **dezent**: Hellblaue Wassertropfen rinnen langsam über deinen Bildschirm, wie Regen an einer Scheibe. Sie verschwinden erst, wenn du bestätigst, dass du getrunken hast.

## Funktionen

- Dezente, durchklickbare Wassertropfen auf allen Bildschirmen – du kannst ganz normal weiterarbeiten
- Wer nicht trinkt, bekommt mit der Zeit etwas mehr Tropfen (aber nie viele)
- Countdown bis zur nächsten Erinnerung in der Menüleiste (Mac) bzw. im Tray-Symbol (Windows)
- Regler für die Farbintensität der Tropfen – von fast durchsichtig bis kräftig blau
- Zähler „Heute getrunken“
- Intervall einstellbar (15–90 Minuten)
- „1 Stunde Ruhe“ für Meetings (nur solange gerade keine Tropfen laufen)
- Tastenkürzel für „getrunken“: **⌃⌥⌘W** (Mac) bzw. **Strg+Alt+Umschalt+W** (Windows)
- Autostart bei der Anmeldung
- Nach längerem Ruhezustand (z. B. über Nacht) beginnt der Countdown neu

## Download

Die fertigen Programme gibt es unter **[Releases](../../releases)**:

| System  | Datei                        |
|---------|------------------------------|
| macOS 12+ (Apple Silicon & Intel) | `Trinkerinnerung-mac.zip` |
| Windows 10/11                     | `Trinkerinnerung-windows.zip` |

### macOS

1. ZIP herunterladen und doppelklicken – es entsteht `Trinkerinnerung.app`.
2. Die App in den Ordner **Programme** ziehen.
3. Beim ersten Start meldet macOS, dass die App von einem nicht verifizierten Entwickler stammt. Dann:
   **Rechtsklick auf die App → Öffnen → Öffnen**.
   Falls das nicht reicht: *Systemeinstellungen → Datenschutz & Sicherheit → „Trotzdem öffnen“*,
   oder im Terminal: `xattr -cr /Applications/Trinkerinnerung.app`
4. Das 💧 erscheint oben in der Menüleiste.

### Windows

1. ZIP herunterladen, entpacken und `Trinkerinnerung.exe` an einen festen Ort legen (z. B. `Dokumente\Programme`).
2. Doppelklick. Falls SmartScreen warnt: **Weitere Informationen → Trotzdem ausführen**.
3. Der Tropfen erscheint unten rechts im Infobereich (ggf. über den Pfeil ^ einblenden).

> Die Warnungen erscheinen, weil die App nicht kostenpflichtig signiert ist. Der komplette Quellcode liegt in diesem Repository.

## Selbst bauen

**macOS** (benötigt die Xcode Command Line Tools: `xcode-select --install`):

```bash
cd mac && bash build.sh
```

**Windows** (nutzt den in Windows enthaltenen C#-Compiler, keine Installation nötig):

```
windows\build.bat   (Doppelklick)
```

## Datenschutz

Die App sammelt keinerlei Daten und braucht keine Internetverbindung. Einstellungen und der Tageszähler werden nur lokal gespeichert.
