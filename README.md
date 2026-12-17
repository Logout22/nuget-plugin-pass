# nuget-plugin-pass

A NuGet cross-platform credential provider that reads feed credentials from
[pass](https://www.passwordstore.org/) (or any other store Git Credential Manager
supports), via [Devlooped.CredentialManager](https://github.com/devlooped/CredentialManager).

No more cleartext `<packageSourceCredentials>` in `NuGet.Config`.

## Install

Requires the .NET 10 runtime, and a .NET SDK 9.0.200+ (NuGet 6.13+) for restores:
those SDKs discover credential providers on `PATH` named `nuget-plugin-*`.

The package is not on nuget.org yet, so build it from source (needs the .NET 10 SDK):

```sh
git clone https://github.com/Logout22/nuget-plugin-pass
cd nuget-plugin-pass
dotnet pack src/PassCredentialProvider -c Release -o artifacts
dotnet tool install --global nuget-plugin-pass --add-source ./artifacts
```

Make sure `~/.dotnet/tools` is on your `PATH`.

## Store a credential

You need an initialized password store (`pass init <gpg-id>`).

```sh
nuget-plugin-pass add https://nuget.pkg.github.com you
# prompts for the token; or pipe it:
echo "$GH_TOKEN" | nuget-plugin-pass add https://nuget.pkg.github.com you
```

Then just `dotnet restore`. Check what a feed resolves to:

```sh
nuget-plugin-pass get https://nuget.pkg.github.com/acme/index.json
```

Credentials land under a `nuget/` subtree of your password store; `pass ls` shows them.

## How feeds map to credentials

For a source like `https://nuget.pkg.github.com/acme/index.json`, these keys are
tried in order, and the first hit wins:

1. `https://nuget.pkg.github.com/acme/index.json`
2. `https://nuget.pkg.github.com/acme`
3. `https://nuget.pkg.github.com`

So one entry per host is usually enough, and you can override per org or feed.
A username in the source URL (`https://you@host/...`) pins that account.

If the server rejects the credential, the provider declines on NuGet's retry rather
than resending it, so you get a clean 401 instead of a loop.

## Configuration

| Variable | Default | Purpose |
|---|---|---|
| `GCM_CREDENTIAL_STORE` | `gpg` on Linux/macOS, GCM default on Windows | Any GCM store: `gpg`, `secretservice`, `keychain`, `wincredman`, `dpapi`, `plaintext`, `cache` |
| `PASSWORD_STORE_DIR` | `~/.password-store` | Standard pass location |
| `NUGET_PASS_NAMESPACE` | `nuget` | Top-level folder / namespace for entries |
| `NUGET_PASS_LOG_PATH` | unset | Append a diagnostic log here (never contains secrets) |

Because the provider sets `GCM_CREDENTIAL_STORE` for its own process when it is
unset, it ignores git's `credential.credentialStore` setting. That is deliberate:
this tool is pass-first.

## GPG passphrase prompts

NuGet runs the provider without a terminal, so a curses pinentry cannot prompt.
Use a graphical pinentry, or make sure gpg-agent has the key cached (for example by
running `pass show` once) before a restore. If the key is neither cached nor
unlockable, the lookup fails within a second or two and NuGet reports a 401. It does
not hang. The reason goes to the log (`NUGET_PASS_LOG_PATH`).

Outside a graphical session (no `DISPLAY`, for example over SSH, in a container or
in CI), GCM's gpg store refuses to run unless `GPG_TTY` is set:

```sh
export GPG_TTY=$(tty)   # in your shell profile
```

Where there is no terminal at all and the key is passphrase-less or already cached,
any value works, for example `GPG_TTY=/dev/null`.

## Legacy plugin folder (SDK < 9.0.200)

Copy the published output to
`~/.nuget/plugins/netcore/PassCredentialProvider/PassCredentialProvider.dll`,
or point `NUGET_NETCORE_PLUGIN_PATHS` at that DLL.

## Build

```sh
dotnet test
dotnet pack src/PassCredentialProvider -c Release -o artifacts
```

CI builds on Linux, macOS and Windows, and runs an end-to-end smoke test against a
throwaway pass store.

## Release

Pushing a tag `vX.Y.Z` runs `.github/workflows/release.yml`. It tests, packs version
`X.Y.Z` and pushes it to nuget.org through
[Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing),
so no API key is stored. One-time setup:

1. On nuget.org, add a trusted publishing policy for repository
   `Logout22/nuget-plugin-pass` and workflow file `release.yml`.
2. In the GitHub repo settings, add an Actions variable `NUGET_USER` with your
   nuget.org username.

```sh
git tag v0.1.0 && git push origin v0.1.0
```

nuget.org versions cannot be deleted, only unlisted.

## License

MIT, see [LICENSE](LICENSE).
