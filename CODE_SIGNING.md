# Code signing policy

**Version 1.0.0 is unsigned.** The project is seeking support from the [SignPath Foundation](https://signpath.org/). No certificate has been granted or used. Check the [release notes](https://github.com/michaelgz77-dot/zcinema-windows11/releases) for the status of each download. A checksum helps detect a changed file but does not identify its publisher.

## Builds and approval

- [michaelgz77-dot](https://github.com/michaelgz77-dot) is the maintainer, committer, reviewer of external contributions and release approver.
- The maintainer reviews external changes, including edits to the build scripts and workflow. Multi-factor authentication is required for maintainers on GitHub and SignPath.
- [GitHub Actions](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) builds the utility from source on a GitHub-hosted Windows runner and runs offline tests. Pull requests only build and test. No workflow signs or publishes a release automatically.
- Only the project's own executable from a verified build may be submitted for signing. The maintainer must review the source revision, build results and file metadata and manually approve each signing request. No vendor driver, Logitech application or user backup may be submitted.
- If approved, the signing credit will be “Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).” It will apply only to releases explicitly marked as signed.

## Privacy

ZCinema-Win11 reads device and driver information, Memory Integrity status and local backup files on your PC. It checks file hashes locally and sends test audio to the selected USB device. It has no telemetry, network access or automatic reporting. The project receives no device details or backup files from the utility.

GitHub hosts this project and its public issue tracker. Remove personal paths, device instance IDs and account details from any report you choose to post. Never attach driver backups.
