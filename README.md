<p align="center">
  <img src="assets/icon.png" alt="ytpub icon" width="128" height="128">
</p>

# ytpub

Upload videos to YouTube from the command line. Each episode has a JSON manifest that sets the video file, title, description, thumbnail, captions, playlist, languages, recording date, licence and visibility.

## Install

### Homebrew (macOS and Linux)

    brew tap repasscloud/ytpub https://github.com/repasscloud/ytpub
    brew install repasscloud/ytpub/ytpub

This installs a single native binary (Apple Silicon, Intel, Linux x64 and Linux arm64). It doesn't need .NET. Upgrade with `brew upgrade ytpub`.

### Release download

Download `ytpub-<version>-<platform>.tar.gz` from [Releases](https://github.com/repasscloud/ytpub/releases), check it against its `.sha256` file, extract it, and put `ytpub` somewhere on your `PATH`, such as `/usr/local/bin`.

The Linux binaries are built on Ubuntu 24.04 and need glibc 2.39 or newer, plus OpenSSL 3 (`libssl3`).

### .NET global tool

With the [.NET 10 SDK](https://dotnet.microsoft.com/download) on macOS, Linux or Windows:

    dotnet tool install --global ytpub --version 1.6.0 --add-source "$PWD/packages"

Run this from a clone of this repository. To upgrade, use `dotnet tool update` with the same arguments. If `ytpub` is not found afterwards, add the .NET tools folder to your `PATH`:

| OS | Tools folder |
| --- | --- |
| macOS / Linux | `~/.dotnet/tools` (e.g. `export PATH="$HOME/.dotnet/tools:$PATH"` in `~/.zshrc` or `~/.bashrc`) |
| Windows | `%USERPROFILE%\.dotnet\tools` (the installer normally adds this) |

### Build from source

    dotnet pack -c Release -o packages        # .NET tool package
    scripts/build-native.sh                   # native binary for this machine → dist/
    scripts/build-native.sh osx-arm64 osx-x64 # both Mac architectures

Native builds need the platform toolchain: Xcode command line tools on macOS, or `clang` and `zlib1g-dev` on Linux.

## Before you start

You need a Google account that owns or manages the YouTube channel, and a Google Cloud project with the **YouTube Data API v3** enabled.

## Set up Google OAuth

1. In Google Cloud Console, enable **YouTube Data API v3**.
2. Configure the OAuth consent screen. While it is in *Testing*, add your Google account as a test user. Refresh tokens for apps in testing usually expire after seven days, so you will need to log in again.
3. Create an **OAuth client ID** of type **Desktop app** and download its JSON file. Google names it something like `client_secret_1234-abcd.apps.googleusercontent.com.json`.
4. Move that file into the ytpub folder in your home directory and rename it to exactly **`client_secret.json`**.

### Where `client_secret.json` goes

ytpub reads `.ytpub/client_secret.json` in your user profile folder:

| OS | Full path |
| --- | --- |
| macOS | `/Users/<you>/.ytpub/client_secret.json` |
| Linux | `/home/<you>/.ytpub/client_secret.json` |
| Windows | `C:\Users\<you>\.ytpub\client_secret.json` (`%USERPROFILE%\.ytpub\client_secret.json`) |

Folders whose names start with `.` are hidden by default. On macOS press <kbd>Cmd</kbd>+<kbd>Shift</kbd>+<kbd>.</kbd> in Finder to show them. On Windows, turn on *View → Show → Hidden items* in Explorer, or just use the commands below.

**macOS / Linux**

    mkdir -p ~/.ytpub
    chmod 700 ~/.ytpub
    install -m 600 ~/Downloads/client_secret_*.json ~/.ytpub/client_secret.json

**Windows (PowerShell)**

    New-Item -ItemType Directory -Force "$env:USERPROFILE\.ytpub" | Out-Null
    Move-Item "$env:USERPROFILE\Downloads\client_secret_*.json" "$env:USERPROFILE\.ytpub\client_secret.json"
    icacls "$env:USERPROFILE\.ytpub" /inheritance:r /grant:r "${env:USERNAME}:(OI)(CI)F"

If you have more than one downloaded client file, use its full name instead of the wildcard.

The same folder later holds:

| Path | Contents |
| --- | --- |
| `.ytpub/client_secret.json` | Your OAuth client (you put it here) |
| `.ytpub/tokens/` | Refresh tokens per channel alias, in **plain text** |
| `.ytpub/channels/` | Alias → channel ID records shown by `ytpub auth list` |

Keep this folder out of backups that get shared, cloud-sync folders and git repositories. On macOS and Linux, ytpub sets the folder to mode `700`. On Windows, the `icacls` line above restricts it to your account. You can revoke access at any time in your Google account under *Security → Third-party connections*.

## Log in to a channel

    ytpub auth login sisters-with-mirrors
    ytpub auth list

The alias (`sisters-with-mirrors`) is a local label made of lowercase letters, numbers, `-` and `_`. Your browser opens. Pick the channel you want and check the channel ID that gets printed. Logging in again with the same alias refreshes the authorisation. It refuses a different channel, so use a new alias for each channel.

## Write a manifest

Copy [`youtube.json`](youtube.json) into each episode folder and edit it.

```json
{
  "channel": "sisters-with-mirrors",
  "video": "/Volumes/LaCie/Developer/swm-podcasts/output/2026-12-18/episode.mp4",
  "descriptionFile": "/Volumes/LaCie/Developer/swm-podcasts/output/2026-12-18/description.txt",
  "thumbnail": "/Volumes/LaCie/Developer/swm-podcasts/output/2026-12-18/thumbnail.png",
  "subtitles": [
    { "file": "/Volumes/LaCie/Developer/swm-podcasts/output/2026-12-18/english.srt", "language": "en", "name": "English" }
  ],
  "title": "Sisters with Mirrors | Season 1 Finale",
  "tags": ["podcast", "spirituality"],
  "categoryId": "24",
  "language": "en-AU",
  "audioLanguage": "en-AU",
  "recordingDate": "2026-12-18",
  "madeForKids": false,
  "containsSyntheticMedia": false,
  "paidProductPlacement": false,
  "license": "youtube",
  "embeddable": true,
  "publicStatsViewable": true,
  "notifySubscribers": false,
  "privacy": "private",
  "publishAt": null,
  "playlistId": null,
  "localizations": null
}
```

Paths must be absolute and literal. `~`, `$HOME` and `%USERPROFILE%` are not expanded. On Windows, write `"C:/Videos/episode.mp4"` or `"C:\\Videos\\episode.mp4"`, because JSON needs backslashes doubled. Unknown or misspelt keys are rejected.

### Fields

| Field | Required | YouTube Studio equivalent | Notes |
| --- | --- | --- | --- |
| `channel` | ✅ | — | Alias from `ytpub auth login` |
| `video` | ✅ | Upload file | `.mp4 .mov .webm .mkv .m4v .avi` |
| `title` | ✅ | Title | 1–100 characters, no `<` or `>` |
| `madeForKids` | ✅ | Audience | `true` or `false` |
| `descriptionFile` | | Description | `.txt` or `.md`, at most 5000 UTF-8 bytes |
| `thumbnail` | | Thumbnail | `.jpg .jpeg .png`, at most 2 MB |
| `subtitles` | | Subtitles | List of `{file, language, name}`. Timed `.srt` or `.vtt` |
| `tags` | | Tags | At most 500 characters in total |
| `categoryId` | | Category | Default `24` (Entertainment). `22` is People & Blogs, `27` is Education, `28` is Science & Technology |
| `language` | | **Title and description language** | BCP-47 code. Default `en-AU` |
| `audioLanguage` | | **Video language** | Spoken language. Defaults to `language` |
| `recordingDate` | | **Recording date** | `2026-12-18`, or `2026-12-18T19:00:00+10:30`. Must not be in the future. Optional. If it's missing, the upload still goes ahead with a warning, and at the end ytpub prints the exact `ytpub update` command to add it |
| `containsSyntheticMedia` | | Altered content | `true` if realistic altered or synthetic content is present |
| `paidProductPlacement` | | Paid promotion | `true` if the video has sponsorships or paid placement |
| `license` | | Licence | `youtube` (Standard YouTube Licence) or `creativeCommon` |
| `embeddable` | | Allow embedding | Default `true` |
| `publicStatsViewable` | | Show how many viewers like this video | Default `true` |
| `notifySubscribers` | | Publish to subscriptions feed and notify subscribers | Default `false` |
| `privacy` | | Visibility | `private` (default), `unlisted` or `public` |
| `publishAt` | | Schedule | Future time with offset, e.g. `"2027-01-01T19:00:00+10:30"`. Requires `privacy: "private"` |
| `playlistId` | | Playlists | An editable playlist ID. List them with `ytpub playlists` |
| `localizations` | | Title and description translations | See below |

Leave out (or set to `null`) any optional field you don't use. YouTube then keeps its own default.

### Translated titles and descriptions

```json
"localizations": {
  "fr": { "title": "Sisters with Mirrors | Finale de la saison 1", "descriptionFile": "/abs/path/description.fr.txt" },
  "es": { "title": "Sisters with Mirrors | Final de temporada 1" }
}
```

Each key is a language code that differs from `language`. The title follows the same rules as the main title.

### Set these in YouTube Studio

The YouTube Data API cannot set these, so set them by hand after uploading:

- **Video location.** Google deprecated the API's location fields in 2017 and now clears them on upload.
- **Caption certification.** This is the US FCC caption exemption, and it only matters for content that aired on US television. The API has no field for it.
- **Comments and ratings**, **Shorts remixing**, **end screens**, **cards** and **chapters** (chapters come from timestamps in the description).

## Upload

    ytpub upload ./youtube.json --dry-run
    ytpub upload ./youtube.json

`--dry-run` checks the manifest and that each file is readable, then prints a summary without calling the API. It doesn't check codecs, subtitle syntax, quota, channel permissions or YouTube processing.

A real upload sets the visibility straight away, then adds the thumbnail, captions and playlist entry. Use `private` if you want to review first. Publication doesn't wait for those extra steps.

The upload writes `youtube.json.receipt.json` next to the manifest to record its progress, and blocks repeat uploads from the same manifest. Keep the folder writable. If an upload is interrupted, check the receipt and YouTube Studio before moving the receipt aside for a fresh attempt, or finish the missing steps in Studio. "complete" means every API call was made. Check processing separately.

## Fix a video that's already uploaded

    ytpub update VIDEO_ID --recording-date 2026-11-14 --dry-run
    ytpub update VIDEO_ID --recording-date 2026-11-14
    ytpub update VIDEO_ID --audio-language en-AU
    ytpub update VIDEO_ID --publish-at 2027-01-09T19:00:00+10:30
    ytpub update VIDEO_ID --publish-at none

`update` changes only the fields you pass and leaves the rest of the video as it is. `--dry-run` fetches the video and shows each change as `old -> new` without saving anything. If you have saved more than one channel, add `--channel ALIAS`.

`--publish-at` schedules or reschedules a private video. It uses the same format as `publishAt` in the manifest: a future time with seconds and a UTC offset. `--publish-at none` cancels the schedule, and the video stays private. Only private videos that have never been published can be scheduled.

YouTube's API replaces a video's whole visibility settings in one go. So when you change the schedule, ytpub reads the current licence, embedding, likes and made-for-kids settings and sends them back unchanged. YouTube never reports the *altered or synthetic content* setting, though, so ytpub can't carry it over. If you set `containsSyntheticMedia` to `true` when you uploaded, check that setting in Studio after rescheduling.

## List and schedule all videos

    ytpub videos > list.tsv
    # edit the publish_at column in list.tsv
    ytpub schedule list.tsv --dry-run
    ytpub schedule list.tsv

`videos` lists every upload on the channel, oldest first, as tab-separated columns: `video_id`, `publish_at`, `visibility`, `published` and `title`. It opens directly in a spreadsheet. `publish_at` is written in the same format the manifest uses, in your local timezone.

`schedule` reads the first two columns of each line. Lines starting with `#` are ignored.

| `publish_at` value | Effect |
| --- | --- |
| `2026-12-22T10:00:00+10:30` | Schedule or reschedule for that time |
| `none` | Cancel the schedule. The video stays private |
| `-` | Leave the video as it is |

ytpub checks the whole file before it calls the API. A past time, a missing offset or a repeated video stops the run before anything changes. Public and unlisted videos can't be scheduled, so they're reported as `SKIP`, and the rest of the file still runs. Videos already at the requested time are reported as `SAME`.

Each change costs 50 units of YouTube API quota. The default quota is 10,000 a day, so that's about 200 changes. The note under [Fix a video that's already uploaded](#fix-a-video-thats-already-uploaded) about the altered-content setting applies here too.

## Other commands

    ytpub --version
    ytpub status VIDEO_ID      # upload/processing/privacy status
    ytpub scheduled            # future scheduled videos on the channel
    ytpub playlists            # playlist IDs, visibility and size

If you have saved more than one channel, add `--channel ALIAS`. `scheduled` scans the uploads playlist 50 videos at a time, so large channels use more API quota.

## Testing

    bash smoke.sh

This runs offline checks with dummy files and a throwaway home folder. It doesn't call the API.

## Contributing, security and licence

- [CONTRIBUTING.md](CONTRIBUTING.md)
- [SECURITY.md](SECURITY.md)
- [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md)
- [CHANGELOG.md](CHANGELOG.md)
- Released under the [MIT License](LICENSE).

ytpub is not affiliated with or endorsed by Google or YouTube.
