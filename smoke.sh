#!/bin/bash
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
test ! -e "$temp/.ytpub"
for edit in 's|/[^"]*episode.mp4|relative.mp4|' 's/english.srt/missing.srt/' 's/"publishAt": null/"publishAt": "2000-01-01T00:00:00Z"/' 's/privacy/privcy/'; do
  sed "$edit" "$temp/test.json" > "$temp/bad.json"
  if ytpub upload "$temp/bad.json" --dry-run; then exit 1; fi
done
for command in "status example" "scheduled" "auth login ../bad"; do
  if ytpub $command; then exit 1; fi
done
echo 'Offline checks passed'
