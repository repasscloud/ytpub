class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/repasscloud/ytpub"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.5.0/ytpub-1.5.0-osx-arm64.tar.gz"
      sha256 "f4e0b011c1553065b08846000d286175965e185651710db5ba7fa2a6dc5a57ce"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.5.0/ytpub-1.5.0-osx-x64.tar.gz"
      sha256 "298aec0e839b806977f14530546a4408fa9eb3b6128b32f9e24397e17b61d4de"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.5.0/ytpub-1.5.0-linux-arm64.tar.gz"
      sha256 "e35d18f486f3d31b2ec1fe6b300be7aab8ded9f2adab322313bf08043dc12ac0"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.5.0/ytpub-1.5.0-linux-x64.tar.gz"
      sha256 "bfd4ba2c95f97b2071f208f08e4e87833a61ca67145a1456898c345a5744cb07"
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
