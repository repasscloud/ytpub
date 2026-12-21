class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/repasscloud/ytpub"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.0/ytpub-1.4.0-osx-arm64.tar.gz"
      sha256 "757d5ba996782291247708f24aa7ec6ae3ac07ce37ed3da8a095f24b2fd34334"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.0/ytpub-1.4.0-osx-x64.tar.gz"
      sha256 "83ae5ab364c3ba6d3a7a8cb3f51b588e951e9ecfcad00f967742e36485032c9d"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.0/ytpub-1.4.0-linux-arm64.tar.gz"
      sha256 "bf64e7f8c38f65a405355c921bf646d056e51b3af08c34cb95b09fd6b3d9ff7d"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.4.0/ytpub-1.4.0-linux-x64.tar.gz"
      sha256 "27aa0bd582a005b3b14b9f23ad71ba696905bd77fcf03eca99a026251bcc4d8e"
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
