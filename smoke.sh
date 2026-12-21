#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
temp=$(mktemp -d)
trap 'rm -rf "$temp"' EXIT
export HOME="$temp"
mkdir "$temp/media files"
for f in episode.mp4 description.txt english.srt thumbnail.png; do echo fixture > "$temp/media files/$f"; done
sed "s|/Volumes/LaCie/Developer/swm-podcasts/output/2026-12-18|$temp/media files|g" youtube.json > "$temp/test.json"
ytpub auth list
ytpub upload "$temp/test.json" --dry-run
sed 's/"localizations": null/"localizations": {"fr": {"title": "Finale de la saison 1", "descriptionFile": "DESC"}}/' "$temp/test.json" | sed "s|DESC|$temp/media files/description.txt|" > "$temp/localized.json"
ytpub upload "$temp/localized.json" --dry-run
test ! -e "$temp/.ytpub"
for edit in 's|/[^"]*episode.mp4|relative.mp4|' 's/english.srt/missing.srt/' 's/"publishAt": null/"publishAt": "2000-01-01T00:00:00Z"/' 's/privacy/privcy/' 's/"recordingDate": "2026-12-18"/"recordingDate": "2999-01-01"/' 's/"recordingDate": "2026-12-18"/"recordingDate": "18\/12\/2026"/' 's/"license": "youtube"/"license": "cc"/' 's/"audioLanguage": "en-AU"/"audioLanguage": "English"/' 's/"localizations": null/"localizations": {"en-AU": {"title": "Same as default"}}/' 's/"localizations": null/"localizations": {"fr": {"title": ""}}/'; do
  sed "$edit" "$temp/test.json" > "$temp/bad.json"
  if ytpub upload "$temp/bad.json" --dry-run; then exit 1; fi
done
sed '/"recordingDate"/d' "$temp/test.json" > "$temp/nodate.json"
# recordingDate is optional: a missing date warns but must not fail the upload checks.
nodate=$(ytpub upload "$temp/nodate.json" --dry-run 2>&1)
grep -q 'WARNING: recordingDate is not set (optional)' <<<"$nodate"
grep -q 'Local checks passed' <<<"$nodate"
printf '# video_id\tpublish_at\n3TL3XKPIjms\t2000-01-01T10:00:00+10:30\n' > "$temp/past.tsv"
printf '3TL3XKPIjms\t2999-01-01T10:00\n' > "$temp/noseconds.tsv"
printf 'not-an-id\t2999-01-01T10:00:00+10:30\n' > "$temp/badid.tsv"
printf '3TL3XKPIjms\tnone\n3TL3XKPIjms\t-\n' > "$temp/dup.tsv"
printf '3TL3XKPIjms\t2999-01-01T10:00:00+10:30\nsRSEaH9Auv4\t-\n' > "$temp/good.tsv"
for f in past noseconds badid dup; do
  if ytpub schedule "$temp/$f.tsv" --dry-run; then exit 1; fi
done
# A valid file parses offline, then stops at login because no channel is saved.
good=$(ytpub schedule "$temp/good.tsv" --dry-run 2>&1 || true)
grep -q '1 to schedule or cancel, 1 left as is' <<<"$good"
grep -q 'Log in first' <<<"$good"
for command in "videos" "status example" "scheduled" "auth login ../bad" "update 3TL3XKPIjms" "update bad-id --recording-date 2026-01-01" \
    "update 3TL3XKPIjms --recording-date 2999-01-01" "update 3TL3XKPIjms --audio-language English" "update 3TL3XKPIjms --recording-date" \
    "update 3TL3XKPIjms --recording-date 2026-01-01" "update 3TL3XKPIjms --publish-at 2000-01-01T00:00:00Z" \
    "update 3TL3XKPIjms --publish-at 2027-01-09T19:00" "update 3TL3XKPIjms --publish-at tomorrow" "update 3TL3XKPIjms --publish-at"; do
  if ytpub $command; then exit 1; fi
done
echo 'Offline checks passed'
