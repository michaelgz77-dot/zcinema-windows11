# Code signing policy

**Version 1.0.0 is unsigned.** Check the [release notes](https://github.com/michaelgz77-dot/zcinema-windows11/releases) for the status of each download. A checksum helps detect a changed file but does not identify its publisher.

## Builds and approval

- [michaelgz77-dot](https://github.com/michaelgz77-dot) is the maintainer, committer, reviewer of external contributions and release approver.
- The maintainer reviews external changes, including edits to the build scripts and workflow. Multi-factor authentication is required for maintainers on GitHub and SignPath.
- [GitHub Actions](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/windows.yml) builds the utility from source on a GitHub-hosted Windows runner and runs offline tests. Pull requests and pushes cannot trigger the signing workflow.
- Only the project's own executable from a verified build may be submitted for signing. The maintainer must review the source revision, build results and file metadata and manually approve each signing request. No vendor driver, Logitech application or user backup may be submitted.
- The [release workflow](https://github.com/michaelgz77-dot/zcinema-windows11/actions/workflows/release.yml) defaults to an unsigned preview. Publication requires an explicit request on the main branch and manual approval in SignPath. After approval the workflow verifies the embedded signature, publisher, timestamp, version and correspondence to the original build before creating a public release.
- The following credit applies only to releases explicitly marked as signed. Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

## Privacy

ZCinema-Win11 reads device and driver information, Memory Integrity status and local backup files on your PC. It checks file hashes locally and sends test audio to the selected USB device. It has no telemetry, network access or automatic reporting. The project receives no device details or backup files from the utility.

GitHub hosts this project and its public issue tracker. Remove personal paths, device instance IDs and account details from any report you choose to post. Never attach driver backups.
