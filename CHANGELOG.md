# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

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

[Unreleased]: ../../compare/v1.2.0...HEAD
[1.2.0]: ../../compare/v1.1.0...v1.2.0
[1.1.0]: ../../compare/v1.0.0...v1.1.0
[1.0.0]: ../../releases/tag/v1.0.0
