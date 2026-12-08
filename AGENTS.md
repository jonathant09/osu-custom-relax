# osu-custom-relax

A custom osu!lazer ruleset: osu! standard with the Relax mod replaced by `OsuModCustomRelax`. See README.md for what
the settings do, and how to build, install and release.

- Build and install locally (lazer closed): `dotnet build -c Release -p:Install=true`. It always builds against the
  osu! packages on NuGet, so a local build is the same DLL as a release.
- Releases: push a `v*` tag; `.github/workflows/release.yml` builds, checks and publishes the DLL with an attestation.
- One DLL works in every lazer from `MinLazerVersion` (2024.312.0, the first on .NET 8) to the newest, release and
  tachyon. Keep it that way:
  - Keep `net8.0`, and `OsuVersion` = `MinLazerVersion`: build against the oldest supported lazer, so it only uses what
    that already had. Raise both only to use something newer, and say so in the README.
  - Keep `AnyLazerVersion.targets`: it sets the DLL's osu! reference versions to 0.0.0.0. Without it, lazer's
    resolver hands an older lazer's `osu.Game` to a ruleset built for a newer one, and nothing loads.
  - Something that is internal or missing in some versions: look it up at runtime, like `OsuModMagnetised` in
    `OsuModCustomRelax`, instead of referencing it.
  - Check changes with `tools/CompatCheck` (README, "Checking a lazer version"); CI runs it over a range of versions on
    every push and weekly. Its `latest` job failing means a new lazer broke something.
- Don't change `ShortName` (`osu-custom-relax`) or the namespace/assembly name: lazer stores scores and settings
  against them, and changing them needs a migration of lazer's `client.realm`.
- Only append to the `RelaxTiming` enum: saved mod settings may store its values as numbers.

## Attribution

When the commit author, PR author or acting GitHub account is jonathant09 or an agent which acts for jonathant09:

- Don't add a "Co-Authored-By:" trailer naming any AI agent.
- Don't add "Generated with …" or similar agent attribution to commits, PRs or comments.

For anyone else, follow their own settings and leave attribution as it is.
