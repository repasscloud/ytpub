#!/usr/bin/env bash
# Build a native AOT single-file ytpub binary and package it as dist/ytpub-<version>-<rid>.tar.gz.
# Usage: scripts/build-native.sh [rid ...]   (default: the current machine, e.g. osx-arm64)
# macOS can build osx-arm64 and osx-x64. Linux targets must be built on Linux (see .github/workflows/release.yml).
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ytpub.csproj)
if [ $# -eq 0 ]; then
  case "$(uname -s)-$(uname -m)" in
    Darwin-arm64) set -- osx-arm64 ;; Darwin-x86_64) set -- osx-x64 ;;
    Linux-aarch64) set -- linux-arm64 ;; Linux-x86_64) set -- linux-x64 ;;
    *) echo "Pass a runtime identifier" >&2; exit 1 ;;
  esac
fi
mkdir -p dist
for rid in "$@"; do
  out="dist/$rid"
  rm -rf "$out"
  # Restore explicitly: an earlier RID-less build can leave obj/ without this target.
  dotnet restore ytpub.csproj -r "$rid" -p:PublishAot=true
  dotnet publish ytpub.csproj -c Release -r "$rid" -p:PublishAot=true --no-restore -o "$out"
  rm -f "$out"/*.dbg "$out"/*.dsym "$out"/*.pdb
  rm -rf "$out"/*.dSYM
  cp LICENSE README.md "$out/"
  tarball="dist/ytpub-$version-$rid.tar.gz"
  tar -czf "$tarball" -C "$out" ytpub LICENSE README.md
  (cd dist && shasum -a 256 "$(basename "$tarball")" > "$(basename "$tarball").sha256")
  echo "Built $tarball ($(du -h "$out/ytpub" | cut -f1) binary)"
  cat "$tarball.sha256"
done
