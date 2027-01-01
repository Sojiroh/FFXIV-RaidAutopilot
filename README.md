<p align="center">
  <img src="RaidAutopilot/Images/Icon.png" width="180" alt="Raid Autopilot icon" />
</p>

<h1 align="center">Raid Autopilot</h1>

<p align="center">
  <a href="https://github.com/Sojiroh/FFXIV-RaidAutopilot/releases/latest"><img alt="Release" src="https://img.shields.io/github/v/release/Sojiroh/FFXIV-RaidAutopilot?style=flat-square&color=blue"></a>
  <a href="https://github.com/Sojiroh/FFXIV-RaidAutopilot/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/Sojiroh/FFXIV-RaidAutopilot/total?style=flat-square&color=blue&cacheSeconds=300"></a>
  <a href="https://github.com/Sojiroh/FFXIV-RaidAutopilot/actions/workflows/release.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/Sojiroh/FFXIV-RaidAutopilot/release.yml?style=flat-square"></a>
  <a href="LICENSE.md"><img alt="License" src="https://img.shields.io/badge/license-AGPL--3.0--or--later-blue?style=flat-square"></a>
</p>

<p align="center">
  <em>Normal raids, queued and cleared for you. Built on Dalamud.</em>
</p>

---

## What it does

Queues for normal raids through the Duty Finder and plays them as DPS, healer or tank. Press **Start** and it registers, accepts the pop, waits for the pull, fights, deals with the loot, leaves and queues again until its goals are met.

> The other seven players are real people. Watch the first runs on each job, and stop the run if the character is not pulling its weight. Healer and DPS runs have been played in the game; tank has not yet.

## Goals

Tick any of these on the Run page; they run in this order:

1. **Daily Normal Raids roulette**, until the daily bonus is claimed.
2. **Weekly clear**: each fight of the newest tier once a week.
3. **Tomestones** up to the weekly cap, from the roulette or a duty you choose.
4. **Duties of your choice**: up to five registered together, as in the Duty Finder, a set number of times or until you stop it.

## Features

- **Every role**: DPS attack once the party has pulled. Healers heal and raise party members. Tanks yield to a tank that already has stance, take the boss when nobody does, and pull if nobody has after 30 seconds.
- **Two ways to stop**: **Stop** ends the run at once; **Finish, then stop** lets the duty in progress play out first, so nobody gets abandoned. It never leaves a duty that has not been cleared.
- **Deaths**: accepts raises and picks the fight back up after a wipe.
- **Loot**: opens the chest if nobody has, rolls by your rules (Need, Greed, Pass, or leave it for you), or skips the loot and leaves as soon as the fight ends.
- **Party chat**: an optional greeting on entering and goodbye after the fight, with your own text.
- **Rotation of your choice**: Boss Mod's own rotations by default, or Wrath Combo with Boss Mod still moving the character.
- **Pacing**: random pauses before the next queue and before leaving, in ranges you set.
- **Log page**: everything the run did, ready to copy into a bug report.

## Install

In-game: `/xlsettings` → **Experimental** → paste into **Custom Plugin Repositories**:

```
https://sojiroh.github.io/SojirohPlugins/pluginmaster.json
```

Tick **Enabled**, click **+**, then **Save and Close**. Open `/xlplugins` → **All Plugins**, search for **Raid Autopilot**, and install.

Two helper plugins are required:

- [Boss Mod](https://github.com/awgil/ffxiv_bossmod), from the `https://puni.sh/api/repository/veyn` repository, plays the fight: rotation, targeting, movement and mechanics. Fights it has no module for (Alexander) are played without mechanic handling.
- [MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm), from the `https://love.puni.sh/ment.json` repository, walks the character to the party and to the chest.

[Wrath Combo](https://github.com/PunishXIV/WrathCombo) is optional: pick it under Settings, Rotation, to have it play the job instead of Boss Mod's rotations.

## Commands

| Command | Does |
|---|---|
| `/ra` or `/raidautopilot` | Opens the window |
| `/ra start` | Starts a run with the goals ticked on the Run page |
| `/ra stop` | Stops the run |
| `/ra status` | Prints what the run is doing |
| `/ra settings`, `/ra log`, `/ra about` | Open that page |
| `/ra reset` | Puts the window back on screen at its default size |

## Languages

The window is available in English, Deutsch, Français, Español, Português (Brasil), Русский, Türkçe, 日本語, and 中文. The plugin picks a language from your Dalamud and game client settings on first launch; change it any time under Settings, Window, Language. Names that come from the game, such as duties and jobs, always follow the game client. The Log page stays in English so that a copied log reads the same for everyone.

Spotted a wrong or awkward translation? Open a [translation issue](https://github.com/Sojiroh/FFXIV-RaidAutopilot/issues/new?template=translation_report.yml) and tell me what it should say instead.

## Building

```
git clone --recurse-submodules https://github.com/Sojiroh/FFXIV-RaidAutopilot
dotnet build RaidAutopilot.sln -c Release
dotnet test RaidAutopilot.sln -c Release
```

On Linux set `DALAMUD_HOME` to the Dalamud `Hooks/dev` folder first.

## Credits

The window, its components and its look come from another plugin of this series:

```text
Based on Auto PVP Series Grind by XeldarAlz
https://github.com/XeldarAlz/FFXIV-AutoPVPSeriesGrind
```

Everything that queues, fights and loots is Raid Autopilot's own. Raid Autopilot is not affiliated with or endorsed by XeldarAlz; report problems here.

## License

AGPL-3.0-or-later. See [LICENSE.md](LICENSE.md) and [NOTICE](NOTICE).
