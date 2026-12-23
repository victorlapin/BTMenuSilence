# BTMenuSilence

A personal quality-of-life mod for HBS BattleTech (Unity + HarmonyX, ModTek). What started
as "silence the main menu" has grown into a small comfort-and-compatibility kit — every
feature is a single toggle in `settings.json`, all on by default.

## Features

**Comfort**
- **Silence main menu** — replaces the main menu music with silence (the patch is not
  applied at all when off).
- **Popup voice-over** — blocks the generic crew voice line that plays on popups without
  an explicit audio event (the one VO path the [Silence] mod does not cover).
- **Character hover glow** — silences the hover highlight on sim-game characters and
  screens (the crew glow Silence's option does not fully cover).
- **Hide banners** — removes the noise from the main menu's corners: the Paradox account
  breadcrumb (top-right) and the bottom-right block — HBS/Paradox logos, social media
  links, external links, Credits and Season Pass buttons.
- **Fast turn delay** — shortens the hardcoded 1.5-second pause between combat turns
  (configurable in seconds; the slow-fill progress bar is hidden with it).
- **No analytics** — disables HBS telemetry and the internet-connectivity probe
  (ported from BetterPerformance).
- **Starmap difficulty filter** (`DifficultyFilterMax`) — the star map's difficulty
  filter dropdown is hardcoded to 10 entries labeled with skull halves, while a
  DCE-scaled map ([DropCostsEnhanced](https://github.com/wmtorode/DropCostsEnhanced),
  diffMode System, maxDifficulty 20) puts a quarter of its systems at difficulty 11–20,
  unreachable by the filter. Setting the max above 10 extends both the entries and the
  selection-handler cap to the DCE scale, relabeling entries with the raw difficulty
  value (the number the DCE rung widgets show; the vanilla label displayed half of it).
  Needs DropCostsEnhanced for the row rendering — without it the mod falls back to the
  vanilla entries. Career mode only: campaign difficulty is clamped to 10 by the game,
  so entries above it would never match. Default 10 = vanilla behavior, patch off.

**Stability**
- **Quit audio guard** — on application quit, stops all Wwise events and suspends the
  sound engine before teardown. Works around the crash-on-exit race where
  `AK::SoundEngine::ClearBanks` frees banks while the native mixer thread is still
  mixing (AkSoundEngine.dll +0x47690).

**Compatibility fixes**
- **Planet tag sync** (`SyncPlanetTagsFromDefs`) — star system tags are serialized into
  the campaign save (the system object rides along the shops/pilots reference graph), so
  `starsystemdef` tag edits never reach an existing career — the save restores its own
  snapshot at every load, and the only way to see the change was starting over. On save
  load every def tag missing from a system is added back. Additive only — runtime-owned
  tags (WarTechIIC control/contract markers) are never touched, and tag removals in defs
  deliberately do not apply (a removed-in-def tag is indistinguishable from a
  runtime-added one).
- **Mapless contract intel** — CustomUnits' intel widget loads map metadata for every
  listed contract and NREs on mapless travel contracts (WarTechIIC hire contracts,
  vanilla milestones). The guard skips the minimap sprite for contracts without a map.
  No-op when CustomUnits is absent (`OptionallyDependsOn`). Works on both retail and
  UCU — the widget crashes wherever such contracts are listed, engine-independent.

> UCU compatibility shims (legacy particle-color silencer, vehicle-lab slot healer,
> lab diagnostics) were removed in v1.8.2 — upstream UCU fixed the underlying
> particle-shader mapping and MechLab widget pooling bugs.

## Settings (`settings.json`)

```jsonc
{
  "SilenceMainMenu": true,          // main menu music → silence
  "SilencePopupVO": true,           // block the generic popup voice line
  "SilenceCharHoverGlow": true,     // silence sim-game character hover glow
  "HideBanners": true,              // hide main menu banner noise
  "SuspendAudioOnQuit": true,       // Wwise teardown race guard on quit
  "FastTurnDelay": true,            // shorten the inter-turn combat pause
  "TurnDelaySeconds": 0.5,          // the new delay (game default: 1.5)
  "DisableAnalytics": true,         // no HBS telemetry / connectivity probe
  "GuardMaplessContractIntel": true,// UCU: no intel minimap for mapless contracts
  "DifficultyFilterMax": 10,        // starmap difficulty filter max (10 = vanilla)
  "SyncPlanetTagsFromDefs": true    // re-sync starsystemdef tags into loaded saves
}
```

## Building

- .NET SDK, `dotnet build -c Release` (net472; targeting packs come from
  `Microsoft.NETFramework.ReferenceAssemblies`, Visual Studio is not required).
- Copy `CHANGEME.Directory.Build.Props` to `Directory.Build.Props` and point it at your
  game/Mods folders — the build deploys the DLL to the mod folder automatically.
- HarmonyX is referenced from `ModTek/lib`.

## Requirements

- [ModTek](https://github.com/BattletechModders/ModTek)
- Everything works on both retail (2018.4) and
  [UCU](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU)
  (Unity 6 and the Unity 7 beta alike).

