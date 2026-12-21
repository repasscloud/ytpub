# Security policy

## Supported versions

Only the latest release receives fixes.

## Reporting a vulnerability

Please report it privately to the maintainer rather than in a public issue. If the repository is hosted on GitHub, use **Security → Report a vulnerability**. Include the steps to reproduce it and the ytpub version, and leave out any credentials.

## Handling credentials

- `~/.ytpub/client_secret.json` identifies your OAuth client. `~/.ytpub/tokens/` holds refresh tokens in **plain text** that can manage your channel.
- On Windows the folder is `%USERPROFILE%\.ytpub`.
- Keep that folder private (`chmod 700` on macOS/Linux, or `icacls` on Windows as shown in the README), and keep it out of git, shared backups and sync folders.
- If a token or client secret leaks, revoke ytpub's access in your Google account and rotate the OAuth client secret in Google Cloud Console.
