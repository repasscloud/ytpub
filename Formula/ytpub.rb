class Ytpub < Formula
  desc "Upload videos to YouTube from a JSON manifest per episode"
  homepage "https://github.com/repasscloud/ytpub"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.6.0/ytpub-1.6.0-osx-arm64.tar.gz"
      sha256 "fe8872a9383f50c44cb13b293f8ca7a4b2694ed1e8e92b7e5f912fa7b9188676"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.6.0/ytpub-1.6.0-osx-x64.tar.gz"
      sha256 "82f1fb6d8157746f066bb1c76449a9406f61f9648b80744a833a44530239b025"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.6.0/ytpub-1.6.0-linux-arm64.tar.gz"
      sha256 "71b8fd2dfb859d79a8239dac6fa6c44a449f7451c889e57810acbbd3b3e3eca8"
    end
    on_intel do
      url "https://github.com/repasscloud/ytpub/releases/download/v1.6.0/ytpub-1.6.0-linux-x64.tar.gz"
      sha256 "53a3e77c710784eb245ced068aa1f1175c206a1bda8a6789db498bee4be48a5a"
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
