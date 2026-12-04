# 💧 Stay Hydrated

A tiny, free **water reminder for macOS and Windows**. Every 30 minutes it reminds you to drink – not with annoying pop-ups, but **subtly**: light-blue water drops slowly run down your screen, like rain on a window. They only go away once you confirm that you've had a drink.

**Available in 12 languages:** English · Deutsch · Français · Español · Italiano · Português · Nederlands · Polski · Türkçe · Русский · 日本語 · 中文

## Features

- Subtle, click-through water drops on all screens – you can keep working as usual
- If you don't drink, a few more drops appear over time (but never many)
- Countdown to the next reminder in the menu bar (Mac) or the tray icon (Windows)
- Slider for the drop color – from almost transparent to deep blue, with live preview
- Daily drink counter
- Adjustable interval (15–90 minutes)
- "Quiet for 1 hour" for meetings (only while no drops are showing – no cheating 😉)
- Hotkey for "I've had a drink": **⌃⌥⌘W** (Mac) or **Ctrl+Alt+Shift+W** (Windows)
- Launch at login
- After a long sleep (e.g. overnight) the countdown starts over
- Language selectable in the menu – English by default

## Download

Get the latest version from **[Releases](../../releases/latest)**:

| System | File |
|--------|------|
| macOS 12 or later (Apple Silicon & Intel) | `StayHydrated-mac.zip` |
| Windows 10 / 11 | `StayHydrated-windows.zip` |

### macOS

1. Download the ZIP and double-click it – you get `Stay Hydrated.app`.
2. Drag the app into your **Applications** folder.
3. On first launch macOS says the app is from an unidentified developer. Then:
   **right-click the app → Open → Open**.
   If that isn't enough: *System Settings → Privacy & Security → "Open Anyway"*,
   or in Terminal: `xattr -cr "/Applications/Stay Hydrated.app"`
4. The 💧 appears in the menu bar. Choose your language under **💧 → Language**.

### Windows

1. Download the ZIP, extract it and put `StayHydrated.exe` somewhere permanent (e.g. `Documents\Programs`).
2. Double-click it. If SmartScreen warns you: **More info → Run anyway**.
3. The drop icon appears in the notification area (you may need to click the ^ arrow).

> These warnings appear because the app isn't signed with a paid developer certificate. The full source code is in this repository.

## Build it yourself

**macOS** (requires the Xcode Command Line Tools: `xcode-select --install`):

```bash
cd mac && bash build.sh
```

**Windows** (uses the C# compiler that ships with Windows – nothing to install):

```
windows\build.bat   (double-click)
```

## Translations

All texts live in [`i18n/strings.json`](i18n/strings.json). To add or improve a language, edit that file and run:

```bash
python3 tools/gen_strings.py
```

This regenerates `mac/Strings.swift` and `windows/Strings.cs`. Pull requests with new languages are welcome!

## Privacy

The app collects no data at all and needs no internet connection. Settings and the daily counter are stored locally only.

---

### 🇩🇪 Deutsch – Trinkerinnerung
Kostenlose **Trinkerinnerung für Mac und Windows**: Alle 30 Minuten rinnen dezente Wassertropfen über den Bildschirm, bis du bestätigst, dass du getrunken hast. Erinnert dich zuverlässig daran, genug Wasser zu trinken – ohne nervige Pop-ups. Sprache im Menü auf Deutsch umstellbar.

### 🇫🇷 Français – Rappel pour boire de l'eau
**Rappel pour boire de l'eau** gratuit pour Mac et Windows : toutes les 30 minutes, de discrètes gouttes d'eau coulent sur l'écran jusqu'à ce que vous confirmiez avoir bu.

### 🇪🇸 Español – Recordatorio para beber agua
**Recordatorio para beber agua** gratuito para Mac y Windows: cada 30 minutos, discretas gotas de agua se deslizan por la pantalla hasta que confirmes que has bebido.

### 🇮🇹 Italiano – Promemoria per bere acqua
**Promemoria per bere acqua** gratuito per Mac e Windows: ogni 30 minuti delle gocce d'acqua discrete scorrono sullo schermo finché non confermi di aver bevuto.

### 🇵🇹 Português – Lembrete para beber água
**Lembrete para beber água** gratuito para Mac e Windows: a cada 30 minutos, gotas de água discretas escorrem pelo ecrã até confirmares que bebeste.

### 🇳🇱 Nederlands – Herinnering om water te drinken
Gratis **herinnering om water te drinken** voor Mac en Windows: elke 30 minuten lopen subtiele waterdruppels over je scherm tot je bevestigt dat je hebt gedronken.

### 🇵🇱 Polski – Przypomnienie o piciu wody
Darmowe **przypomnienie o piciu wody** na Mac i Windows: co 30 minut po ekranie spływają dyskretne krople wody, dopóki nie potwierdzisz, że się napiłeś.

### 🇹🇷 Türkçe – Su içme hatırlatıcısı
Mac ve Windows için ücretsiz **su içme hatırlatıcısı**: her 30 dakikada bir, su içtiğinizi onaylayana kadar ekranda zarif su damlaları süzülür.

### 🇷🇺 Русский – Напоминание пить воду
Бесплатное **напоминание пить воду** для Mac и Windows: каждые 30 минут по экрану стекают едва заметные капли, пока вы не подтвердите, что попили.

### 🇯🇵 日本語 – 水分補給リマインダー
Mac と Windows 用の無料**水分補給リマインダー**。30分ごとに画面にさりげない水滴が流れ、水を飲んだと確認するまで消えません。

### 🇨🇳 中文 – 喝水提醒
适用于 Mac 和 Windows 的免费**喝水提醒**工具：每 30 分钟，屏幕上会有淡淡的水滴流下，直到你确认已经喝过水。
