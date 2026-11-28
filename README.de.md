<p align="center">
  <a href="README.de.md"><b>🇩🇪 Deutsch</b></a> &nbsp;|&nbsp; <a href="README.md">🇬🇧 English</a>
</p>

<p align="center">
  <img src="assets/logo.png" width="180" alt="Lumio Logo" style="border-radius: 24px;" />
</p>

# Lumio 📸

Eine moderne, touch-optimierte Photobooth-Software für Windows, Linux & Android. Gebaut für Partys, Hochzeiten und Events mit DSLR/DSLM-Kameras (**Nikon, Canon, Sony, Fuji**), Webcams und dem **Canon Selphy** Fotodrucker.

---

<p align="center">
  <img src="assets/screenshot_kiosk.jpg" width="85%" alt="Lumio Kiosk Modus" style="border-radius: 16px; box-shadow: 0 10px 30px rgba(0,0,0,0.5);" />
</p>

---

## Warum dieses Projekt?

Ich habe jahrelang **dslrBooth** für meine Fotobox genutzt und war eigentlich zufrieden. Bis die auf die glorreiche Idee kamen, ihr Lizenzmodell über den Haufen zu werfen – meine damals als "lebenslang" gekaufte Lizenz war auf einmal ungültig und man sollte ein teures Abo abschließen. 

Da hatte ich absolut keinen Bock drauf. Deshalb hab ich mich hingesetzt und eine eigene Software von Grund auf neu geschrieben: **Lumio**. 
Kein Abo, kein Lizenz-Wahnsinn, keine Internetpflicht auf der Feier und komplett auf Touch-Bedienung (insbesondere für mein Microsoft Surface und den Raspberry Pi) ausgelegt.

---

## Neu in Version 1.6.0: Englisch & eigene Sprachen 🌍

- 🇬🇧 **Lumio spricht Englisch** – alle Texte, auch Admin-Menü und Fehlermeldungen, auf allen Plattformen. Standard ist die Systemsprache.
- ✍️ **Eigene Übersetzungen**: Vorlage exportieren, übersetzen, importieren – siehe [Sprachen & Übersetzungen](#sprachen--übersetzungen-).
- 🛠️ Weißabgleich für Windows-Webcams wirkt wieder.

## Neu in Version 1.5.0: Lumio für Mac & iPad 🍎

- 💻 **macOS**: `Lumio.app` für Apple-Chip-Macs – entpacken, starten, fertig. ffmpeg und gphoto2 sind eingebaut: FaceTime-Kamera, USB-Webcams, iPhone als Kamera und Spiegelreflex-/Systemkameras per USB.
- 📱 **iPad**: Tablet-Kamera, USB-C-Webcams (ab iPadOS 17) und Selphy-Druck per WLAN – Installation siehe [Mac & iPad](#mac--ipad-).
- 🛠️ Eventnamen mit Sonderzeichen ergeben keine Ordner mehr, die sich nicht auf USB-Sticks kopieren lassen.

## Neu in Version 1.4.0: Drucken per USB & neue Lizenz 🖨️

- 🔌 **Selphy per USB am Handy oder Tablet**: Kamera, Drucker und Strom an einen USB-Hub – kein WLAN nötig.
- ✂️ **Randlos passt genau**: Das ganze Foto samt Rahmen und Text landet auf der Karte.
- 📜 **Neue Lizenz PolyForm Shield 1.0.0**: Event-Einsatz bleibt kostenlos und auch gewerblich erlaubt, den Code darf man jetzt ändern und weitergeben.
- 🛠️ Kamera- und Druckerauswahl im Admin-Menü springen nicht mehr zurück.

## Neu in Version 1.3.8: Bereit für Google Play 🚀

- 📱 **Neuer Paketname** `io.github.mazls.lumio` für den Play Store – die alte App bitte einmal deinstallieren (Fotos bleiben erhalten).
- 🟣 **Rundes Lumio-Logo** – auch als App-Icon, das die ganze Icon-Fläche füllt – und ein **gestochen scharfer Hintergrund** auch im 4K-Vollbild.
- 📐 **Hochformat** aufgeräumt: Modus-Knöpfe oben, „Foto starten“ unten.
- 🔋 Akku-Sparmodus jetzt standardmäßig an, Live-Bild ungespiegelt.

## Neu in Version 1.3.5: Looks & Schönheitsfilter 🎨

- 🎨 **Looks für Gäste**: Original, Sonnig, Strahlend, Glam S/W, Vintage oder Kino – per Fingertipp nach der Aufnahme, gespeichert und gedruckt wird der gewählte Look.
- ✨ **Schönheitsfilter** (optional): sanfte Hautglättung in drei Stufen.
- 📷 **Nikon Z 50 II per PTP**: echte Fotos in voller Auflösung statt Video-Einzelbildern.
- 📱 **Selfie-Kamera dreht mit**, hochkante Fotos bekommen eine hochkante 10×15-Karte.
- 📂 **Fotos auf Android unter „Bilder/Lumio“** – sichtbar in Google Fotos, löschbar in der Galerie per PIN.

## Neu in Version 1.3.4: Webcams auf Android & Galerie mit Videos 🎥

- 📷 **Normale USB-Webcams am Handy/Tablet** (z. B. Anker PowerConf C200) – ideal für ein günstiges Tablet-Setup.
- 🖼️ **Videos, GIFs & Boomerangs laufen in der Galerie**.
- 📂 **Ein Ordner pro Event**, auch wenn über Mitternacht oder mehrere Tage gefeiert wird.
- 🔔 **Update-Hinweis**, sobald eine neue Version auf GitHub erscheint.
- ✨ **Funkelnde Lichterkette** im Akku-Sparmodus und randlose Darstellung auf Android.

## Neu in Version 1.3.3: Selphy-Druck repariert 🖨️

- 🖨️ **Ganzes Foto auf der Karte**: Das Bild wird jetzt passend auf die 100×148 mm Selphy-Karte skaliert (vorher wurde nur ein Ausschnitt gedruckt).
- ✂️ **Randlos drucken** als Option im Admin-Menü → Drucker.
- 📶 **Drucken per WLAN**: Der Selphy wird im Netzwerk automatisch gefunden – damit druckt jetzt auch die Android-App.

## Neu in Version 1.3.2: Party-Look ✨

- 🎨 **Neue Testkamera** mit animierter Party-Szene (Lichterkette, Bokeh, Lumio-Logo) – sieht auch beim Testen ohne Kamera nach Fotobox aus.
- 🌙 **Ruhebildschirm im Akku-Sparmodus**: ein stimmungsvolles Party-Standbild statt schwarzem Hintergrund, auch rund ums Kamerabild im Hochformat.

## Neu in Version 1.3.1: Akku-Sparmodus & Hochformat 🔋

- 🔋 **Akku-Sparmodus**: Live-View nur noch ab dem Countdown – auf dem Startbildschirm ruht die Kamera. Gerade bei DSLRs hält der Akku so deutlich länger durch (Admin-Menü → Kamera).
- 📱 **Hochformat**: Lumio dreht sich mit dem Gerät und hat ein eigenes Hochkant-Layout. Das Live-Bild zeigt im Hochformat das komplette Kamerabild über die volle Breite.
- 📷 **Nikon D5600 am Handy** läuft jetzt rund: stabiler Live-View, Autofokus vor jedem Foto, automatisches Neuverbinden und volle Auflösung direkt aus der Kamera.

## Neu in Version 1.3.0: Lumio als Android-App 📱

Meine Fotobox soll auch ohne Laptop funktionieren – einfach ein altes Tablet oder Handy, Kamera per USB-C dran, fertig. Genau das geht jetzt:

- 📱 **Lumio läuft auf Android**: Gleiche Oberfläche und alle Modi wie auf Windows & Linux – Einzelfoto, 4er Collage, Doppelstreifen, GIF, Boomerang und Videobotschaft.
- 📷 **Nikon Z 50 II per USB-C (UVC/UAC)**: Einfach anstecken – Lumio bringt einen eigenen UVC-Treiber mit und braucht nicht, dass Android die Kamera selbst erkennt (beim Google Pixel macht es das z. B. nicht). Flüssiges Live-Bild mit 30 FPS, und für Videobotschaften wird gleich das Kamera-Mikro mitgenutzt.
- 📷 **Nikon D5600 per USB-OTG (PTP)**: Live-View und echte Auslösung direkt über USB.
- 🔌 **Anstecken und loslegen**: Eine angeschlossene Kamera hat automatisch Vorrang vor den eingebauten Handy-Kameras. Kamera ab- oder umgesteckt? Lumio verbindet sich von selbst neu.
- 🎬 **Videobotschaften mit Ton als MP4**: Läuft auf jedem Handy deiner Gäste.
- 🖥️ **Echter Kiosk-Vollbildmodus**: Keine Statusleiste, keine Navigationsleiste, Bildschirm bleibt an.

Was in 1.2.x dazugekommen ist (Touch-Admin-Menü mit Tabs, Bildschirmtastatur, USB-Stick-Erkennung, natives DSLR-Tethering), steht im **[CHANGELOG](CHANGELOG.md)**.

---

<p align="center">
  <img src="assets/screenshot_admin.jpg" width="85%" alt="Lumio Admin Dashboard mit Tabs & Bildschirmtastatur" style="border-radius: 16px; box-shadow: 0 10px 30px rgba(0,0,0,0.5);" />
</p>

---

## Alle Features im Überblick

- **📱 Touch-First Kiosk-Modus**: Vollbild-Oberfläche mit dunklem Glas-Design, großen Buttons und flüssigen Animationen.
- **📸 6 verschiedene Aufnahme-Modi**:
  - `Einzelfoto`: Schneller Einzelschuss (10x15 Postkarte)
  - `4er Collage`: 4 Aufnahmen im 2x2 Raster auf 10x15 cm
  - `Selphy Doppelstreifen`: 3 Aufnahmen nebeneinander verdoppelt als klassischer Fotostreifen (perfekt zum Zerschneiden)
  - `GIF`: 4 Posen mit Countdown, zusammengebaut als animierter 4-Bilder-Loop
  - `Boomerang`: Schneller 1,3s Action-Burst, der vor- und zurückspringt (Instagram-Style)
  - `Videobotschaft`: Persönliche Video- und Audio-Nachrichten der Gäste (Dauer im Admin-Menü einstellbar)
- **👀 Zwischenbild-Vorschau**: Bei Serienaufnahmen sieht man das gerade geschossene Bild kurz groß auf dem Bildschirm, bevor der nächste Countdown runterzählt.
- **🔋 Akku-Sparmodus**: Auf Wunsch läuft das Live-Bild erst ab dem Countdown – die Kamera ruht, solange niemand fotografiert.
- **⚙️ Volle DSLR-Kontrolle**: Verschlusszeit, Blende, ISO, Weißabgleich und Belichtungskorrektur manuell im Admin-Menü anpassbar.
- **🔒 PIN-Sperre für Gäste**: Gäste können nicht versehentlich in Windows/Linux landen. Admin-Bereich ist mit Zahlencode geschützt (Standard-PIN: `1234`). Notfall-Shortcut: `Esc` oder `Strg + A`.
- **🖨️ Canon Selphy Direktdruck**: Erkennt Canon Selphy Drucker (CP1300, CP1500, CP1200) automatisch und druckt randlose 10x15 Abzüge auf Knopfdruck oder per Auto-Print.
- **🖼️ Event-Galerie**: Kleines Vorschaubild unten in der Ecke; per Klick öffnet sich die Vollbild-Galerie zum Durchblättern aller Fotos des Abends inklusive Nachdruck-Funktion.
- **100% Offline**: Funktioniert im tiefsten Weinkeller oder im Festzelt ohne WLAN. Alle Fotos werden lokal geordnet nach Datum und Event gespeichert.

---

## Unterstützte Hardware & Plattformen

1. **Plattformen & Betriebssysteme**:
   - **Windows (x64)**: Normale PCs, Laptops & Touchscreen-All-in-Ones (Windows 10 & 11)
   - **Microsoft Surface (win-arm64)**: Native ARM64-Version für Surface Pro & Surface Laptop
   - **Linux PC (linux-x64)**: Arch Linux, CachyOS, Ubuntu, Debian, Fedora etc.
   - **Raspberry Pi (linux-arm64)**: Raspberry Pi 4 & Raspberry Pi 5 (64-Bit Raspberry Pi OS / Debian)
   - **Android (Tablets & Smartphones)**: Kiosk-App mit Vollbild-Modus, dauerhaft eingeschaltetem Bildschirm und Touch-Bedienung (siehe [Android-App](#android-app-))
   - **macOS (Apple-Chip)**: `Lumio.app` mit eingebautem ffmpeg und gphoto2, nichts nachzuinstallieren
   - **iPad (iPadOS 16+)**: Kiosk-App mit Tablet-Kamera, USB-C-Webcams (ab iPadOS 17) und Selphy-Druck per WLAN
2. **Kameras**:
   - **DSLR & Spiegellose Kameras**: Nikon, Canon, Sony, Fujifilm, Panasonic Lumix, Olympus
     - *Windows*: Eingebauter Treiber per USB (PTP/WPD) – ohne Zusatzprogramm
     - *Linux*: Nativ über gphoto2
     - *Android*:
       - **Nikon D5600 via USB-OTG (PTP)**: Eigener PTP-Treiber in C# – löst aus, streamt Live-View und holt das Foto direkt aufs Gerät. *(Tipp: Flugmodus an der Kamera einschalten, damit SnapBridge/Bluetooth den USB-Port nicht blockiert.)*
       - **Nikon Z 50 II via USB-C (UVC/UAC)**: Eigener UVC-Treiber – Live-Bild mit 30 FPS und Kamera-Mikro für Videobotschaften, auch auf Geräten ohne eigene USB-Kamera-Unterstützung (z. B. Google Pixel).
       - **Andere USB-Webcams & HDMI-Grabber** (z. B. Anker PowerConf C200): Alles, was sich als UVC-Webcam mit MJPEG oder YUY2 meldet – auch ältere Kameras mit Clean-HDMI über einen 10–15 € USB-C Video-Grabber.
       - **Eingebaute Kameras**: Front- und Rückkamera des Tablets/Handys.
   - **Webcams**: USB-Webcams (Logitech, Anker etc.) sowie integrierte Surface-Front-/Rückkameras und Tablet-Kameras
   - **Simulierte Test-Kamera**: Integrierte virtuelle Testkamera mit Live-Zeitstempel zum Testen ohne Hardware
3. **Drucker**:
   - Canon Selphy CP1300 / CP1500 / CP1200 / CP1000 über den Windows-Druckertreiber (USB oder Netzwerk), CUPS auf Linux/Raspberry Pi oder direkt per WLAN (IPP) – auf Android automatisch per WLAN

---

## Schnellstart

### Fertige Version herunterladen (ohne Installation)
Einfach unter **[Releases](https://github.com/mazls/lumio/releases)** die passende ZIP-Datei laden:
- **`Lumio-win-x64.zip`** für normale Windows-Laptops und PCs
- **`Lumio-win-arm64.zip`** für Microsoft Surface mit ARM/Snapdragon-Prozessor
- **`Lumio-linux-x64.zip`** für **Linux PCs** (CachyOS, Arch Linux, Ubuntu, Debian, Fedora etc.)
- **`Lumio-linux-arm64.zip`** für **Raspberry Pi 4 / 5** (64-Bit OS)
- **`Lumio-android.apk`** für **Android-Tablets & -Handys** (Installation siehe [Android-App](#android-app-))
- **`Lumio-macOS-arm64.zip`** für **Macs mit Apple-Chip** (M1 und neuer) – entpacken, `Lumio.app` per Rechtsklick › „Öffnen“ starten (nur beim ersten Mal nötig)
- **`Lumio-iPad.ipa`** für das **iPad** (unsigniert – mit [Sideloadly](https://sideloadly.io) oder AltStore und der eigenen Apple-ID installieren)

Es muss keine .NET Runtime vorinstalliert sein, da alle Releases komplett eigenständig gebündelt (self-contained) sind.

#### Auf Linux (CachyOS, Arch, Ubuntu oder Raspberry Pi) starten:
```bash
# Auf Arch Linux / CachyOS / Manjaro:
sudo pacman -S gphoto2 cups ffmpeg
sudo systemctl enable --now cups

# Oder auf Debian / Ubuntu / Raspberry Pi OS:
sudo apt update && sudo apt install -y gphoto2 cups ffmpeg

# Release entpacken und starten
unzip Lumio-linux-x64.zip -d lumio   # bzw. Lumio-linux-arm64.zip auf dem Pi
cd lumio
chmod +x run-lumio.sh Lumio
./run-lumio.sh
```

---

## Android-App 📱

Lumio gibt's auch als App für Android-Tablets und -Handys. **Ein Release im Google Play Store ist geplant** – bis dahin installierst du die App per Sideloading. Das klingt komplizierter als es ist:

### Variante 1: Direkt auf dem Gerät (am einfachsten)
1. Auf dem Tablet/Handy unter **[Releases](https://github.com/mazls/lumio/releases)** die Datei **`Lumio-android.apk`** herunterladen.
2. Die APK antippen. Android fragt beim ersten Mal, ob der Browser bzw. Dateimanager **„Unbekannte Apps installieren“** darf – erlauben.
3. Installieren, fertig.

### Variante 2: Über die Entwickleroptionen & Debugging (vom PC aus)
Praktisch, wenn du Lumio auf mehreren Geräten installierst oder selbst baust.

1. **Entwickleroptionen freischalten**: *Einstellungen → Über das Telefon* → **7× auf „Build-Nummer“ tippen** (danach ggf. PIN eingeben).
2. **Debugging einschalten**: *Einstellungen → System → Entwickleroptionen* →
   - **USB-Debugging** einschalten, wenn das Gerät per Kabel am PC hängt, oder
   - **Kabelloses Debugging** einschalten, wenn der USB-Port für die Kamera gebraucht wird (Gerät und PC im selben WLAN).
3. **ADB auf dem PC** installieren ([Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools)).
4. **Verbinden**:
   ```powershell
   # Per USB-Kabel: Gerät anstecken und die Debugging-Abfrage am Gerät bestätigen
   adb devices

   # Per WLAN: unter "Kabelloses Debugging" -> "Gerät über Kopplungscode koppeln"
   adb pair 192.168.x.x:KOPPEL-PORT KOPPLUNGSCODE
   adb connect 192.168.x.x:PORT      # Port steht oben unter "IP-Adresse & Port"
   ```
5. **Installieren**:
   ```powershell
   adb install -r Lumio-android.apk
   ```
   Wer aus dem Quellcode baut, erledigt Bauen, Installieren und Starten in einem Rutsch mit `install-android.bat` (bzw. `build-android.ps1 -Install`).

> **Update klappt nicht („App nicht installiert“)?** Dann wurde die alte Version mit einem anderen Schlüssel signiert. Alte Lumio-Version deinstallieren und neu installieren – **vorher die Fotos des letzten Events sichern**, die werden beim Deinstallieren mit gelöscht.

### Kamera anschließen
- **Nikon Z 50 II**: Im Kameramenü bei der USB-Verbindung **UVC/UAC** (USB-Webcam) wählen und per USB-C anstecken.
- **Nikon D5600**: Per USB-OTG-Adapter anstecken und den **Flugmodus an der Kamera** einschalten (sonst blockiert SnapBridge den USB-Port). Bildqualität auf **JPEG** oder **RAW+JPEG** stellen – reines RAW kann Lumio nicht verarbeiten.
- Beim ersten Anstecken fragt Android, ob Lumio geöffnet werden soll: **„Immer“ antippen** – dann kommt die USB-Abfrage nie wieder und die Kamera ist bei jedem Event sofort da.
- Lumio nimmt automatisch die angesteckte Kamera. Ohne externe Kamera wird die Front- bzw. Rückkamera des Geräts genutzt; im Admin-Menü unter **Kamera** kannst du jederzeit umschalten.
- Kamera- und Mikrofon-Zugriff beim ersten Start einfach erlauben.

### Tipps für den Event-Einsatz
- Ladegerät dranlassen – mit Kamera am USB-C-Port brauchst du dafür einen USB-C-Hub mit Power-Delivery.
- **Akku-Sparmodus** einschalten (Admin-Menü → Kamera) – dann hält auch der Kamera-Akku den ganzen Abend.
- Mit der Android-Funktion **„App-Fixierung“** (*Einstellungen → Sicherheit*) kommen die Gäste nicht aus Lumio heraus.

## Mac & iPad 🍎

### Mac
1. **`Lumio-macOS-arm64.zip`** (Apple-Chip, M1 und neuer) unter [Releases](https://github.com/mazls/lumio/releases) laden und entpacken.
2. `Lumio.app` in den Ordner *Programme* ziehen.
3. **Beim ersten Start**: Rechtsklick auf `Lumio.app` › **„Öffnen“** › „Öffnen“ bestätigen (die App ist nicht von Apple notarisiert). Kommt nur die Meldung „kann nicht geöffnet werden“: *Systemeinstellungen › Datenschutz & Sicherheit* › ganz unten **„Dennoch öffnen“**.
4. Kamera- und Mikrofon-Zugriff erlauben – fertig.

Alles ist enthalten, es muss nichts nachinstalliert werden. Intel-Macs werden nicht unterstützt.

### iPad (Sideloading)
Lumio ist (noch) nicht im App Store. Die **`Lumio-iPad.ipa`** aus den [Releases](https://github.com/mazls/lumio/releases) ist unsigniert und wird beim Installieren mit **deiner eigenen Apple-ID** signiert. Dafür brauchst du einmalig einen Windows-PC oder Mac und ein USB-Kabel.

**Mit Sideloadly (Windows & Mac, am einfachsten)**
1. [Sideloadly](https://sideloadly.io) installieren. Unter Windows zusätzlich **iTunes** und **iCloud** direkt von apple.com (nicht aus dem Microsoft Store).
2. iPad per USB anschließen, entsperren und **„Diesem Computer vertrauen“** bestätigen.
3. In Sideloadly: `Lumio-iPad.ipa` ins Fenster ziehen, deine **Apple-ID** eintragen, auf **Start** klicken und das Apple-ID-Passwort (ggf. 2FA-Code) eingeben.
4. Auf dem iPad den **Entwicklermodus** einschalten: *Einstellungen › Datenschutz & Sicherheit › Entwicklermodus* › an › Neustart › „Einschalten“ bestätigen.
5. Dem Profil vertrauen: *Einstellungen › Allgemein › VPN & Geräteverwaltung* › deine Apple-ID › **„Vertrauen“**.
6. Lumio starten und Kamera, Mikrofon und **lokales Netzwerk** (für den Selphy-Druck) erlauben.

**Wichtig – Ablauf nach 7 Tagen:** Mit einer kostenlosen Apple-ID läuft die Signatur nach **7 Tagen** ab, danach startet Lumio nicht mehr (Fotos bleiben erhalten). Einfach vor dem Event Schritt 3 wiederholen – oder in Sideloadly *„Automatisch erneuern“* aktivieren. Mit einem bezahlten Apple-Entwickler-Konto (99 €/Jahr) hält die Installation ein Jahr. Kostenlose Apple-IDs dürfen bis zu 3 solcher Apps gleichzeitig installiert haben.

**Alternativ mit AltStore**: [AltServer](https://altstore.io) auf PC/Mac installieren, AltStore aufs iPad bringen, dann in AltStore › *Meine Apps* › **„+“** die `Lumio-iPad.ipa` auswählen. AltStore erneuert die Signatur im Hintergrund, solange PC/Mac im selben WLAN läuft.

**Selbst bauen (Mac mit Xcode)**: `./build-ipad.sh` baut Lumio, signiert mit deiner Apple-ID und installiert es aufs angeschlossene iPad (einmalige Einrichtung steht im Skript).

### Tipps für das iPad auf Events
- Mit **„Geführter Zugriff“** (*Einstellungen › Bedienungshilfen › Geführter Zugriff*, dann dreimal Seitentaste) kommen die Gäste nicht aus Lumio heraus.
- Fotos findest du in der **Dateien-App** unter *Auf meinem iPad › Lumio* – von dort per AirDrop, USB-Stick oder Cloud weitergeben.
- Der Selphy muss im **selben WLAN** sein wie das iPad.

## Sprachen & Übersetzungen 🌍

Lumio gibt es auf **Deutsch** und **Englisch**. Beim ersten Start nimmt Lumio die Sprache des Geräts; umstellen lässt sie sich unter *Admin › Allgemein › Sprache* (gilt sofort nach dem Speichern).

**Eigene Sprache hinzufügen**
1. *Admin › Allgemein › Sprache* › **📤 Vorlage exportieren** – speichert eine JSON-Datei mit allen Texten auf Englisch.
2. Datei in einem Texteditor öffnen, oben `code` (z. B. `fr`) und `name` (z. B. `Français`) eintragen und die Texte rechts übersetzen. Platzhalter wie `{0}` und Zeilenumbrüche `\n` stehen lassen.
3. **📥 Sprachdatei importieren** – die Sprache erscheint sofort in der Liste, auswählen und speichern.

Nicht übersetzte Texte erscheinen auf Englisch, eine Teilübersetzung funktioniert also. Auf PC, Mac und Raspberry Pi erkennt Lumio Sprachdateien auch automatisch im Sprachordner (Pfad steht im Admin-Menü). Eine Datei mit dem Code `de` oder `en` ersetzt einzelne eingebaute Texte – praktisch, um z. B. „FOTO STARTEN“ umzubenennen. Übersetzungen gerne als Pull Request in [`src/Lumio.Core/Localization`](src/Lumio.Core/Localization) einreichen!

---

## Bedienung

1. **Start**: Software starten (`Lumio.exe` / `Lumio.bat` unter Windows, `./run-lumio.sh` unter Linux, App-Symbol auf Android).
2. **Admin-Menü öffnen**: Oben rechts auf das Schloss-Symbol tippen (oder Tastatur: `Esc` bzw. `Strg+A`) und die PIN eingeben (Standard: `1234`).
3. **Einrichten**:
   - **Allgemein**: Event-Name eintragen (z. B. "Hochzeit Sarah & Tom") und USB-Speicherpfad wählen. Bei Bedarf Touch-Bildschirmtastatur aktivieren.
   - **Kamera**: Kamera auswählen (DSLR, Webcam oder Simulation) und Belichtungswerte anpassen.
   - **Aufnahme**: Vorlage und Branding (Logo/Event-Text) festlegen.
   - **Drucker**: Drucker auswählen und ggf. Testdruck senden.
4. **Party-Modus**: Box für die Gäste bereitstellen – die Gäste tippen einfach auf ihren Wunschmodus und lächeln in die Kamera!

---

## Für Entwickler

```powershell
# Repo klonen
git clone https://github.com/mazls/lumio.git
cd lumio

# Tests ausführen
dotnet test Lumio.slnx

# Standalone lokal bauen (start-lumio.ps1 erkennt automatisch x64 vs arm64)
powershell -ExecutionPolicy Bypass -File .\start-lumio.ps1 -Rebuild

# Android APK bauen (landet in publish-android\Lumio.apk):
powershell -ExecutionPolicy Bypass -File .\build-android.ps1
# oder einfach Doppelklick auf build-android.bat

# APK bauen, per ADB aufs verbundene Gerät installieren und starten:
.\install-android.bat
```

Auf dem Mac (mit Xcode und .NET 10):
```bash
./build-macos.sh              # dist/macos/Lumio.app (Apple-Chip, ffmpeg & gphoto2 eingebettet)
./build-ipad.sh --sim         # iPad-App im Simulator starten
./build-ipad.sh               # aufs angeschlossene iPad installieren
```

### Projektstruktur
- `src/Lumio.App`: WPF-Oberfläche für Windows (Touch-Kiosk, Themes, Dialoge)
- `src/Lumio.App.Shared`: Gemeinsame Cross-Platform Avalonia UI-Komponenten (Views, Modale, Styles, Assets)
- `src/Lumio.App.Avalonia`: Desktop-Starter für Linux, Raspberry Pi & macOS
- `src/Lumio.App.iOS`: iPad-App (AVFoundation-Kamera, Bonjour/IPP-Druck, Dateien-App)
- `src/Lumio.App.Android`: Android-App (.apk) für Tablets & Handys (PTP-Treiber für die D5600, eigener UVC/UAC-Treiber für die Z 50 II, Camera2, MP4-Videobotschaften, Kiosk-Modus)
- `src/Lumio.Core`: Session-Ablauf, State Machine, Einstellungen, Speicherlogik & Übersetzungen (`Localization/de.json`, `en.json`)
- `src/Lumio.Camera`: Multi-Vendor DSLR-Treiber (Nikon, Canon, Sony – Windows eingebaut, Linux über gphoto2), Webcams & Testkamera
- `src/Lumio.Imaging`: SkiaSharp 300-DPI Collagen-Renderer & GIF/Boomerang/Video-Encoder
- `src/Lumio.Printing`: Canon Selphy Spooler & CUPS-Integration
- `tests/Lumio.Tests`: 64 automatisierte Unit-Tests für Core, Templates, Collagen, GIF, DSLR & Übersetzungen

---

## Lizenz & Drittanbieter-Bibliotheken 📜

Lumio steht unter der **[PolyForm Shield License 1.0.0](LICENSE)** – mit einer zusätzlichen Erlaubnis für den Event-Einsatz:

- ✅ **Gewerbliche Event-Nutzung ERLAUBT:** Du darfst Lumio völlig frei auf privaten Partys sowie gewerblichen Veranstaltungen (z. B. Fotobox-Vermietung, Hochzeiten, Firmenfeiern, Messen) einsetzen und damit Geld verdienen. Es gibt keine versteckten Kosten, keine Lizenzgebühren und kein Abo.
- ✅ **Quellcode nutzen, ändern & weitergeben:** Du darfst den Code lesen, an deine Hardware anpassen, verbessern und weitergeben – Pull Requests sind willkommen.
- ❌ **Kein Konkurrenzprodukt:** Nicht erlaubt ist, aus dem Quellcode eine konkurrierende Fotobox-Software zu machen und anzubieten oder zu verkaufen.

Versionen bis einschließlich 1.3.9 wurden unter der „Lumio Fair-Use & Event License“ veröffentlicht und bleiben unter diesen Bedingungen verfügbar.

### Verwendete Bibliotheken & Lizenzen:
- **SkiaSharp** (Google Skia Wrapper) – MIT Lizenz
- **Avalonia UI** – MIT Lizenz
- **XamlAnimatedGif** – Apache-2.0 Lizenz
- **digiCamControl-Kamerabibliotheken** (CameraControl.Devices) – MIT Lizenz (Copyright 2014 Duka Istvan)
- **gphoto2 & CUPS** – Auf Linux als externe System-Tools aufgerufen (GPL/LGPL/Apache)
- **FFmpeg & gphoto2 in der macOS-App** – als eigenständige Programme mitgeliefert (GPL/LGPL). Quellcode: [ffmpeg.org](https://ffmpeg.org/download.html), [gphoto.org](http://www.gphoto.org/proj/); die Build-Rezepte stammen von [Homebrew](https://github.com/Homebrew/homebrew-core)
- **Outfit Font** – SIL Open Font License 1.1

Das vollständige Änderungsprotokoll aller Versionen findest du im **[CHANGELOG.md](CHANGELOG.md)**.

Viel Spaß beim Feiern und Fotos schießen! 🍻
