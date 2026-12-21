class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/repasscloud/ytpub"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.1/ytpub-1.4.1-osx-arm64.tar.gz"
      sha256 "96e9200d65f71bf754f674beca9d3a83dfd16fe31107750511f997fc934d874b"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.1/ytpub-1.4.1-osx-x64.tar.gz"
      sha256 "c22c8c1b573b9cd8ec18f579901e315308e295650d771a8315730aa88cbcb242"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.1/ytpub-1.4.1-linux-arm64.tar.gz"
      sha256 "faf8dcb1437a89e6d20e5d4d146687e002c94b7a198654e9412ad6e54e2001db"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.1/ytpub-1.4.1-linux-x64.tar.gz"
      sha256 "3615de142b98e36a49447e1f32034ac1f4cb2619e793d49e4d68ac990d6d4e49"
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
