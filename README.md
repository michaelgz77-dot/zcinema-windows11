# Logitech Z-Cinéma unter Windows 11

[English instructions](README.en.md) · [Kostenloser Download für Windows 11 x64](https://github.com/michaelgz77-dot/zcinema-windows11/releases/latest) · [Problem melden](https://github.com/michaelgz77-dot/zcinema-windows11/issues)

[![Windows-Build und Tests](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) · [MIT-Lizenz](LICENSE) · [Code signing policy](CODE_SIGNING.md)

**ZCinema-Win11** prüft, ob die Z-Cinéma noch den alten SRS-Filter lädt. Falls nötig, lässt sich die Anlage gezielt auf den mitgelieferten Microsoft-Treiber für USB-Audio umstellen. Die Logitech-App bleibt installiert. Das Programm verändert keine Windows-Sicherheitsoptionen.

Auf einem Testsystem mit Windows 11 25H2 x64 funktionierten Musik, Lautstärke, Bass, Höhen und Fernbedienung nach dem Wechsel und einem weiteren Neustart mit aktiver Speicherintegrität. Die Funktion des proprietären SRS-TruSurround-HD-Effekts wurde nicht nachgewiesen. Andere Systeme können sich anders verhalten.

## Vor dem Start

- Schließe **genau eine** Z-Cinéma über USB an. Unterstützt wird die Audiofunktion `USB\VID_046D&PID_0A0F&MI_00`. Die Anleitung gilt für x64. Andere Modelle und ARM64 sind nicht getestet.
- Lade unter **Releases → Assets** das Paket `ZCinema-Win11-v<VERSION>-x64.zip` herunter. Vergleiche die SHA-256-Prüfsumme des ZIPs mit der Datei `.zip.sha256` auf der Release-Seite. Entpacke das ZIP in einen eigenen Ordner. Vergleiche die Prüfsumme der EXE mit der Datei `SHA256SUMS.txt` aus demselben ZIP. Bei Abweichungen nicht starten.
- **Version 1.0.0 ist unsigniert.** Für diese Version gelten die [ursprünglichen Prüfsummen](https://github.com/michaelgz77-dot/zcinema-windows11/blob/v1.0.0/SHA256SUMS.txt). Bei einem als signiert gekennzeichneten Release muss unter **Eigenschaften → Digitale Signaturen → Details** eine gültige Signatur der **SignPath Foundation** stehen. Fehlt sie oder ist sie ungültig, brich ab. Schalte keine Schutzfunktionen aus.
- Öffne `ZCinema-Win11.exe` als normaler Benutzer. Klicke auf **Still prüfen**. Der Test sendet stumme Audiodaten nur an die Z-Cinéma.

| Anzeige | Nächster Schritt |
| --- | --- |
| Microsoft USB-Audio, SRS-Filter nicht geladen | Kein Treiberwechsel erforderlich. Prüfe Lautstärke und Wiedergabe. |
| SRS-Filter von 2007 | Sichere das alte Paket wie unten beschrieben. |
| Wechsel noch nicht abgeschlossen | Arbeit speichern, Windows neu starten und erneut prüfen. |
| Gerät nicht bereit oder unbekannte Zuordnung | USB-Verbindung und Geräte-ID prüfen. Keine fremden Treiber installieren. |

## Vom SRS-Filter zu Microsoft USB-Audio

**Nur für bestehende Installationen mit dem erkannten SRS-Paket 1.4.2.0.** Bei einem frisch eingerichteten Windows, auf dem USB-Audio schon funktioniert, brauchst du das alte Paket nicht. Es wird hier nicht mitgeliefert.

1. Öffne im Explorer `%ProgramFiles%\Logitech\Z Cinema\Driver`. Kopiere die acht Originaldateien in einen neuen Ordner unter `%LOCALAPPDATA%\ZCinema-Win11\Sicherung-1.4.2.0`. Lege die angezeigten Unterordner bei Bedarf an. Überschreibe keine vorhandene Sicherung.
2. Klicke auf **Still prüfen**. Nur bei **8/8 geprüft** und zwei erkannten Treiberpaketen ist der Wechsel möglich. Das Programm vergleicht die Dateien mit den [hinterlegten Prüfsummen](src/Safety.cs). Bei einem abweichenden Paket den Wechsel abbrechen.
3. Pausiere die Wiedergabe und schließe Anwendungen, die die Anlage verwenden. Wähle **Auf Microsoft wechseln** und bestätige den Wechsel sowie die Windows-Administratorabfrage. Das Programm entfernt kein Treiberpaket. Ton und Standardausgabe können sich vorübergehend ändern.
4. Wenn Windows einen Neustart meldet, speichere deine Arbeit und wähle **Neu starten**. Lass die Z-Cinéma am selben USB-Port. Öffne das Programm danach erneut. Erwartet werden **Microsoft**, **wdma_usb.inf**, **USB-Audio gestartet** und **SRS-Filter nicht geladen**.
5. Wähle unter **Einstellungen → System → Sound** die Z-Cinéma und stelle die Lautstärke zunächst niedrig ein. **Links / rechts hören** spielt zwei kurze Testtöne. Prüfe die Logitech-App und die Fernbedienung separat. Ein stummer Test allein bestätigt keine hörbare Wiedergabe.
6. Prüfe **Windows-Sicherheit → Gerätesicherheit → Details zur Kernisolierung → Speicherintegrität**. Ist der Schutz aus, folge der [Microsoft-Anleitung zur Aktivierung](https://learn.microsoft.com/de-de/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity). Nach dem Neustart muss das Programm **Speicherintegrität ein** melden. Bei einer Blockade die gemeldeten Treiber prüfen und die [Hinweise von Microsoft](https://support.microsoft.com/de-de/windows/hardware/drivers/a-driver-can-t-load-on-this-device) beachten. Keine Systemdateien manuell löschen.

## Grenzen und Rückweg

Windows kann die alte Datei `ZCinema_SRS_amd64.sys` im Treiberspeicher weiterhin als inkompatibel melden. Auf dem Testsystem blieb das Paket gespeichert, während die Speicherintegrität aktiv war. Maßgeblich ist, welche Treiber Windows tatsächlich lädt. Nach einem USB-Portwechsel oder der Neuinstallation der alten Logitech-Software die Anzeige erneut prüfen.

**Zurück zum SRS-Treiber** steht nur bei bereits ausgeschalteter Speicherintegrität, vorhandenen Treiberpaketen, geprüfter Sicherung und abgeschlossenem Wechsel zur Verfügung. Das alte Paket ist inkompatibel mit Speicherintegrität. Windows kann das Laden verweigern. Das Programm kann gelöschte Pakete nicht aus der Sicherung installieren.

## Programm entfernen

Schließe das Programm und lösche den entpackten Programmordner. Die Treiberzuordnung bleibt bestehen. Bewahre die selbst angelegte Treibersicherung getrennt auf.

## Quellcode und Tests

[GitHub Actions](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) kompiliert den Quellcode in einem neuen Ordner und führt die Offline-Tests aus. Die unsignierten Testpakete enthalten ihre eigene Prüfsumme. Verwende für den normalen Betrieb das ZIP unter **Releases**. Die [Code signing policy](CODE_SIGNING.md) beschreibt die Freigabe und den Datenschutz. Die [Anleitung für Veröffentlichungen](https://github.com/michaelgz77-dot/zcinema-windows11/blob/main/RELEASE.md) erklärt den Probelauf und die Signierung.

`build.cmd` verwendet den mit Windows installierten .NET-Framework-Compiler für x64. Die lokale EXE wird dabei überschrieben. Kompiliere in einer separaten Kopie, wenn du die heruntergeladene Datei behalten möchtest. Ein eigener Build kann eine andere Prüfsumme haben.

```powershell
.\build.cmd
.\tests\test.cmd --offline
.\ZCinema-Win11.exe --status | Out-String
.\ZCinema-Win11.exe --test | Out-String
```

Die Offline-Tests prüfen die Geräte- und Treiberauswahl. `tests\test.cmd` ohne Option erwartet beide Pakete und eine angeschlossene Anlage. Das Programm prüft die aktive Treiberkette unabhängig vom ausgewählten INF-Paket. Bei `--test` bedeutet Status 0, dass die Zuordnung bestätigt und der Audiopuffer verarbeitet wurde. 3010 bedeutet ausstehender Neustart.

Technische Grundlagen sind [Microsoft USB-Audio](https://learn.microsoft.com/en-us/windows-hardware/drivers/audio/usb-audio-class-system-driver--usbaudio-sys-), [DiInstallDevice](https://learn.microsoft.com/en-us/windows/win32/api/newdev/nf-newdev-diinstalldevice) und [die Anforderungen der Speicherintegrität](https://learn.microsoft.com/en-us/windows-hardware/drivers/driversecurity/implement-hvci-compatible-code).

## Lizenz und Support

ZCinema-Win11 einschließlich Version 1.0.0 steht unter der [MIT-Lizenz](LICENSE). Du darfst das Programm kostenlos nutzen, ändern und weitergeben, auch kommerziell. Lege bei der Weitergabe den vollständigen Lizenztext mit dem Urheberrechtshinweis bei. Diese Freigabe ersetzt den früheren Nutzungshinweis im ursprünglichen ZIP-Archiv.

Das Projekt ist unabhängig von Logitech, SRS und Microsoft. Die Lizenz gilt nur für dieses Projekt. Originalsoftware und Treiber dieser Anbieter sind nicht enthalten. Bitte entferne persönliche Pfade, Geräteinstanz-IDs und Kontodaten vor dem Veröffentlichen von Fehlerberichten.
