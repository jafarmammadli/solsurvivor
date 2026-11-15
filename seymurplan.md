# Seymur's Plan: Worlds & Visuals (Part 2)

**Owner:** Seymur · **Branch:** `seymur/<topic>` (all merged; start any fix on a fresh branch off `main`) · **Base plan:** [PLAN.md](PLAN.md) · **Teammates:** [huseynplan.md](huseynplan.md) (core/gameplay), [jafarplan.md](jafarplan.md) (UI/content/pitch)

**Goal:** every world looks different, readable and pretty, and runs at 60 fps on a phone.

**Files I own (under `Assets/AstroScout/`):** `Scripts/World/*` (WorldScene, Land, Models, Effects, SolarMap, Travel), `Scripts/Core/Gfx.cs`, `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs`. Since 14 Nov also: the **look lines** of `WorldDef` in `Data.cs` (sky, sun, ambient, fog, haze, ground colours), `/Assets/Settings/*`, `/ProjectSettings/*` and the **Windows build**.

**Rules**
- `main` always playable. Press Play once (title → map → travel → world → summary) before every merge.
- Don't commit `SampleScene.unity`. Everything is built in code.
- Need a change in `Game.cs`, `Save.cs`, `Mission.cs`, the gameplay lines of `Data.cs` (Huseyn) or `UI/*` (Jafar)? Ask them, don't edit.
- Merge small and often (every 1–3 h). New task = fresh branch off an up-to-date `main` (`git checkout main && git pull --ff-only origin main`).
- **Never rebase or force-push a branch that is already pushed.** To update it, `git merge origin/main` into it (team rule from Jafar, 2026-11-14).
- ~~Wait for Jafar's Step 0 port~~ Done: the port is merged into `main`.

---

## 0. Final hours (rewritten 15 Nov by Jafar after reviewing `main` — do this list, the phases below are reference)

Judges will not play: they see a video, slides and a live demo run from the Editor on a laptop. What the camera sees in the clips matters most. Feature freeze is 6 hours before the deadline.

Done and in `main` (nothing of yours is waiting for a merge): real Moon and Mars skies, NASA star map on the airless worlds, storm visual scaled by the real flare, Mars dust storm, Europa and Titan looks, Titan haze and rain, the Artemis I launch, map guidance and step-back, hand-written quiz, faster world load, Mobile URP tuning, pole fix, Bip facing the camera, first Windows build (pink materials fixed with `Lit.mat`), beacon line-of-sight check.

- [ ] **Capture for Jafar, now.** This blocks the video and the slides. 1080p screenshots + a 5–10 s clip of each: title orbit, map and the Artemis launch, landing on the Moon, a Moon jump plus a scan with the new discovery burst, one card flying in (the Moon pit or ice card), the Moon storm from warning to shelter, Mars dust devil and dust storm, Europa plume + Jupiter, Titan rain + sea + Saturn, a three-star report. Tools: `tp`, `cam`, `shot`, `timescale`, `storm`, `hud off|on` (camera keeps following), `photo on|off` + `fly x y z yaw pitch` (free camera, mission frozen).
- [ ] **The storm clip must be honest.** Record it with the HUD on (not in photo mode, which hides the banner and freezes the storm) and with the real flare: plain `storm`, or `flare X9.0` for the strong look (that is the real built-in event of 3 Oct 2024). Do not use any other `flare` class in a clip: the HUD prints it as "Real flare … (NASA DONKI)".
- [ ] **Rebuild Windows from today's `main`** (it now has the UI restyle, the juice pass and your launch) and look at it, not only the log: Mars and Titan fog, Europa and Titan sky, the star map shows (it loads from `Resources/Sky`), the title says SOLSURVIVOR, the real flare loads. This build is the backup for the live demo.
- [ ] **Credit lines for Jafar:** the exact source of `starmap_2020.jpg` and the Artemis I material the launch is modelled on, one line each, for "Space agency data used" in the form and `README.md`.
- [ ] **Tell Jafar how long the launch runs** and confirm Skip works at every point of it; the live demo is 2 minutes in total.
- [ ] **Rebuild Windows once after the feature freeze.**

**Cut, do not do:** effects to `ParticleSystem`, indexed terrain mesh, post-processing Volume, radiation shimmer on Europa, more map polish, parent planets in travel, phone fps and memory targets.

Note on shared files: `seymur/playtest-fixes` edited `Screens.cs`, `Loc.cs` (Jafar's) and `Game.cs` (Huseyn's). It is merged and fine, but from here ask the owner instead; a late conflict costs more than the wait.

Before every merge: menu `Astro Scout > Self Check` passes, one full loop, zero Console errors.

---

## 1. Current state (what the code does today)

| File | What it does | Problems / opportunities |
| --- | --- | --- |
| `World/WorldScene.cs` | Builds terrain, base, POIs, rocks, effects, sky per world. Built once per world and kept (`Game.cs` world dictionary); `ResetRun()` resets it on replay. | ~~Memory growth on replay~~ and ~~rock draw calls~~ fixed by Jafar's port (worlds cached, rocks static-batched). First visit to each world still has a load hitch. |
| `World/Land.cs` | 280 m × 280 m height grid (128×128), flat-shaded mesh, CPU-painted 512² texture. | Mesh is non-indexed (~98k verts, UInt32). Texture painting calls Fbm + Height + Normal for 262k pixels, so there is a **load hitch** every time a world opens. |
| `World/Models.cs` | All props: lander, dome, pad, vest rack, beacon, 17 POI models. | Beacon is lit and fogged, so it is **hard to see at distance**, especially in Titan fog (15–170 m). |
| `World/Effects.cs` | Planet textures, dust devils, Europa plumes, Titan rain, footprints, storm streaks. | One GameObject per particle (220 drops, 2×48 puffs, 60 streaks, 260 prints) moved from C# every frame. ~~`Footprints.Add` uses `Array.IndexOf`~~ (fixed by the port). |
| `World/SolarMap.cs` | Interactive map, pick + zoom + labels, cyan marker on landable worlds. | **No locked/unlocked state** (no unlock API in `Save.cs`). Labels can overlap. |
| `World/Travel.cs` | 7.5 s rocket trip, skippable, fade. | Always Earth → plain sphere. For Europa/Titan the parent planet (Jupiter/Saturn) never appears. |
| `Core/Gfx.cs` | Noise, MeshKit, material + texture helpers. | No caching / cleanup of generated assets. |
| `Shaders/*` | Sky (gradient + sun glow), Unlit, Hologram. | Sky has no haze band; Titan "haze" is only linear fog. |
| `Editor/AssetSetup.cs` | Makes material assets so builds include the shaders; keeps linear fog. | Fine. Re-check after any new shader. |

> Re-checked after Jafar's port (now in `main`): crossed-out items below were fixed by the port.

Per-world look is driven by `WorldDef` fields in `Data.cs:17-37` (Huseyn's file): sky colors, sun, trilight ambient, fog (Mars/Titan only), ground colors. The camera has post-processing on (`Game.cs:88`) but no Volume is set up.

---

## 2. Phase 0: Setup & baseline (first hour)

- [x] Pull `main` after Jafar's Step 0 port is merged.
- [ ] Open in Unity 6000.3.22f1, press Play, visit all 4 worlds (DevHooks for shortcuts). Write down every Console error/warning.
- [ ] Record a baseline per world: fps, batches / SetPass calls (Stats window), world load time, memory after 5 world switches (Profiler / Memory Profiler).
- [ ] Test with both `Assets/Settings/PC_RPAsset` and `Mobile_RPAsset`, plus Device Simulator (a mid Android phone).
- [ ] Take "before" screenshots of all 4 worlds, the map and the travel scene (for comparison and for the pitch).

## 3. Phase 1: Stability & performance (must-have, before +12 h)

- [x] ~~**Free memory on world unload.**~~ Done by Jafar's port: worlds are built once and reused. Only verify in the Profiler that memory stays flat after 5+ world switches.
- [x] **Faster world load.** Now (PC, parallel paint): Moon 175 ms, Mars 85, Europa 146, Titan 83 (was 819/435/1006/406). Baseline batches PC/Mobile: Moon 396/176, Mars 305/170, Europa 254/161, Titan 417/177. Old notes: Measured: Moon 1042 ms total, 929 ms of it terrain paint (under the 1.5 s target). Done: painter colors as constants, crater-mask early-out, load time logged. Worlds are already built once per session (port). Use 256² on mobile if it still looks good. Consider an indexed mesh to halve vertex count.
- [x] ~~**Batch rocks.**~~ Done by the port (`StaticBatchingUtility.Combine`).
- [ ] **Cheaper effects.** Move rain, plumes and storm streaks to `ParticleSystem` (or one dynamic mesh each). (Footprint index already fixed by the port.)
- [x] **Mobile URP tuning** (shadow 60 m, 1 cascade, scale 0.85; HDR kept because the Global Volume uses Bloom 0.25) (`Mobile_RPAsset`): shadow distance ~60 m, 1–2 cascades, soft shadows off on low tier, render scale ~0.85, HDR off unless bloom is used.
- [ ] Check that linear fog still works in a real build (`AssetSetup.KeepLinearFog`). GraphicsSettings keep linear fog (custom stripping, KeepLinear 1); a Windows dev build succeeds and runs with a clean log. Still to do: look at Titan in the build.
- [ ] **Targets:** 60 fps on a mid Android phone, world load < 1.5 s, no memory growth after 10 replays. Memory flat after 10 rounds of all 4 worlds (409 MB, gfx 316 MB, same texture/material/object counts). Load < 200 ms on PC. Phone fps not measured yet.
- [ ] **Coordinate with Huseyn's perf pass (his §10).** He profiles `Astronaut`/`Robot`/`CameraRig`; I own rendering, URP and `Land`. `CameraRig.Apply(land)` calls a terrain height query every frame, so keep `Land.Height` cheap (grid lookup + bilinear, no noise calls). Share Profiler captures so we don't optimise the same thing twice.

## 4. Phase 2: Each world its own identity (core visual goal)

**Moon (south pole)**
- [ ] Lean into the low sun (9°): long, dark shadows; strong contrast between lit and shadowed slopes.
- [x] Permanently shadowed crater truly dark, with a faint cold blue tint so it reads as "special". (Verified in Play; still to do: its far inner wall is sunlit from ground level.)
- [x] Brighter crater rims, sharper fresh-crater rays. (Regolith sparkle skipped: terrain texture too coarse to read as sparkle.)
- [x] Earth bigger and with a soft blue glow; it is the hero of the Moon sky.
- [x] **Solar storm visual scaled by the real flare class** (done on `seymur/solar-storm`: reads `SpaceWeather.Strength` every frame; violet tint creeps in during the warning, 2.5 s fade after; verified C/M/X by setting Strength by hand) (NASA DONKI, Jafar §5b / Huseyn `SpaceWeather.cs`): C = faint sky tint, M = stronger tint + streaks, X = harsh white-violet flash, heavy streaks, sun glow pulses. Hazard state is already public (`Game.I.mission.hazardPhase` / `stormActive`); strength waits on Huseyn's `SpaceWeather.cs`. same visuals in offline fallback mode. This is our "live NASA data" pitch moment, so it has to look good.

**Mars (Jezero crater)**
- [ ] Butterscotch daytime sky with a **blue glow around the Sun** (real Mars sunset effect).
- [ ] Delta layers clearly banded; dune ripples visible in the texture.
- [ ] Horizon dust haze; dust devils more opaque near the ground, fading upward.
- [x] Dust storm visual (fog closes in, sky tints, streaks) synced with the Mission hazard. (Done on `seymur/dust-storm`: wind-blown streaks + sky tint creep in during the warning, 2.5 s fade; player and beacons verified readable at peak.) Huseyn is adding a warning phase + movement drag on `mission.dustActive` (his §3): visuals start subtly in the warning phase (≥5 s) and peak when drag starts, then a 2–3 s "all clear" fade (matches his hazard rules).

**Europa**
- [x] Bright, slightly blue ice with a little specular; reddish-brown lineae ridges and chaos terrain. (Ice reflections now use the world's own sky cubemap.)
- [x] Huge banded Jupiter dominating the sky (real 12°, in the spawn view), Io visible (own texture). ~~Radiation shimmer~~ not done. Subtle radiation shimmer/tint when the dose rises.
- [x] Plumes glow and get taller while erupting; ice crystals on the ground near vents.

**Titan**
- [ ] (no longer waiting: set Titan `hazeColor = #e8a866, haze = 0.6` in Data.cs yourself, see §0) Thick orange haze: haze band in the sky shader + fog tuned so the world feels close and moody (but POIs still readable).
- [x] Saturn faintly visible through the haze (with rings).
- [x] Methane sea: dark, glossy, slow ripples, soft shoreline. (Was reflecting Unity's default blue sky: fixed with a per-world sky reflection cubemap.)
- [x] While raining: ground darkens (wet), slow drops (1.6 m/s, already real).

**All worlds**
- [ ] Optional: per-world post-processing Volume made in code (color grading, light bloom on beacons/sun, vignette). Only if Phase 1 targets still hold; off on low-end.
- [ ] Need a new `WorldDef` field (haze color, bloom amount, etc.)? Ask Huseyn to add it to `Data.cs`.

## 5. Phase 3: Discovery readability

- [ ] Beacon beam unlit and **not affected by fog**, so it can be seen from 50 m+ on every world (Titan included).
- [ ] Beam pulses; gem bobs (exists). Found POIs: small green gem, beam off (exists, verify).
- [ ] Scan feedback: ring/sweep at the POI while scanning, small burst when found.
- [ ] Verify no rock or ridge hides a POI from the base direction.
- [ ] Agree with Jafar on what the UI reads for an off-screen hint (`Poi.pos`, `Poi.found`, `WorldScene.NearestUnfound`).

## 6. Phase 4: Solar system map polish

- [x] **Decided** (`e1dee4a`): all worlds unlocked for the hackathon (`Data.UnlockAll = true`); gating stays one flag away.
- [ ] Unlocked / completed states only (no locked visuals needed while `UnlockAll` is on).
  - Unlocked: cyan pulsing marker (exists).
  - Completed: marker shows the star count.
- [ ] Selection feel: small scale bump + brighter orbit line on the selected body; smooth zoom (exists).
- [ ] Labels never overlap at the default zoom; test tap targets on a real phone screen.

## 7. Phase 5: Rocket travel

- [ ] Show the destination system on arrival: Jupiter behind Europa, Saturn + rings behind Titan, Earth shrinking behind the rocket.
- [ ] Launch: smoke puffs, short camera shake, flame flicker. Arrival: dive toward the surface, fade in the world's sky color.
- [ ] Keep it ≤ 7.5 s and skippable (`Travel.Skip`, exists).

## 8. Phase 6: Shaders

- [ ] `AstroSky.shader`: horizon haze band, sunset tint, haze strength parameter for Titan/Mars.
- [ ] `AstroUnlit.shader`: confirm the fog toggle works (needed for no-fog beacons).
- [ ] `AstroHologram.shader`: use for beacons / map markers consistently.
- [ ] Any new shader gets a material in `Resources/AstroMats` via `AssetSetup.cs` so builds include it.

## 9. Phase 7: Capture for the demo (with Jafar)

- [ ] Jafar's video flow: map → landing → scan → card → summary. Plus a Moon shot with the real DONKI flare warning + storm visual.
- [ ] Hero shots: Moon low sun + Earth, Mars dust devil, Europa plume + Jupiter, Titan rain + methane sea, map overview, rocket launch.
- [ ] 1080p screenshots + 5–10 s clip of each. A free "photo mode" camera via DevHooks would help (ask Huseyn, it's his file).
- [ ] Hand over to Jafar for the 30-second video and slides.

---

## 10. Cross-team asks

| Who | What I need |
| --- | --- |
| Huseyn | New `WorldDef` fields if needed (haze color, bloom). ~~Readable hazard state~~ (already public via `Game.I.mission`). Flare strength (C/M/X → 0..1) exposed from `SpaceWeather`/`Mission`. Optional photo-mode hook in DevHooks. Profiler captures from his perf pass. |
| Jafar | Off-screen POI hint in the HUD. Final list of shots for the video. Decide whether `com.unity.pipeline` (my local Unity CLI package) gets committed for everyone. |

## 11. Timeline (matches PLAN.md)

| When | My milestone |
| --- | --- |
| Start | Phase 0 baseline + "before" screenshots. |
| +4 h | ✅ First merge (`seymur/beacons`): beacons visible through fog + pulsing beams. Merged by Jafar. |
| +12 h | Phases 1–3 done: 60 fps on phone, 4 distinct worlds, readable POIs. |
| +24 h | Phases 4–6 done (map states, travel, shaders). Start capturing shots. |
| Final −6 h | Feature freeze. Only bug fixes. Test PC + Android build. |

## 12. Definition of done (Part 2)

- [ ] 4 worlds that look clearly different at first glance (terrain, colors, sky, light).
- [ ] Every undiscovered POI visible from 50 m+ on every world.
- [ ] 60 fps on a mid Android phone; world load < 1.5 s; no memory growth on replay.
- [ ] Map shows unlocked / completed worlds (locked state not needed while `UnlockAll` is on).
- [ ] Travel shows the destination system and is skippable.
- [ ] No Console errors from my files. Screenshots and clips delivered to Jafar.

## Cross-owner change from Jafar (15 Nov, `jafar/scan-to-survive`)
- `World/Models.cs`: habitats are walk-in now (`Models.Hab`: `MoonHab`, `DuneAlpha`, `DomeHab` replaces `Dome`). Hollow walls, floor, furniture, a sliding airlock door and a `roof` group that hides while you are inside. Fixed: Dune Alpha vaults stuck out past the walls, the HLS steel blew out to white, the Moon berm sphere left dark shards, the Dragonfly power unit was a black blob.
- `World/WorldScene.cs`: `PlaceHab`, wall segments in `Collide`, `Indoors(p)`, `TickHab` (roof + door). `InBase` also counts `Indoors`.

## Polish pass by Jafar (15 Nov, `jafar/scan-to-survive`): what is done and what is left for you
Done and verified in the Editor (self check passes, all 4 worlds load, bot loop on the Moon and Mars, 0 Console errors):
- Mission report: the lesson box no longer clips (`UI/Screens.cs`).
- Short buttons keep their label on one line (`BtnLayout.Apply` in `UI/UIKit.cs`); fixes "Real Sun: on" on the title and pause screens.
- Key hints fade out 20 s into a mission once the tutorial is seen (`UI/HUD.cs`).
- **Cross-owner, your file:** `Models.FloorLight` takes an intensity; the Moon habitat lamp is 7 (was 2.2) because the room was near black.

Second pass (Jafar, same day): the "left" list is closed, nothing here waits for you.
- Done: suit-tool button is smaller (380x72, `UI/HUD.cs`); map hint is one short line (`Loc.cs`); Bip no longer says "run to the base" when the storm warning starts while you are already sheltered (`Mission.cs`, Huseyn's file).
- Checked, no change needed: Mars, Europa and Titan habitat interiors read fine; the journal is fine from the title and the map (the HUD showing through was only the dev command opening it over a world).
- Left as they are: the zigzag crater rims in wide Moon shots are the low-poly terrain itself, not a shadow setting (the terrain mesh rewrite is on the Cut list); the quiz panel keeps its size so nothing jumps when the answer text appears.
- Verified: bot full loop on all 4 worlds, 0 Console errors.
- Still open, needs a person: listen to the audio once; the 15-minute touch check in the Device Simulator.

## Cross-owner change from Jafar (15 Nov, habitat shelter and hardware tags), your file `World/WorldScene.cs`
- `Sheltered` is now `Indoors || InPit`: only walls and rock block radiation, the pad just refills. New `HabDoor` and `HabInside` points; `NearestShelter` returns the door.
- The airlock door opens from 3.5 m outside but only 2 m inside, so it shuts behind the player, with a seal sound.
- `Prop`, `OnPad` and `PlaceHab` take an optional `hw_*` key and fill a `landmarks` list; the HUD tags the real hardware and Bip says one line near it.
