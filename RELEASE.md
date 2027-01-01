# Signierte Windows-Version veröffentlichen

Der Workflow [Signed Windows release](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/release.yml) startet ausschließlich manuell im Hauptprojekt auf `main`. Ein normaler Push, ein Tag oder ein Pull Request kann keine Signatur anfordern. Die Versionsnummer in [release.yml](.github/workflows/release.yml) ist für 1.0.1 auf `1.0.1` gesetzt. Die EXE muss dazu die Dateiversion `1.0.1.0` haben.

## Probelauf ohne SignPath

Wähle unter **Actions → Signed Windows release → Run workflow** den Branch `main`. Lass **Submit to SignPath and publish after manual signing approval** ausgeschaltet. Starte den Workflow. Die Schritte `build` und `package` sollen erfolgreich sein. `sign` und `publish` werden übersprungen.

Der Test erstellt ein ZIP mit dem Zusatz `UNSIGNED-PREVIEW`. Er prüft die Dateiliste und Prüfsummen und stellt sicher, dass der Freigabeschritt eine unsignierte EXE und eine falsche Version ablehnt. Der Test legt weder einen Git-Tag noch eine Veröffentlichung an.

## Einmalig nach Zusage der SignPath Foundation

1. Bestätige die Einladung, richte Mehrfaktor-Authentifizierung für GitHub und SignPath ein und prüfe die [Projektrollen](CODE_SIGNING.md). Verknüpfe gemäß [SignPath-Anleitung für GitHub](https://docs.signpath.io/trusted-build-systems/github) das Projekt mit GitHub.com als vertrauenswürdigem Build-System. Falls die GitHub-App für die Prüfung benötigt wird, beschränke die Installation auf dieses öffentliche Repository.
2. Verwende eine Produktionsrichtlinie mit **manueller Freigabe** und einem gültigen, zeitgestempelten Authenticode-Zertifikat der SignPath Foundation. Beschränke die Herkunft auf dieses Repository, `main` und den Workflow `.github/workflows/release.yml`. Stelle sicher, dass ein manueller Start über `workflow_dispatch` erlaubt ist.
3. Gleiche die von SignPath freigegebene Artefaktkonfiguration mit [ci/signpath.xml](ci/signpath.xml) ab. Die Eingabe ist ein ZIP mit genau einer Datei `ZCinema-Win11.exe` im Stammverzeichnis. Die Konfiguration nutzt den Parameter `version` für Produkt- und Dateiversion und verlangt den Produktnamen `ZCinema-Win11`. Bei Abweichungen die Einstellungen mit SignPath klären, bevor du die Veröffentlichung startest.
4. Öffne [Settings → Environments](https://github.com/michaelgz77-dot/zcinema-windows11/settings/environments). Verwende die Umgebung `signpath`. Beschränke **Deployment branches and tags** auf **Selected branches and tags** mit genau einer Branch-Regel für `main`. Hinterlege die folgenden Werte aus SignPath in dieser Umgebung.

| Art | Name | Wert |
| --- | --- | --- |
| Secret | `SIGNPATH_API_TOKEN` | API-Token mit Einreichungsrecht für das Projekt, ohne Freigaberecht |
| Variable | `SIGNPATH_ORGANIZATION_ID` | Organisations-ID |
| Variable | `SIGNPATH_PROJECT_SLUG` | Projektkennung |
| Variable | `SIGNPATH_SIGNING_POLICY_SLUG` | Kennung der Produktionsrichtlinie |
| Variable | `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG` | Kennung der abgestimmten ZIP-Konfiguration |

Den Token nur direkt als **Environment secret** eingeben. Er gehört weder in den Quellcode noch in ein Ticket, einen Chat oder ein Protokoll. GitHub stellt das kurzlebige Veröffentlichungstoken selbst bereit. Der private Signaturschlüssel bleibt bei SignPath.

## Version 1.0.1 freigeben

1. Prüfe den letzten Commit auf `main` einschließlich Workflow, Build-Skripten und [Release-Text](ci/release-notes.md). Kontrolliere die automatischen Tests. Teste die Vorschau bei Bedarf am Gerät ohne Treiberwechsel. Der Hardwaretest ist kein Teil des GitHub-Builds.
2. Starte denselben Workflow auf `main` und aktiviere dieses Mal **Submit to SignPath and publish after manual signing approval**. Lege `v1.0.1` nicht vorab an. Die Versionsnummer ergibt sich aus dem Workflow.
3. Öffne die Signaturanfrage in SignPath. Vergleiche Repository, Commit, Build, Dateiname, Version und Produktionsrichtlinie und bestätige die Anfrage innerhalb von 60 Minuten. Diese Freigabe ist für jede Veröffentlichung erforderlich. Die Aufnahme in das Programm allein reicht dafür nicht aus.
4. Nach der Freigabe prüft ein eigener Job die EXE unter Windows. Die Archivdatei enthält die signierte EXE, deren neue Prüfsumme, beide Anleitungen, die Lizenz und die Signierrichtlinie. Nur der letzte Job darf den Tag und den öffentlichen Release mit ZIP und separater SHA-256-Datei erstellen. Prüfe anschließend [Releases](https://github.com/michaelgz77-dot/zcinema-windows11/releases) und die digitale Signatur im heruntergeladenen ZIP.

## Wenn ein Schritt fehlschlägt

Bei fehlenden Einstellungen, einer Ablehnung oder einem Timeout bricht der Ablauf ab. Prüfe offene Signaturanfragen vor einem erneuten Start. Bei geänderter Branch-Spitze starte einen neuen Lauf mit dem geprüften Commit. Falls der Upload fehlschlägt, prüfe zuerst, ob GitHub einen Entwurf oder Tag angelegt hat. Der Workflow überschreibt keine bestehende Version. Verwende niemals die Vorschau als Ersatz für eine signierte Veröffentlichung.
