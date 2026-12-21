#!/usr/bin/env bash
# Regenerate Formula/ytpub.rb from the .sha256 files of a published GitHub release.
# Usage: scripts/update-formula.sh 1.3.0
set -euo pipefail
cd "$(dirname "$0")/.."
version=${1:?version, e.g. 1.3.0}
repo=repasscloud/ytpub
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
gh release download "v$version" --repo "$repo" --pattern '*.sha256' --dir "$tmp"
sha() { cut -d' ' -f1 "$tmp/ytpub-$version-$1.tar.gz.sha256"; }
url() { echo "https://github.com/$repo/releases/download/v$version/ytpub-$version-$1.tar.gz"; }
cat > Formula/ytpub.rb <<RUBY
class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/$repo"
  version "$version"
  license "MIT"

  on_macos do
    on_arm do
      url "$(url osx-arm64)"
      sha256 "$(sha osx-arm64)"
    end
    on_intel do
      url "$(url osx-x64)"
      sha256 "$(sha osx-x64)"
    end
  end

  on_linux do
    on_arm do
      url "$(url linux-arm64)"
      sha256 "$(sha linux-arm64)"
    end
    on_intel do
      url "$(url linux-x64)"
      sha256 "$(sha linux-x64)"
    end
  end

  def install
    bin.install "ytpub"
  end

  def caveats
    <<~EOS
      Put your Google OAuth client file at ~/.ytpub/client_secret.json, then run:
        ytpub auth login <alias>
    EOS
  end

  test do
    assert_match version.to_s, shell_output("#{bin}/ytpub --version")
    assert_match "ytpub upload", shell_output("#{bin}/ytpub --help")
  end
end
RUBY
echo "Wrote Formula/ytpub.rb for $version"
