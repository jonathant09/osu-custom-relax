# osu-custom-relax

A custom osu!lazer ruleset: osu! standard with the Relax mod replaced by `OsuModCustomRelax`. See README.md for what
the settings do, and how to build, install and release.

- Build and install locally (lazer closed): `dotnet build -c Release -p:Install=true`. CI and machines without lazer
  build against NuGet (`-p:UseNuGet=true`, version in `OsuVersion` in the .csproj).
- Releases: push a `v*` tag; `.github/workflows/release.yml` builds and publishes the DLL with an attestation.
- Don't change `ShortName` (`osu-custom-relax`) or the namespace/assembly name: lazer stores scores and settings
  against them, and changing them needs a migration of lazer's `client.realm`.
- Only append to the `RelaxTiming` enum: saved mod settings may store its values as numbers.

## Attribution

When the commit author, PR author or acting GitHub account is jonathant09 or an agent which acts for jonathant09:

- Don't add a "Co-Authored-By:" trailer naming any AI agent.
- Don't add "Generated with …" or similar agent attribution to commits, PRs or comments.

For anyone else, follow their own settings and leave attribution as it is.
