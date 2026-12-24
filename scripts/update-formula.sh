#!/usr/bin/env bash
# Write Formula/ytpub.rb into a checkout of repasscloud/homebrew-tap, using the
# .sha256 files of a published GitHub release. The release workflow runs this and
# pushes the result to the tap's dev branch.
# Usage: scripts/update-formula.sh 1.3.0 path/to/homebrew-tap
set -euo pipefail
version=${1:?version, e.g. 1.3.0}
repo=repasscloud/ytpub
tap=${2:?path to a homebrew-tap checkout}
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
gh release download "v$version" --repo "$repo" --pattern '*.sha256' --dir "$tmp"
sha() { cut -d' ' -f1 "$tmp/ytpub-$version-$1.tar.gz.sha256"; }
url() { echo "https://github.com/$repo/releases/download/v$version/ytpub-$version-$1.tar.gz"; }
cat > "$tap/Formula/ytpub.rb" <<RUBY
class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/$repo"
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
echo "Wrote $tap/Formula/ytpub.rb for $version"
