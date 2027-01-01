# Logitech Z-Cinéma on Windows 11

[Deutsche Anleitung](README.md) · [Free download for Windows 11 x64](https://github.com/michaelgz77-dot/zcinema-windows11/releases/latest) · [Report a problem](https://github.com/michaelgz77-dot/zcinema-windows11/issues)

[![Windows build and tests](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) · [MIT License](LICENSE) · [Code signing policy](CODE_SIGNING.md)

**ZCinema-Win11** checks whether Windows is still loading the legacy SRS filter for your Z-Cinéma. If needed, it switches just the speaker system to Microsoft's built-in USB Audio driver. The Logitech application stays installed. The utility does not change Windows security settings.

On one Windows 11 25H2 x64 PC, the owner confirmed music playback, volume, bass, treble and remote control after the switch and a further restart with Memory Integrity running. The proprietary SRS TruSurround HD effect was not independently verified. Results may vary.

## Before you start

- Connect **one** Z-Cinéma via USB. The supported audio interface is `USB\VID_046D&PID_0A0F&MI_00`. This release is for x64. Other models and ARM64 have not been tested.
- Under **Releases → Assets**, download `ZCinema-Win11-v<VERSION>-x64.zip`. Compare the ZIP's SHA-256 hash with the `.zip.sha256` file on the release page. Extract it to a separate folder and compare the EXE's hash with `SHA256SUMS.txt` inside that ZIP. Stop if either hash differs.
- **Version 1.0.0 is unsigned.** See its [original checksum](https://github.com/michaelgz77-dot/zcinema-windows11/blob/v1.0.0/SHA256SUMS.txt). For releases marked as signed, check **Properties → Digital Signatures → Details** for a valid signature from **SignPath Foundation**. Stop if the signature is missing or invalid. Keep your security protections enabled.
- Run `ZCinema-Win11.exe` as a normal user. The interface is in German. Select **Still prüfen** (silent test). It sends silent audio only to the Z-Cinéma.

| German status | What to do |
| --- | --- |
| Microsoft USB-Audio, SRS-Filter nicht geladen | The SRS filter is absent. No driver switch is needed. Check your output level and playback. |
| SRS-Filter von 2007 | Back up the original driver package as described below. |
| Wechsel noch nicht abgeschlossen | Save your work, restart Windows and check again. |
| Gerät nicht bereit or an unknown configuration | Check the USB connection and hardware ID. Do not install unrelated drivers. |

## Switch from SRS to Microsoft USB Audio

**For existing installations with the recognized SRS package 1.4.2.0 only.** If the speakers already work with USB Audio on a clean Windows installation, you do not need the legacy package. It is not included.

1. Open `%ProgramFiles%\Logitech\Z Cinema\Driver` in File Explorer. Copy the eight original files into a new folder at `%LOCALAPPDATA%\ZCinema-Win11\Sicherung-1.4.2.0`. Create missing folders as needed. Do not overwrite an existing backup.
2. Select **Still prüfen**. Switching requires **8/8 geprüft** (all files verified) and both driver packages. The utility checks the [expected file hashes](src/Safety.cs). Stop if your package does not match.
3. Pause playback and close applications using the speakers. Select **Auf Microsoft wechseln** (switch to Microsoft). Review the confirmation and Windows administrator prompt. Both driver packages remain installed. Audio may stop briefly and the default output or volume may change.
4. If Windows requests a restart, save your work and choose **Restart**. Keep the same USB port. Reopen the utility and look for **Microsoft**, **wdma_usb.inf**, **USB-Audio gestartet** (started) and **SRS-Filter nicht geladen** (filter absent).
5. In **Settings → System → Sound**, select the Z-Cinéma and start at low volume. **Links / rechts hören** plays a short tone on the left and then the right. Test the Logitech application and remote separately. A silent test alone cannot confirm audible playback.
6. Check **Windows Security → Device security → Core isolation details → Memory integrity**. If off, follow [Microsoft's instructions](https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity). Restart and check for **Speicherintegrität ein** (Memory Integrity running). If blocked, inspect the driver names and follow [Microsoft's troubleshooting guidance](https://support.microsoft.com/en-us/windows/hardware/drivers/a-driver-can-t-load-on-this-device). Never manually delete system files.

## Limits and rollback

Windows may still flag `ZCinema_SRS_amd64.sys` in the driver store. On the test PC the old package remained in the store while Memory Integrity was running. Check which driver is actually loaded, especially after changing USB ports or reinstalling Logitech software.

**Zurück zum SRS-Treiber** (restore SRS) requires both installed packages, the verified backup, a completed switch and Memory Integrity already off. Windows may refuse to load the old filter, which is incompatible with Memory Integrity. The utility cannot reinstall deleted packages from the backup.

## Remove the utility

Close the program and delete the extracted application folder. This leaves the driver selection in place. Keep the driver backup you made in a separate location.

## Build and test

[GitHub Actions](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) compiles the source in a new directory and runs the offline tests. Unsigned test packages include their own checksum. For normal use, download the ZIP under **Releases**. See the [Code signing policy](CODE_SIGNING.md) for approval and privacy details and the [maintainer guide in German](https://github.com/michaelgz77-dot/zcinema-windows11/blob/main/RELEASE.md) for signing instructions.

`build.cmd` uses the Windows .NET Framework x64 compiler and replaces the local executable. Build in a separate copy to keep the distributed file. A local build may have a different hash.

```powershell
.\build.cmd
.\tests\test.cmd --offline
.\ZCinema-Win11.exe --status | Out-String
.\ZCinema-Win11.exe --test | Out-String
```

The offline tests check device and driver selection. Running `tests\test.cmd` without options also requires the hardware and both packages. The utility checks the active driver stack separately from the selected INF. For `--test`, exit code 0 indicates a confirmed driver state and a drained audio buffer. Code 3010 means a restart is pending.

See [Microsoft USB Audio](https://learn.microsoft.com/en-us/windows-hardware/drivers/audio/usb-audio-class-system-driver--usbaudio-sys-), [DiInstallDevice](https://learn.microsoft.com/en-us/windows/win32/api/newdev/nf-newdev-diinstalldevice) and [Memory Integrity compatibility](https://learn.microsoft.com/en-us/windows-hardware/drivers/driversecurity/implement-hvci-compatible-code).

## License and support

ZCinema-Win11, including version 1.0.0, is available under the [MIT License](LICENSE). You may use, modify and redistribute it free of charge, including for commercial purposes. Include the full license and copyright notice when redistributing it. This grant supersedes the earlier usage notice in the original ZIP archive.

This project is independent of Logitech, SRS and Microsoft. The license covers this project only. No third-party drivers or vendor software are distributed. Remove personal paths, device instance IDs and account information before posting reports.
