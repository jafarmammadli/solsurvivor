# Seymur's Plan: Worlds & Visuals (Part 2)

**Owner:** Seymur · **Branch:** `seymur/<topic>` (current: `seymur/worlds`) · **Base plan:** [PLAN.md](PLAN.md) · **Teammates:** [huseynplan.md](huseynplan.md) (core/gameplay), [jafarplan.md](jafarplan.md) (UI/content/pitch)

**Goal:** every world looks different, readable and pretty, and runs at 60 fps on a phone.

**Files I own (under `Assets/AstroScout/`):** `Scripts/World/*` (WorldScene, Land, Models, Effects, SolarMap, Travel), `Scripts/Core/Gfx.cs`, `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs`.

**Rules**
- `main` always playable. Press Play once (title → map → travel → world → summary) before every merge.
- Don't commit `SampleScene.unity`. Everything is built in code.
- Need a change in `Game.cs`, `Data.cs`, `Save.cs`, `Mission.cs` (Huseyn) or `UI/*` (Jafar)? Ask them, don't edit.
- Merge small and often (every 1–3 h). `git pull --rebase origin main` before starting each task.
- **Wait for Jafar's Step 0 port** (newer prototype copied over `Assets/AstroScout/**`, 18 files differ) before editing any code. It touches `World/*` too, so editing earlier means merge conflicts.

---

## 1. Current state (what the code does today)

| File | What it does | Problems / opportunities |
| --- | --- | --- |
| `World/WorldScene.cs` | Builds terrain, base, POIs, rocks, effects, sky per world. Rebuilt from scratch on every `EnterWorld` (`Game.cs:155`). | Textures, materials and meshes it creates are never destroyed, so **memory grows on every replay / world switch**. 90–210 rocks are separate GameObjects (many draw calls). |
| `World/Land.cs` | 280 m × 280 m height grid (128×128), flat-shaded mesh, CPU-painted 512² texture. | Mesh is non-indexed (~98k verts, UInt32). Texture painting calls Fbm + Height + Normal for 262k pixels, so there is a **load hitch** every time a world opens. |
| `World/Models.cs` | All props: lander, dome, pad, vest rack, beacon, 17 POI models. | Beacon is lit and fogged, so it is **hard to see at distance**, especially in Titan fog (15–170 m). |
| `World/Effects.cs` | Planet textures, dust devils, Europa plumes, Titan rain, footprints, storm streaks. | One GameObject per particle (220 drops, 2×48 puffs, 60 streaks, 260 prints) moved from C# every frame. `Footprints.Add` uses `Array.IndexOf` (O(n)). |
| `World/SolarMap.cs` | Interactive map, pick + zoom + labels, cyan marker on landable worlds. | **No locked/unlocked state** (no unlock API in `Save.cs`). Labels can overlap. |
| `World/Travel.cs` | 7.5 s rocket trip, skippable, fade. | Always Earth → plain sphere. For Europa/Titan the parent planet (Jupiter/Saturn) never appears. |
| `Core/Gfx.cs` | Noise, MeshKit, material + texture helpers. | No caching / cleanup of generated assets. |
| `Shaders/*` | Sky (gradient + sun glow), Unlit, Hologram. | Sky has no haze band; Titan "haze" is only linear fog. |
| `Editor/AssetSetup.cs` | Makes material assets so builds include the shaders; keeps linear fog. | Fine. Re-check after any new shader. |

> This table was written against the current repo. Re-check it after Jafar's port lands: the newer code already adds map unlock hints (`Data.UnlockNeed`, `Data.Previous`) and may change `SolarMap.cs` and others.

Per-world look is driven by `WorldDef` fields in `Data.cs:17-37` (Huseyn's file): sky colors, sun, trilight ambient, fog (Mars/Titan only), ground colors. The camera has post-processing on (`Game.cs:88`) but no Volume is set up.

---

## 2. Phase 0: Setup & baseline (first hour)

- [ ] Pull `main` after Jafar's Step 0 port is merged (target +1 h). Until then: read code, plan, take "before" screenshots only.
- [ ] Open in Unity 6000.3.22f1, press Play, visit all 4 worlds (DevHooks for shortcuts). Write down every Console error/warning.
- [ ] Record a baseline per world: fps, batches / SetPass calls (Stats window), world load time, memory after 5 world switches (Profiler / Memory Profiler).
- [ ] Test with both `Assets/Settings/PC_RPAsset` and `Mobile_RPAsset`, plus Device Simulator (a mid Android phone).
- [ ] Take "before" screenshots of all 4 worlds, the map and the travel scene (for comparison and for the pitch).

## 3. Phase 1: Stability & performance (must-have, before +12 h)

- [ ] **Free memory on world unload.** Track every Texture2D / Material / Mesh a `WorldScene` creates and destroy them in `OnDestroy`. Cache shared meshes (quad, rock meshes, sphere) in `Gfx`/`MeshKit` instead of rebuilding.
- [ ] **Faster world load.** Cache the painted terrain texture per world id (build once per session). Use 256² on mobile if it still looks good. Consider an indexed mesh to halve vertex count.
- [ ] **Batch rocks.** Combine rocks into a few meshes per material (`Mesh.CombineMeshes`) or draw them with `Graphics.RenderMeshInstanced`. Keep the `blockers` list exactly as it is (collision depends on it).
- [ ] **Cheaper effects.** Move rain, plumes and storm streaks to `ParticleSystem` (or one dynamic mesh each). Store the footprint index instead of `Array.IndexOf`.
- [ ] **Mobile URP tuning** (`Mobile_RPAsset`): shadow distance ~60 m, 1–2 cascades, soft shadows off on low tier, render scale ~0.85, HDR off unless bloom is used.
- [ ] Check that linear fog still works in a real build (`AssetSetup.KeepLinearFog`).
- [ ] **Targets:** 60 fps on a mid Android phone, world load < 1.5 s, no memory growth after 10 replays.
- [ ] **Coordinate with Huseyn's perf pass (his §10).** He profiles `Astronaut`/`Robot`/`CameraRig`; I own rendering, URP and `Land`. `CameraRig.Apply(land)` calls a terrain height query every frame, so keep `Land.Height` cheap (grid lookup + bilinear, no noise calls). Share Profiler captures so we don't optimise the same thing twice.

## 4. Phase 2: Each world its own identity (core visual goal)

**Moon (south pole)**
- [ ] Lean into the low sun (9°): long, dark shadows; strong contrast between lit and shadowed slopes.
- [ ] Permanently shadowed crater truly dark, with a faint cold blue tint so it reads as "special".
- [ ] Brighter crater rims, sharper fresh-crater rays, subtle regolith sparkle.
- [ ] Earth bigger and with a soft blue glow; it is the hero of the Moon sky.
- [ ] **Solar storm visual scaled by the real flare class** (NASA DONKI, Jafar §5b / Huseyn `SpaceWeather.cs`): C = faint sky tint, M = stronger tint + streaks, X = harsh white-violet flash, heavy streaks, sun glow pulses. Read the strength from Mission/SpaceWeather; same visuals in offline fallback mode. This is our "live NASA data" pitch moment, so it has to look good.

**Mars (Jezero crater)**
- [ ] Butterscotch daytime sky with a **blue glow around the Sun** (real Mars sunset effect).
- [ ] Delta layers clearly banded; dune ripples visible in the texture.
- [ ] Horizon dust haze; dust devils more opaque near the ground, fading upward.
- [ ] Dust storm visual (fog closes in, sky tints, streaks) synced with the Mission hazard. Huseyn is adding a warning phase + movement drag on `mission.dustActive` (his §3): visuals start subtly in the warning phase (≥5 s) and peak when drag starts, then a 2–3 s "all clear" fade (matches his hazard rules).

**Europa**
- [ ] Bright, slightly blue ice with a little specular; reddish-brown lineae ridges and chaos terrain.
- [ ] Huge banded Jupiter dominating the sky, Io visible. Subtle radiation shimmer/tint when the dose rises.
- [ ] Plumes glow and get taller while erupting; ice crystals on the ground near vents.

**Titan**
- [ ] Thick orange haze: haze band in the sky shader + fog tuned so the world feels close and moody (but POIs still readable).
- [ ] Saturn faintly visible through the haze.
- [ ] Methane sea: dark, glossy, slow ripples, soft shoreline.
- [ ] While raining: ground darkens (wet), slow drops (1.6 m/s, already real).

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

- [ ] **Team decision needed:** Jafar's port adds world unlock gating (`Data.UnlockNeed`, `Data.Previous`, map hint), but Huseyn recommends keeping all worlds unlocked for judges. Settle this in chat first. If gating stays, use the port's API (no new `Save.IsUnlocked` needed); if not, only build the completed state.
- [ ] Locked / unlocked / completed states.
  - Locked: desaturated planet, grey marker, lock icon (icon from Jafar). Must not clash with the port's unlock hint text.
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
| Huseyn | New `WorldDef` fields if needed (haze color, bloom). Readable hazard state (phase + `dustActive`, solar storm phase) so visuals can react. Flare strength (C/M/X → 0..1) exposed from `SpaceWeather`/`Mission`. Optional photo-mode hook in DevHooks. Profiler captures from his perf pass. |
| Jafar | Ping when Step 0 port is merged. Off-screen POI hint in the HUD. Lock icon for the map (if gating stays). Final list of shots for the video. |
| Both | Decide: world unlock gating on or off for the demo. |

## 11. Timeline (matches PLAN.md)

| When | My milestone |
| --- | --- |
| Start | Phase 0 baseline + "before" screenshots. |
| +4 h | First merge: memory cleanup on world unload + beacons visible through fog. |
| +12 h | Phases 1–3 done: 60 fps on phone, 4 distinct worlds, readable POIs. |
| +24 h | Phases 4–6 done (map states, travel, shaders). Start capturing shots. |
| Final −6 h | Feature freeze. Only bug fixes. Test PC + Android build. |

## 12. Definition of done (Part 2)

- [ ] 4 worlds that look clearly different at first glance (terrain, colors, sky, light).
- [ ] Every undiscovered POI visible from 50 m+ on every world.
- [ ] 60 fps on a mid Android phone; world load < 1.5 s; no memory growth on replay.
- [ ] Map shows locked / unlocked / completed worlds.
- [ ] Travel shows the destination system and is skippable.
- [ ] No Console errors from my files. Screenshots and clips delivered to Jafar.
