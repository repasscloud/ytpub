class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/repasscloud/ytpub"
  version "1.3.0"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.3.0/ytpub-1.3.0-osx-arm64.tar.gz"
      sha256 "7a404321deddb5d055e13f18e0a3351129fd01023ce4da36e506a810893351c5"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.3.0/ytpub-1.3.0-osx-x64.tar.gz"
      sha256 "246cd7aa4f6cb96ec4e2ca1a70b8383fabc2a45f30c9463aea21e0ec4a435e70"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.3.0/ytpub-1.3.0-linux-arm64.tar.gz"
      sha256 "c208f04b7316af1611635c154d97854c5ede5b7c25753615abb72118657e500d"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.3.0/ytpub-1.3.0-linux-x64.tar.gz"
      sha256 "1b10f358a3d8fbb62bda2361c31bf615943be087ed3b5636dafd567dec3d48c4"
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
