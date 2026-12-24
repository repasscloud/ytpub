# Contributing to ytpub

Thanks for helping. Bug reports, documentation fixes and small focused pull requests are all welcome.

## Before you start

- For anything bigger than a small fix, open an issue first so we can agree on the approach.
- Never include `client_secret.json`, anything from `~/.ytpub/tokens`, upload receipts or real channel IDs in issues, commits or logs.

## Development setup

    dotnet build
    dotnet pack -c Release -o packages
    dotnet tool update --global ytpub --version <version> --add-source "$PWD/packages"
    bash smoke.sh

`smoke.sh` runs offline with a throwaway `HOME`. It must pass before you open a pull request. If you change what the manifest accepts, add a passing case and a failing case to it.

To test against the real API, use a private test channel and `"privacy": "private"`.

## Guidelines

- Keep the dependencies to the .NET SDK and `Google.Apis.YouTube.v3`.
- Reject unknown manifest keys and invalid values before any API call. `--dry-run` should catch every mistake it can.
- New manifest fields should be optional so older manifests keep working.
- Update `README.md` (the fields table), the example `youtube.json` and `CHANGELOG.md` under **Unreleased**.
- Follow [Semantic Versioning](https://semver.org/): `MAJOR.MINOR.PATCH`. A breaking manifest or CLI change bumps MAJOR, a new backwards-compatible feature bumps MINOR, and a bug fix bumps PATCH.

## Releasing (maintainers)

1. Move the **Unreleased** notes into a new version section in `CHANGELOG.md`.
2. Bump `<Version>` in `ytpub.csproj` and the version in the README's .NET tool install command.
3. Run `dotnet pack -c Release -o packages`, `bash smoke.sh` and `scripts/build-native.sh`.
4. Commit and push, then tag and push the tag: `git tag -a vX.Y.Z -m "vX.Y.Z" && git push origin vX.Y.Z`.
5. The **release** workflow does the rest: it builds and smoke-tests the macOS and Linux binaries, creates the GitHub release, and pushes `Formula/ytpub.rb` to the `dev` branch of [homebrew-tap](https://github.com/repasscloud/homebrew-tap). The tap validates it and promotes it to `main`.

The Homebrew step needs the `HOMEBREW_TAP_DEPLOY_KEY` secret: the private half of a deploy key with write access to `homebrew-tap`.

Native AOT notes: `Google.Apis*` and `Newtonsoft.Json` rely on reflection, so `ytpub.csproj` roots them with `TrimmerRootAssembly`. Don't remove those lines. Without them the binary builds, but every API call fails at runtime. Keep app JSON on the source-generated `AppJson` context in `Json.cs`.

## Licence

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
