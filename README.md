# osu! (Custom Relax) — custom osu!lazer ruleset

osu! standard with the Relax mod swapped for **Custom Relax**: lazer's own Relax mod plus a **Timing** dropdown
(based on the "Perfect timing" setting of [ppy/osu#34350](https://github.com/ppy/osu/pull/34350)) and an
**Earliest tap** setting. It shows up in lazer as **osu! (Custom Relax)**, with the Relax hand and "RX" as its icon.

- [Install (no building needed)](#install-no-building-needed)
- [How to play it](#how-to-play-it)
- [Is this cheating?](#is-this-cheating)
- [Settings](#settings)
- [Building from source](#building-from-source)

## Install (no building needed)

A ruleset is a single DLL file that lazer loads from its `rulesets` folder when it starts. There's nothing to run.

1. Download `osu.Game.Rulesets.CustomRelax.dll` from the
   [latest release](https://github.com/jonathant09/osu-custom-relax/releases/latest).
2. Close osu!lazer.
3. Put the DLL in the `rulesets` folder inside lazer's data folder (create `rulesets` if it isn't there):
   - **Windows:** `%APPDATA%\osu\rulesets` (paste that into File Explorer's address bar)
   - **macOS:** `~/Library/Application Support/osu/rulesets`
   - **Linux:** `~/.local/share/osu/rulesets`

   If you moved lazer's data somewhere else, lazer can open it for you: in **Settings**, search for "folder" and
   click **Open osu! folder**.
4. Start lazer again.

**Or, on Windows, in one go:** with lazer closed, paste this into PowerShell. It does steps 1 and 3 for the
default data folder:

```powershell
New-Item -ItemType Directory -Force "$env:APPDATA\osu\rulesets" | Out-Null; Invoke-WebRequest "https://github.com/jonathant09/osu-custom-relax/releases/latest/download/osu.Game.Rulesets.CustomRelax.dll" -OutFile "$env:APPDATA\osu\rulesets\osu.Game.Rulesets.CustomRelax.dll"
```

**To update,** do the same with the newer release; it replaces the old file. **To uninstall,** delete the DLL from
the `rulesets` folder.

### Is the download safe?

Every release is built by [GitHub Actions](.github/workflows/release.yml) straight from the source in this
repository, not on anyone's computer, and the build log is linked from the release. Each release also lists the DLL's
SHA-256, and carries a signed build attestation. With the [GitHub CLI](https://cli.github.com/) you can check the
file you downloaded came from that build:

```powershell
gh attestation verify osu.Game.Rulesets.CustomRelax.dll --repo jonathant09/osu-custom-relax
```

### Which lazer version?

Any from **2026.916.0** (September 2026) on, release or tachyon: the same DLL works in all of them. Older versions
can't load it, since they run on .NET 8. Every build is checked against a range of lazer versions, from 2026.916.0 to
the newest, and the check runs again every week to catch new lazer versions. A future lazer update could still change
something the ruleset uses; if it stops showing up in the toolbar after an update, check for a newer release.

**Updating from v1.1.0 or older** and it never showed up? Those versions weren't added by lazer if another custom
ruleset (even one you've since deleted) was there first. From v1.2.0 that no longer matters: install it and restart
lazer.

## How to play it

**1. Pick the Custom Relax ruleset.** In the toolbar at the top left of the main menu, click the hand icon with "RX"
under it, **osu! (Custom Relax)**, next to the osu!, taiko, catch and mania icons.

![The osu! (Custom Relax) ruleset in lazer's toolbar](docs/images/1-select-ruleset.png)

**2. Turn on "Show converts" in song select.** Custom Relax has no maps of its own; it plays osu! standard maps
converted to it. With **Show converts** off, song select shows no maps for it.

![The Show converts button in song select, turned on](docs/images/2-show-converts.png)

**3. Select Relax in the mod menu.** Open the mods, select **Relax** under **Automation**, and set it up in the
**Customise** panel: pick a **Timing** mode, and change **Earliest tap**, **Random spread** and **Seed** if you
want to (see [Settings](#settings)).

![The Relax mod selected, with the Timing dropdown open in the Customise panel](docs/images/3-relax-mod.png)

Then pick a map and play.

## Is this cheating?

No. Relax is one of osu!'s own mods, and this is a custom ruleset, a kind of game mode lazer officially supports
loading. Relax is unranked, and scores in custom rulesets never go to the osu! servers: they're saved only on your
computer, separate from your osu! scores. Nothing here touches the online leaderboards, so there's no risk of being
punished for using it.

**Remember to switch back.** Scores only count online when you play the normal **osu!** ruleset (the first circle
icon in the toolbar) without Relax. When you're done with Custom Relax, click **osu!** in the toolbar again.

## Settings

All of them are on the Relax mod, in the mod menu's **Customise** panel.

### Timing

- **Normal:** like lazer's normal Relax. Taps when the cursor is over a circle; sliders are held while the cursor is
  in the follow circle. If the cursor arrives late, it still taps, for a 100 or 50.
- **Perfect:** every circle and slider head is tapped at exactly Earliest tap ms before its start time, wherever the
  cursor is. Sliders are held for their whole length.
- **Random (300 window):** every circle and slider head is tapped at a random time, wherever the cursor is. The
  offset comes from a normal distribution centred on −Earliest tap, drawn again if it falls outside the circle's 300
  hit window, so it follows the map's OD. Sliders are held for their whole length.
  - On very fast streams two circles' 300 windows can overlap, so a tap could come before the previous circle's. A
    push-forward guard keeps every tap at least 1 ms after the previous one. This can't cascade: the carried-over
    lateness shrinks by the circles' spacing each time, so no tap lands later than its own 300 window.
- **300 window only:** like Normal, but only taps while a tap would be a 300. If the cursor arrives later than the
  300 window, there's no tap, so a miss. Harder than Normal, easier than Perfect and Random.

### Earliest tap

0 to 12 ms, default 12 (the lead-in of lazer's own Relax). 0 means exactly on time. It's one setting on the mod, so it
stays where you put it when you switch Timing modes.

- **Normal, 300 window only:** the earliest a circle under the cursor is tapped. If the cursor arrives later, the tap
  comes when it arrives. These modes never tap earlier than this, only on it or later.
- **Perfect:** when every circle is tapped (12 = 12 ms early, as in lazer's Perfect timing; 0 = exactly on time).
- **Random:** the centre of the normal distribution. Taps are still kept inside the real 300 window, so with a wide
  spread more early draws are thrown away and the average ends up closer to 0 than the setting.

### Random spread and Seed (Random only)

- **Random spread:** the standard deviation of the tap offset, as a fraction of the 300 window (0.1 to 1, default
  0.4).
- **Seed:** fixes the random taps, so the same seed gives the same taps. Left empty, a new seed is picked each play and
  saved with the score.

## Building from source

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/jonathant09/osu-custom-relax.git
cd osu-custom-relax
```

This builds the same DLL as a release, against the osu! packages on NuGet, and on Windows copies it into
`%APPDATA%\osu\rulesets`. Close lazer first, since it locks the DLL while running.

```powershell
dotnet build -c Release -p:Install=true
```

On macOS or Linux, pass your `rulesets` folder:

```powershell
dotnet build -c Release -p:Install=true -p:RulesetsDir="$HOME/.local/share/osu/rulesets"
```

Or build without `-p:Install=true` and copy `bin/Release/net10.0/osu.Game.Rulesets.CustomRelax.dll` yourself.

### How it works in every lazer version

- It's built against the newest osu! packages (`OsuVersion` in the `.csproj`), so it hands on every part of osu!,
  tachyon's new results screen included. Older lazer versions never ask for what they don't have, so that doesn't
  matter there; everything it does call exists back to 2026.916.
- It reports the running lazer's ruleset API version as its own, so a lazer update that bumps it doesn't turn the
  ruleset away when nothing it uses changed.
- After compiling, `tools/ClearReferenceVersions.cs` makes the DLL accept any version of lazer's assemblies
  (`AnyLazerVersion.targets` says why). Without that, a ruleset built for a newer lazer doesn't load in an older one.

### Checking a lazer version

`tools/CompatCheck` loads the DLL the way lazer does and compiles every method in it against a given lazer version,
so it finds anything that version doesn't have. Against a version on NuGet, or your installed lazer:

```powershell
dotnet run -c Release --project tools/CompatCheck -p:OsuVersion=2026.1124.0 -- bin/Release/net10.0/osu.Game.Rulesets.CustomRelax.dll
```

```powershell
dotnet run -c Release --project tools/CompatCheck -p:LazerDir="$env:LOCALAPPDATA\osulazer\current" -- bin/Release/net10.0/osu.Game.Rulesets.CustomRelax.dll
```

GitHub Actions runs it against a range of versions on every push and every week.

### Making a release

Push a version tag; GitHub Actions builds the DLL from NuGet and publishes the release with its checksum and
attestation:

```powershell
git tag v1.2.1
git push origin v1.2.1
```

## Files

- `CustomRelaxRuleset.cs`: the ruleset. It hands everything to lazer's osu! ruleset and replaces Relax in the mod
  list. It doesn't inherit osu!'s ruleset: lazer would then add it only if no other custom ruleset was there first.
- `RelaxRulesetIcon.cs`: the ruleset icon, lazer's Relax hand enlarged to the size of the other ruleset icons with
  "RX" under it.
- `Mods/OsuModCustomRelax.cs`: the mod, based on lazer's `OsuModRelax` (MIT licence, ppy Pty Ltd).
- `AnyLazerVersion.targets`, `tools/ClearReferenceVersions.cs`: let the DLL load in any lazer version.
- `tools/CompatCheck`: checks the DLL against a lazer version.
- `.github/workflows/release.yml`: builds and checks every push (and weekly), and publishes a release for every `v*`
  tag.
