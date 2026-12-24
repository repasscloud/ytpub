# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- The Homebrew formula now lives in the RePass Cloud tap: `brew install repasscloud/tap/ytpub`. This repository no longer serves as a tap.

## [1.6.0] - 2026-12-22

### Added

- `ytpub videos [--channel ALIAS]` lists every upload on the channel as tab-separated columns: video ID, scheduled publish time, visibility, published time and title.
- `ytpub schedule FILE [--channel ALIAS] [--dry-run]` schedules, reschedules or cancels many videos from an edited `ytpub videos` list. It checks the whole file before calling the API, skips videos that can't be scheduled, and reports each change.

### Changed

- The channel line that commands print after logging in now goes to stderr, so `ytpub videos > list.tsv` captures only the list.

## [1.5.0] - 2026-12-21

### Added

- `ytpub update VIDEO_ID --publish-at TIME` schedules or reschedules a private video. `--publish-at none` cancels the schedule. The dry run and the result show times in your local timezone.

### Changed

- `publishAt` errors now include an example timestamp.

## [1.4.1] - 2026-12-21

### Changed

- The missing-`recordingDate` warning now says the field is optional and that the upload goes ahead without it.
- After an upload without a recording date, ytpub prints the `ytpub update <video id> --recording-date YYYY-MM-DD --channel <alias>` command for the new video.
- The smoke test checks that a manifest without `recordingDate` passes with a warning.

## [1.4.0] - 2026-12-21

### Added

- `ytpub update VIDEO_ID --recording-date DATE --audio-language CODE [--channel ALIAS] [--dry-run]` sets the recording date and spoken language on a video that's already uploaded, and changes nothing else.
- `upload` (including `--dry-run`) warns when `recordingDate` is missing.

### Changed

- The upload summary shows `recorded not set` instead of a blank.
- `scripts/build-native.sh` restores packages for each target explicitly, so a native build after a plain `dotnet build` no longer fails with NETSDK1047.

## [1.3.0] - 2026-12-21

### Added

- Native AOT single-file binaries for macOS (arm64, x64) and Linux (x64, arm64), with no .NET runtime needed. Build them with `scripts/build-native.sh`.
- Homebrew formula (`Formula/ytpub.rb`): `brew tap repasscloud/ytpub https://github.com/repasscloud/ytpub && brew install repasscloud/ytpub/ytpub`.
- GitHub Actions release workflow. Pushing a `v*` tag builds, smoke-tests and publishes all four binaries with SHA-256 checksums.
- `scripts/update-formula.sh` regenerates the formula from a release's checksums.
- `ytpub --version`.
- App icon (`assets/icon.svg`, `assets/icon.png`), shown in the README and embedded in the NuGet package.

### Changed

- JSON reading and writing now uses source-generated serializers, in preparation for a native AOT single-binary build. Receipt and channel files keep the same format.

## [1.2.0] - 2026-12-21

### Added

- `audioLanguage` manifest field (Studio: *Video language*). If you leave it out, it defaults to `language`, so every upload now sends the spoken language.
- `recordingDate` manifest field (Studio: *Recording date*). Takes `YYYY-MM-DD` or an ISO 8601 timestamp with an offset.
- `license` (`youtube` or `creativeCommon`), `embeddable`, `publicStatsViewable` and `paidProductPlacement` manifest fields.
- `localizations` manifest field for translated titles and descriptions.
- Dry-run summary line showing the languages, recording date, licence and number of localizations.
- Smoke tests for the new fields.
- MIT `LICENSE`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md` and `CODE_OF_CONDUCT.md`.
- NuGet package metadata (authors, description, licence, README).

### Changed

- `language` and `audioLanguage` must now be BCP-47-style codes (e.g. `en`, `en-AU`).
- README rewritten. It now covers where `client_secret.json` goes on macOS, Linux and Windows, lists every manifest field next to its YouTube Studio name, and names the settings that only Studio can set (video location, caption certification).
- Example `youtube.json` now includes every supported field.

## [1.1.0] - 2026-12-21

### Added

- `ytpub playlists [--channel ALIAS]` lists playlist IDs, visibility and video counts.
- `<Version>` set in the project file.

## [1.0.0] - 2026-12-21

### Added

- First release: `auth login`, `auth list`, `upload` (with `--dry-run`), `status` and `scheduled` commands.
- JSON episode manifest with video, title, description file, thumbnail, captions, tags, category, metadata language, privacy, scheduled publishing, playlist, made-for-kids, synthetic-media and notify-subscribers settings.
- Upload receipts to prevent repeat submissions from the same manifest.
- Offline `smoke.sh` checks.

[Unreleased]: ../../compare/v1.6.0...HEAD
[1.6.0]: ../../compare/v1.5.0...v1.6.0
[1.5.0]: ../../compare/v1.4.1...v1.5.0
[1.4.1]: ../../compare/v1.4.0...v1.4.1
[1.4.0]: ../../compare/v1.3.0...v1.4.0
[1.3.0]: ../../compare/v1.2.0...v1.3.0
[1.2.0]: ../../compare/v1.1.0...v1.2.0
[1.1.0]: ../../compare/v1.0.0...v1.1.0
[1.0.0]: ../../releases/tag/v1.0.0
