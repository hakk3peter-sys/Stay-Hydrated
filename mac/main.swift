// Trinkerinnerung – dezente Wassertropfen auf dem Bildschirm, bis du getrunken hast.
// Menüleisten-App für macOS (keine Dock-Icon). Bauen mit: ./build.sh

import Cocoa
import Carbon.HIToolbox
import ServiceManagement

// MARK: - Farbe (über Regler im Menü einstellbar)

enum DropStyle {
    /// 0 = fast durchsichtig/weißlich, 1 = kräftig blau
    static var intensity: CGFloat {
        get {
            if let v = UserDefaults.standard.object(forKey: "intensity") as? Double { return CGFloat(v) }
            return 0.6
        }
        set { UserDefaults.standard.set(Double(newValue), forKey: "intensity") }
    }

    private static func lerp(_ a: CGFloat, _ b: CGFloat) -> CGFloat { a + (b - a) * intensity }

    static var fill: CGColor {
        NSColor(calibratedRed: lerp(0.85, 0.20), green: lerp(0.93, 0.50), blue: 1.0, alpha: lerp(0.10, 0.55)).cgColor
    }
    static var stroke: CGColor {
        NSColor(calibratedRed: lerp(1.0, 0.40), green: lerp(1.0, 0.70), blue: 1.0, alpha: lerp(0.30, 0.75)).cgColor
    }
}

// MARK: - Tropfen-Ebene (eine pro Bildschirm)

final class RainView: NSView {
    private var spawnTimer: Timer?
    private var startDate = Date()
    private let scale: CGFloat

    init(frame: NSRect, scale: CGFloat) {
        self.scale = scale
        super.init(frame: frame)
        let root = CALayer()
        root.backgroundColor = NSColor.clear.cgColor
        layer = root          // layer-hosting view
        wantsLayer = true
    }

    required init?(coder: NSCoder) { fatalError("not used") }

    func start(preview: Bool = false) {
        startDate = Date()
        if preview {
            // Vorschau: sofort ein paar Tropfen mitten auf dem Bildschirm
            for _ in 0..<6 { spawnDrop(startY: CGFloat.random(in: bounds.height * 0.3...bounds.height)) }
            for _ in 0..<4 { spawnBead() }
            scheduleNext(after: 2)
        } else {
            scheduleNext(after: 0.8)
        }
    }

    /// Farbe aller sichtbaren Tropfen sofort anpassen
    func applyStyle() {
        CATransaction.begin()
        CATransaction.setDisableActions(true)
        for drop in layer?.sublayers ?? [] {
            for case let shape as CAShapeLayer in drop.sublayers ?? [] where shape.name == "body" {
                shape.fillColor = DropStyle.fill
                shape.strokeColor = DropStyle.stroke
            }
        }
        CATransaction.commit()
    }

    func stop() {
        spawnTimer?.invalidate()
        spawnTimer = nil
        layer?.sublayers?.forEach { $0.removeFromSuperlayer() }
    }

    /// 0 → 1 über 15 Minuten: je länger du nicht trinkst, desto mehr (aber nie viele) Tropfen.
    private var progress: Double {
        min(Date().timeIntervalSince(startDate) / 900.0, 1.0)
    }

    private func scheduleNext(after delay: TimeInterval) {
        let timer = Timer(timeInterval: delay, repeats: false) { [weak self] _ in
            guard let self = self else { return }
            self.spawnDrop()
            if Double.random(in: 0...1) < 0.45 { self.spawnBead() }
            let base = 9.0 - 5.5 * self.progress          // ~9 s → ~3,5 s Abstand
            self.scheduleNext(after: base * Double.random(in: 0.6...1.4))
        }
        RunLoop.main.add(timer, forMode: .common)         // läuft auch, während das Menü offen ist
        spawnTimer = timer
    }

    private func count(_ name: String) -> Int {
        layer?.sublayers?.filter { $0.name == name }.count ?? 0
    }

    // Ein Tropfen, der stockend von oben nach unten rinnt
    private func spawnDrop(startY: CGFloat? = nil) {
        guard let root = layer else { return }
        let maxDrops = Int(5 + 13 * progress)
        if startY == nil && count("drop") >= maxDrops { return }

        let r = CGFloat.random(in: 4.5...10)
        let h = r * 2.7
        let drop = makeDropLayer(r: r, round: false)

        let W = bounds.width, H = bounds.height
        var x = CGFloat.random(in: 20...max(21, W - 20))
        var y = startY ?? (H + h)
        let endY = -h - 10

        var pts: [CGPoint] = [CGPoint(x: x, y: y)]
        var times: [Double] = [0]
        var t = 0.0
        while y > endY {
            // kurz hängen bleiben …
            t += Double.random(in: 0.4...2.8)
            pts.append(CGPoint(x: x, y: y)); times.append(t)
            // … dann ein Stück rutschen
            let dy = CGFloat.random(in: 30...200)
            y = max(endY, y - dy)
            x += CGFloat.random(in: -6...6)
            let speed = Double.random(in: 35...100) * Double(r / 7)   // große Tropfen sind schneller
            t += Double(dy) / speed
            pts.append(CGPoint(x: x, y: y)); times.append(t)
        }

        let anim = CAKeyframeAnimation(keyPath: "position")
        anim.values = pts.map { NSValue(point: $0) }
        anim.keyTimes = times.map { NSNumber(value: $0 / t) }
        anim.timingFunctions = (0..<(pts.count - 1)).map { _ in CAMediaTimingFunction(name: .easeInEaseOut) }
        anim.duration = t

        drop.position = pts.last!
        CATransaction.begin()
        CATransaction.setCompletionBlock { [weak drop] in drop?.removeFromSuperlayer() }
        root.addSublayer(drop)
        drop.add(anim, forKey: "fall")
        CATransaction.commit()
    }

    // Kleine, stehende Perle, die ein- und wieder ausblendet
    private func spawnBead() {
        guard let root = layer, count("bead") < 25 else { return }
        let r = CGFloat.random(in: 1.5...3.2)
        let bead = makeDropLayer(r: r, round: true)
        bead.position = CGPoint(x: CGFloat.random(in: 10...max(11, bounds.width - 10)),
                                y: CGFloat.random(in: 10...max(11, bounds.height - 10)))
        bead.opacity = 0

        let anim = CAKeyframeAnimation(keyPath: "opacity")
        anim.values = [0, 0.85, 0.85, 0]
        anim.keyTimes = [0, 0.1, 0.8, 1]
        anim.duration = Double.random(in: 15...30)

        CATransaction.begin()
        CATransaction.setCompletionBlock { [weak bead] in bead?.removeFromSuperlayer() }
        root.addSublayer(bead)
        bead.add(anim, forKey: "fade")
        CATransaction.commit()
    }

    private func makeDropLayer(r: CGFloat, round: Bool) -> CALayer {
        let h = round ? 2 * r : r * 2.7
        let c = CALayer()
        c.name = round ? "bead" : "drop"
        c.bounds = CGRect(x: 0, y: 0, width: 2 * r, height: h)
        c.anchorPoint = CGPoint(x: 0.5, y: r / h)
        c.contentsScale = scale
        c.opacity = round ? 1 : 0.9

        let path = round ? CGPath(ellipseIn: c.bounds, transform: nil) : dropPath(r: r)

        // leichter Schatten = Lichtbrechung am unteren Rand
        c.shadowPath = path
        c.shadowColor = NSColor.black.cgColor
        c.shadowOpacity = 0.16
        c.shadowRadius = 1.2
        c.shadowOffset = CGSize(width: 0, height: -1)

        let body = CAShapeLayer()
        body.name = "body"
        body.path = path
        body.fillColor = DropStyle.fill
        body.strokeColor = DropStyle.stroke
        body.lineWidth = 0.8
        body.contentsScale = scale
        c.addSublayer(body)

        let highlight = CAShapeLayer()
        highlight.path = CGPath(ellipseIn: CGRect(x: r * 0.45, y: r * 0.95, width: r * 0.55, height: r * 0.75),
                                transform: nil)
        highlight.fillColor = NSColor(white: 1, alpha: 0.55).cgColor
        highlight.contentsScale = scale
        c.addSublayer(highlight)

        let glint = CAShapeLayer()
        glint.path = CGPath(ellipseIn: CGRect(x: r * 0.95, y: r * 0.22, width: r * 0.6, height: r * 0.3),
                            transform: nil)
        glint.fillColor = NSColor(white: 1, alpha: 0.22).cgColor
        glint.contentsScale = scale
        c.addSublayer(glint)

        return c
    }

    /// Tropfenform: runder Bauch unten, schmale Spitze oben (so rinnt Wasser an einer Scheibe)
    private func dropPath(r: CGFloat) -> CGPath {
        let h = r * 2.7
        let k: CGFloat = 0.5523
        let p = CGMutablePath()
        p.move(to: CGPoint(x: r, y: h))
        p.addCurve(to: CGPoint(x: 2 * r, y: r),
                   control1: CGPoint(x: r * 1.15, y: h * 0.78), control2: CGPoint(x: 2 * r, y: r * 1.75))
        p.addCurve(to: CGPoint(x: r, y: 0),
                   control1: CGPoint(x: 2 * r, y: r - k * r), control2: CGPoint(x: r + k * r, y: 0))
        p.addCurve(to: CGPoint(x: 0, y: r),
                   control1: CGPoint(x: r - k * r, y: 0), control2: CGPoint(x: 0, y: r - k * r))
        p.addCurve(to: CGPoint(x: r, y: h),
                   control1: CGPoint(x: 0, y: r * 1.75), control2: CGPoint(x: r * 0.85, y: h * 0.78))
        p.closeSubpath()
        return p
    }
}

// MARK: - Durchklickbares, transparentes Vollbild-Fenster

final class OverlayWindow: NSWindow {
    init(screen: NSScreen) {
        super.init(contentRect: NSRect(origin: .zero, size: screen.frame.size),
                   styleMask: .borderless, backing: .buffered, defer: false)
        setFrame(screen.frame, display: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        ignoresMouseEvents = true                 // du kannst ganz normal weiterarbeiten
        level = .statusBar
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        isReleasedWhenClosed = false
    }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

// MARK: - App

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    static weak var shared: AppDelegate?

    private let defaults = UserDefaults.standard
    private var statusItem: NSStatusItem!
    private var overlays: [NSWindow] = []
    private var tickTimer: Timer?
    private var nextDue = Date()
    private var reminding = false
    private var sleepStart: Date?
    private var hotKeyRef: EventHotKeyRef?
    private var previewing = false
    private var previewHideTimer: Timer?
    private var intensitySlider: NSSlider!

    private let statusLine = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private let countLine = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private var pauseItem: NSMenuItem!
    private var loginItem: NSMenuItem!
    private let intervalMenu = NSMenu()

    private var intervalMinutes: Int {
        get { let v = defaults.integer(forKey: "intervalMinutes"); return v > 0 ? v : 30 }
        set { defaults.set(newValue, forKey: "intervalMinutes") }
    }

    // MARK: Start

    func applicationDidFinishLaunching(_ notification: Notification) {
        AppDelegate.shared = self
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        buildMenu()
        restartCountdown()

        let t = Timer(timeInterval: 5, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)
        tickTimer = t

        let ws = NSWorkspace.shared.notificationCenter
        ws.addObserver(self, selector: #selector(willSleep), name: NSWorkspace.willSleepNotification, object: nil)
        ws.addObserver(self, selector: #selector(didWake), name: NSWorkspace.didWakeNotification, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(screensChanged),
                                               name: NSApplication.didChangeScreenParametersNotification, object: nil)
        registerHotKey()
    }

    private func buildMenu() {
        let menu = NSMenu()
        menu.autoenablesItems = false
        menu.delegate = self

        statusLine.isEnabled = false
        countLine.isEnabled = false
        menu.addItem(statusLine)
        menu.addItem(countLine)
        menu.addItem(.separator())

        let drink = NSMenuItem(title: "Ich habe getrunken 💧", action: #selector(drank), keyEquivalent: "w")
        drink.keyEquivalentModifierMask = [.control, .option, .command]
        drink.target = self
        menu.addItem(drink)

        pauseItem = NSMenuItem(title: "1 Stunde Ruhe (z. B. Meeting)", action: #selector(pauseOneHour), keyEquivalent: "")
        pauseItem.target = self
        menu.addItem(pauseItem)

        let test = NSMenuItem(title: "Erinnerung jetzt zeigen", action: #selector(showNow), keyEquivalent: "")
        test.target = self
        menu.addItem(test)

        menu.addItem(.separator())

        // Regler für die Farbintensität
        let container = NSView(frame: NSRect(x: 0, y: 0, width: 250, height: 48))
        let label = NSTextField(labelWithString: "Tropfenfarbe:  dezent ↔ kräftig blau")
        label.font = NSFont.menuFont(ofSize: 12)
        label.textColor = .secondaryLabelColor
        label.frame = NSRect(x: 20, y: 26, width: 220, height: 16)
        intensitySlider = NSSlider(value: Double(DropStyle.intensity), minValue: 0, maxValue: 1,
                                   target: self, action: #selector(intensityChanged(_:)))
        intensitySlider.isContinuous = true
        intensitySlider.frame = NSRect(x: 18, y: 4, width: 214, height: 22)
        container.addSubview(label)
        container.addSubview(intensitySlider)
        let sliderItem = NSMenuItem()
        sliderItem.view = container
        menu.addItem(sliderItem)

        let intervalItem = NSMenuItem(title: "Intervall", action: nil, keyEquivalent: "")
        for m in [15, 20, 30, 45, 60, 90] {
            let it = NSMenuItem(title: "\(m) Minuten", action: #selector(setInterval(_:)), keyEquivalent: "")
            it.target = self
            it.representedObject = m
            intervalMenu.addItem(it)
        }
        intervalItem.submenu = intervalMenu
        menu.addItem(intervalItem)

        loginItem = NSMenuItem(title: "Bei Anmeldung starten", action: #selector(toggleLogin), keyEquivalent: "")
        loginItem.target = self
        menu.addItem(loginItem)

        menu.addItem(.separator())
        let quit = NSMenuItem(title: "Beenden", action: #selector(quit), keyEquivalent: "q")
        quit.target = self
        menu.addItem(quit)

        statusItem.menu = menu
    }

    // MARK: Zeitsteuerung

    private func tick() {
        if !reminding && Date() >= nextDue { startReminder() }
        updateTitle()
    }

    private func restartCountdown() {
        nextDue = Date().addingTimeInterval(TimeInterval(intervalMinutes * 60))
        updateTitle()
    }

    private var minutesLeft: Int {
        max(0, Int(ceil(nextDue.timeIntervalSinceNow / 60)))
    }

    private func updateTitle() {
        guard let button = statusItem.button else { return }
        button.title = reminding ? "💧 Trinken" : "💧 \(minutesLeft)′"
    }

    // MARK: Erinnerung

    private func startReminder() {
        guard !reminding else { return }
        reminding = true
        if previewing {
            // Vorschau läuft schon – einfach weiterlaufen lassen
            previewing = false
            previewHideTimer?.invalidate()
        } else {
            showOverlays()
        }
        updateTitle()
    }

    private func showOverlays(preview: Bool = false) {
        for screen in NSScreen.screens {
            let w = OverlayWindow(screen: screen)
            let view = RainView(frame: NSRect(origin: .zero, size: screen.frame.size),
                                scale: screen.backingScaleFactor)
            w.contentView = view
            w.orderFrontRegardless()
            view.start(preview: preview)
            overlays.append(w)
        }
    }

    private func hideOverlays(animated: Bool) {
        let windows = overlays
        overlays = []
        for w in windows {
            let finish = {
                (w.contentView as? RainView)?.stop()
                w.orderOut(nil)
            }
            if animated {
                NSAnimationContext.runAnimationGroup({ ctx in
                    ctx.duration = 1.2
                    w.animator().alphaValue = 0
                }, completionHandler: finish)
            } else {
                finish()
            }
        }
    }

    // MARK: Aktionen

    @objc func drank() {
        incrementCount()
        if reminding || previewing {
            reminding = false
            previewing = false
            previewHideTimer?.invalidate()
            hideOverlays(animated: true)
        }
        restartCountdown()
    }

    @objc private func intensityChanged(_ sender: NSSlider) {
        DropStyle.intensity = CGFloat(sender.doubleValue)
        if !reminding && !previewing {
            previewing = true
            showOverlays(preview: true)
        }
        for w in overlays { (w.contentView as? RainView)?.applyStyle() }
        if previewing {
            previewHideTimer?.invalidate()
            let t = Timer(timeInterval: 5, repeats: false) { [weak self] _ in self?.endPreview() }
            RunLoop.main.add(t, forMode: .common)
            previewHideTimer = t
        }
    }

    private func endPreview() {
        guard previewing else { return }
        previewing = false
        hideOverlays(animated: true)
    }

    @objc private func pauseOneHour() {
        guard !reminding else { return }
        nextDue = Date().addingTimeInterval(3600)
        updateTitle()
    }

    @objc private func showNow() { startReminder() }

    @objc private func setInterval(_ sender: NSMenuItem) {
        guard let m = sender.representedObject as? Int else { return }
        intervalMinutes = m
        if !reminding { restartCountdown() }
    }

    @objc private func toggleLogin() {
        if #available(macOS 13.0, *) {
            let service = SMAppService.mainApp
            do {
                if service.status == .enabled { try service.unregister() } else { try service.register() }
            } catch {
                let alert = NSAlert()
                alert.messageText = "Autostart konnte nicht geändert werden"
                alert.informativeText = "Lege die App am besten in den Programme-Ordner.\n\n\(error.localizedDescription)"
                NSApp.activate(ignoringOtherApps: true)
                alert.runModal()
            }
        }
    }

    @objc private func quit() { NSApp.terminate(nil) }

    // MARK: Menü aktualisieren

    func menuWillOpen(_ menu: NSMenu) {
        statusLine.title = reminding ? "Zeit für einen Schluck Wasser!"
                                     : "Nächste Erinnerung in \(minutesLeft) Min."
        let n = todayCount
        countLine.title = "Heute getrunken: \(n)×"
        pauseItem.isEnabled = !reminding
        intensitySlider.doubleValue = Double(DropStyle.intensity)
        for it in intervalMenu.items {
            it.state = (it.representedObject as? Int) == intervalMinutes ? .on : .off
        }
        if #available(macOS 13.0, *) {
            loginItem.isEnabled = true
            loginItem.state = SMAppService.mainApp.status == .enabled ? .on : .off
        } else {
            loginItem.isEnabled = false
        }
    }

    // MARK: Zähler

    private var todayKey: String {
        let f = DateFormatter()
        f.dateFormat = "yyyy-MM-dd"
        return f.string(from: Date())
    }

    private var todayCount: Int {
        defaults.string(forKey: "countDate") == todayKey ? defaults.integer(forKey: "count") : 0
    }

    private func incrementCount() {
        let c = todayCount + 1
        defaults.set(todayKey, forKey: "countDate")
        defaults.set(c, forKey: "count")
    }

    // MARK: System-Ereignisse

    @objc private func willSleep() { sleepStart = Date() }

    @objc private func didWake() {
        // Nach längerer Pause (z. B. über Nacht) neu anfangen, statt sofort Tropfen zu zeigen
        if let s = sleepStart, Date().timeIntervalSince(s) > 15 * 60, !reminding {
            restartCountdown()
        }
        sleepStart = nil
        if reminding { screensChanged() }
    }

    @objc private func screensChanged() {
        guard reminding || previewing else { return }
        hideOverlays(animated: false)
        showOverlays()
    }

    // MARK: Globales Tastenkürzel ⌃⌥⌘W = „getrunken“

    private func registerHotKey() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(), { _, _, _ -> OSStatus in
            DispatchQueue.main.async { AppDelegate.shared?.drank() }
            return noErr
        }, 1, &spec, nil, nil)

        let id = EventHotKeyID(signature: OSType(0x5452_4B4E), id: 1)   // 'TRKN'
        RegisterEventHotKey(UInt32(kVK_ANSI_W), UInt32(cmdKey | optionKey | controlKey),
                            id, GetApplicationEventTarget(), 0, &hotKeyRef)
    }
}

// MARK: - main

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)
app.run()
