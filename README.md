# ytpub

Use the .NET 10 SDK. From this extracted directory install the bundled local tool.

    dotnet tool install --global ytpub --version 1.0.0 --add-source "$PWD/packages"
    export PATH="$HOME/.dotnet/tools:$PATH"

To rebuild from source use `dotnet pack -c Release -o packages` before installation.
Run `bash smoke.sh` for offline checks using dummy files.

Enable YouTube Data API v3 and configure a Desktop app OAuth client. Add your Google account as a test user if testing. Enable the youtube.force-ssl scope for channel, video, playlist and caption operations. External testing refresh tokens typically expire after seven days.

    mkdir -p ~/.ytpub
    chmod 700 ~/.ytpub
    install -m 600 ~/Downloads/client_secret.json ~/.ytpub/client_secret.json
    ytpub auth login sisters-with-mirrors
    ytpub auth list

Adjust the download filename as needed. Choose the intended channel in your browser and verify the printed ID. Aliases are local labels. Login again refreshes authorisation. A different channel requires a different alias. Tokens are plaintext in ~/.ytpub/tokens. Protect this folder and exclude it from sharing. Revoke access in your Google account if needed.

Copy youtube.json to each episode directory. Replace the example absolute paths. Use literal paths without ~ or environment variables. Set madeForKids appropriately. Optional containsSyntheticMedia takes a boolean. Omit unused descriptionFile, thumbnail, playlistId, subtitles or publishAt. Each caption needs file, language and name. Use timed SRT or VTT. Set playlistId to an editable playlist ID. Use private, public or unlisted. For scheduling use private and a future publishAt such as "2027-01-01T19:00:00+10:30".

    ytpub upload ./youtube.json --dry-run
    ytpub upload ./youtube.json
    ytpub status VIDEO_ID
    ytpub scheduled

Append --channel sisters-with-mirrors to status or scheduled if multiple channels are saved. Scheduled scans the channel uploads playlist in pages of 50 and prints future scheduled videos, excluding live event schedules. Large channels require more API calls. Auth list shows local records only.

Dry-run checks manifest and file access, not codecs, subtitle syntax, quota, channel permissions or YouTube processing. Real uploads set visibility immediately, before adding the thumbnail, captions and playlist entry. Choose private for review. Publication does not wait for accessory uploads.

Keep the manifest directory writable. The adjacent .receipt.json records progress and blocks repeat submissions from the same path. If interrupted, check the receipt and YouTube Studio before moving the receipt aside for a fresh attempt. Finish missing steps in Studio if the video already exists. No automatic restart across processes or duplicate detection across different manifests. Complete means API submissions finished. Check processing separately.
