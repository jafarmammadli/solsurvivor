# Huseyn's Plan — SolSurvivor (NASA Space Apps)

My part: **Core gameplay & player** — the game loop, physics, Bip the robot, input, save system, and all data.

Files I own: `Assets/AstroScout/Scripts/Core/Game.cs`, `Mission.cs`, `Data.cs`, `Save.cs`, `GameInput.cs`, `DevHooks.cs`, `Scripts/Player/Astronaut.cs`, `Robot.cs`, `CameraRig.cs`

Also mine since 14 Nov: `Core/SpaceWeather.cs`, `Core/SelfCheck.cs`. In `Data.cs` I own the gameplay lines; Seymur owns the look lines (sky, sun, ambient, fog, haze, ground colours).

---

## 0. Final 12 hours (added 14 Nov — this replaces the priority table below)

Under 12 hours are left. Judges will not play: they see a video, slides and a live demo run from the Editor. Do only this list, in order. Feature freeze is 6 hours before the deadline.

- [ ] **Offline test of `SpaceWeather`.** Network off, press Play, `storm` on the Moon. Same storm from saved or built-in data, no Console errors, no stall at startup. Then test online. (Closes §11b.)
- [ ] **Bug bash** the full loop on all 4 worlds with DevHooks. Force both fail endings (dose 100, oxygen 0 three times) and press Try Again: oxygen, power, dose, rescues and found count all reset.
- [ ] **Balance:** one timed run per world. Careful player 3–5 min, reckless player fails in about 90 s, Moon easy until its storm. Change only `o2Drain`, `heater`, `radRate` and hazard timers. Write the final numbers in §2.
- [ ] **Demo support:** new dev command `hud off` / `hud on` (for Seymur's clips). Check `storm` and `flare X5.0` work mid-mission (Jafar uses them in the live demo).
- [ ] **Five bullets for Jafar** (slides and Q&A): how the DONKI fetch works, live vs saved, the fallback chain, how flare class changes the storm, why FLR is not used directly.
- [ ] If time: cross-check gravity, temperature and day length in `WorldDef` and `PlanetInfo` against NASA fact sheets (§9).

Heads-up: `seymur/europa-titan` is about to land in `main` and it edits the look lines of `Data.cs`. Merge `origin/main` into your branch before you touch `Data.cs`, and change only the gameplay numbers.

**Cut, do not do:** §10 performance pass, gamepad test (§8), the "all clear" delay (§3), any unlock API (§7), new mechanics. Touch input is Jafar's 15-minute Device Simulator check; fix `GameInput.cs` only if he reports a bug.

Before every merge: menu `Astro Scout > Self Check` passes, one full loop, zero Console errors. Push the branch and tell Jafar; he merges.

---

## 1. Quick Fixes (do these first — 15 min)

- [x] **Fix compiler warning: `Robot.mood`** (`Robot.cs`)
  - Field declared but never assigned. Wire it: in `Mission.Tick()`, call `bip.SetMood(0/1/2)` based on o2/hazard state. Mood 0 = ok (green), 1 = warning (yellow), 2 = danger (red). This also makes Bip visually react to danger — free feedback for the player.

- [x] **Fix compiler warning: `Mission.saidCold`** (`Mission.cs`)
  - Field declared but never used. `Data.BipRain` dialogue line exists. Wire it: in `Mission.Hazards()`, when cold/rain kicks in on Titan and `!saidCold`, call `bip.Talk()` and set `saidCold = true`. Resets in `Begin()`.

- [x] **Audit `DevHooks.cs` for any editor-only #if guards**
  - Make sure no dev code runs in release builds. All the `DevHooks` file-watchers should be wrapped in `#if UNITY_EDITOR`.

---

## 2. Gameplay Balance — target 3–5 min per mission (`Data.cs`, `Mission.cs`)

Each `WorldDef` in `Data.cs` has: `o2Drain`, `heater` (power drain for heating), `radRate`, `hazard`.

Current world definitions to verify/tune:

| World  | Gravity | o2Drain | heater | radRate | Hazard     |
|--------|---------|---------|--------|---------|------------|
| Moon   | 1.62    | check   | check  | check   | solar storm|
| Mars   | 3.72    | check   | check  | check   | dust storm |
| Europa | 1.31    | check   | check  | check   | radiation  |
| Titan  | 1.35    | check   | check  | check   | cold/rain  |

- [ ] **Test each world** — press Play, launch into each, time the mission. Adjust `o2Drain` so a careful player finishes in 3–5 min. A reckless player (ignoring storms, no vest) should fail in ~90 sec.
- [ ] **Europa**: radiation (`radRate`) should be the primary pressure — push players to use the vest more than on other worlds.
- [ ] **Titan**: `heater` drain should be significant — cold costs power, so players must balance exploration speed vs warmth.
- [ ] **Moon**: solar storm is the main danger — without storm it should feel easy and tutorial-like (it's the first world).
- [ ] **Confirm**: all 6 POIs per world are reachable in time with ~30% o2 to spare on a good run.

---

## 3. Hazard System — warnings and fair outcomes (`Mission.cs`)

`Mission.Hazards(float dt)` manages solar storms, dust storms, cold/rain. `Mission.Tick()` drives warnings via HUD/Bip.

- [ ] **Solar storm (Moon)**: player gets a warning banner before the storm hits. Confirm `hazardPhase` → banner → actual damage flow is at least 5 seconds of warning. Test with `DevHooks`: `storm` command.
- [x] **Dust storm (Mars)** (done: 15 s countdown banner, `a.dusty` movement drag): same — warning banner before visibility drops and movement slows. If movement isn't slowed during dust, add a drag multiplier in `Astronaut.Tick()` when `mission.dustActive`.
- [x] **Cold/Rain (Titan)** (done: power 0 makes oxygen drain 1.4×): `saidCold` Bip dialogue + HUD power drain indicator. When heater can't keep up (power = 0), o2 should drain faster — confirm this cascade is in `Mission.Tick()`.
- [ ] **Radiation (Europa)**: vest toggle (`ToggleVest()`) should visibly reduce `radRate`. Confirm vest slows dose accumulation by ~70%. Bip should nag if near a radiation source without vest on.
- [ ] ~~**All hazards**~~ (cut, final 12 h): after the hazard ends, give the player 2–3 seconds of visual "all clear" before resetting drain rates. Avoids confusing sudden resource swings.

---

## 4. Win / Lose Flow — clarity (`Game.cs`, `Mission.cs`)

- [ ] **Win (return to base)**: `FinishMission()` → `ShowSummary(false)`. Confirm the summary screen shows: discoveries found, stars earned (0–3), time taken, and a "you learned X" highlight. Coordinate with Jafar if summary UI needs new fields.
- [x] **Lose (o2 = 0)** (done: `MaxRescues` = 3, then `OnRescueLimit` → report): `Rescue()` in `Mission.cs` → `FadeRescue()` in `Game.cs` → respawn at base. Confirm that after 3 rescues (check `mission.rescues` count) the game shows a proper fail/game-over state rather than infinite rescues.
- [x] **Radiation death** (`OnDoseFull`, done: report shows `dose_full`): confirm `Game.cs` handles `OnDoseFull` event → `ShowSummary(true)` path → distinct "you got too much radiation" fail message. This is a different lose condition from o2.
- [ ] **Retry button**: on the fail/summary screen, "Try Again" should call `Game.ReplayWorld()`. Confirm it resets `Mission` state fully (o2, power, dose, found count, rescues).

---

## 5. Movement Feel per World (`Astronaut.cs`, `Data.cs`)

`Astronaut.gravity` is set when entering a world from `WorldDef.gravity`.

> **Note from Jafar (after playtesting): done on `huseyn/walk-run`, merged.**
> The walk animation looks bad on some worlds: the character looks like a bunny hopping instead of taking steps. Please:
> - **Fix the walk cycle and make it smoother.** Likely cause: in `Astronaut.Animate()` (around line 246), the low-gravity branch (`gravity < 2.5`, which covers the Moon, Europa and Titan) sets `legA = legB` (both legs move together) with a big `bob` (0.16), so it reads as a two-footed hop. Use alternating legs like the Mars branch (`legB = -legA`), with a softer bob and a longer, floatier stride for low gravity.
> - **Running must be faster.** Raise `RunSpeed` (5.2 now, `WalkSpeed` 3.0) so the difference from walking is obvious. Make the run animation match it: faster leg cycle, bigger arm swing, more forward lean, and leg speed synced to ground speed so the feet don't slide.
> - **Improve the character animations and mesh a little.** Make the transitions between idle, walk, run and jump smoother (blend instead of snapping) and slightly better body proportions and details.

- [ ] **Moon (1.62 m/s²)**: jumps feel floaty and high — good. Confirm jump arc reaches ~4m height. No jetpack, no glide. This is the tutorial world so movement should feel immediately fun.
- [ ] **Mars (3.72 m/s²)**: noticeably heavier than Moon. Jetpack (`canJet = true`) should feel useful here. Confirm `Astronaut.Tick()` uses `hasPower` from mission correctly — no jetpack if power = 0.
- [ ] **Europa (1.31 m/s²)**: slightly lower gravity than Moon. Jetpack on. Combined with low gravity, jetpack should let players cross large gaps — this is a fun design moment.
- [ ] **Titan (1.35 m/s²)**: `titanWings = true`, `canJet = false`. 4 flap limit (`flaps` field). Confirm gliding works — after a jump, holding jump should extend air time noticeably. After 4 flaps, wings fold. Resets on landing.
- [ ] **Vest penalty**: `Astronaut.cs` slows speed by 22% when `vest = true`. Check this feels fair — player should feel the tradeoff but not be punished too hard for being safe.
- [ ] **Walk/run feel**: hold Shift = run. Confirm run speed (5.2) vs walk (3.0) gap is noticeable on all 4 worlds.

---

## 6. Bip the Robot — wire everything up (`Robot.cs`, `Mission.cs`)

Bip is the main feedback channel for new players. Right now `mood` is unset and `saidCold` never fires.

- [x] **Wire `bip.SetMood()`** (from Quick Fixes §1): call it from `Mission.Tick()`:
  - Mood 0 (green): o2 > 50 and no active hazard
  - Mood 1 (yellow): o2 30–50 or hazard active
  - Mood 2 (red): o2 < 30 or dose > 70
- [x] **Wire cold warning** (from Quick Fixes §1): Bip talks when Titan cold starts.
- [x] **Discovery proximity**: confirm `Robot.Tick()` updates `lookTarget` to point toward the nearest undiscovered POI within range. If this isn't wired: in `Mission.Tick()`, find nearest undiscovered `Poi`, set `bip.lookTarget = nearestPoi.transform`. This is Bip's "hint" mechanic.
- [x] **Low o2 nag**: `Data.BipO2Low` dialogue line exists. Confirm it fires when o2 < 20 and hasn't been said this minute. Use same pattern as `saidCold`.
- [x] **Vest nag**: `Data.BipVestOn` exists. When near a radiation source (`radRate` elevated) and vest is off, Bip should suggest it.

---

## 7. Progress & Save — world unlocking (`Save.cs`, `Game.cs`)

Currently `Save.cs` persists: lang, suit, sound, found-mask per world, stars per world. **No world unlock tracking exists.** All 4 worlds are always selectable on the map.

- [x] **Decision** (done: `Data.UnlockAll = true`): for the hackathon, keep all worlds unlocked (simpler, judges can explore any world freely). OR lock Mars/Europa/Titan until Moon is completed (more gamey). **Recommended: keep all unlocked** — judges have limited time.
- [ ] ~~If unlocking is added later~~ (cut): add `Save.SetWorldUnlocked(string id)` and `Save.IsWorldUnlocked(string id)` to `Save.cs`, call `SetWorldUnlocked("mars")` when Moon summary is shown. Tell Seymur/Jafar to use this in `SolarMap.cs` for locked visual state.
- [ ] **Stars persist correctly**: confirm `Save.SetStars()` only upgrades (never downgrades) — the code says `only if higher` so this should be fine. Test: get 2 stars, then get 1 star on retry — should still show 2.
- [x] **ResetAll()**: confirm the DevHooks `reset` command calls `Save.ResetAll()`. Useful for judges demoing on a device that was already played.

---

## 8. Input — keyboard and touch, both work (`GameInput.cs`)

`GameInput.Update()` already merges keyboard, mouse, gamepad, touch, UI, and dev bridge.

- [ ] **Keyboard test** (all worlds): WASD move, Space jump, E scan, F toggle vest, Esc pause, M map, P pause. Run through each action in each world.
- [ ] **Touch test** (Unity Device Simulator): left joystick moves, right side jump button, camera drag, pinch zoom. Scan button appears when near a POI. Test on iPhone SE size (smallest common screen).
- [ ] ~~**Gamepad test**~~ (cut): left stick move, A jump, X scan, Start pause. Nice to have for demo setup.
- [ ] **Edge case**: if player switches between touch and keyboard mid-session, `TouchMode` flag should update cleanly. Tap the screen → `TouchMode = true` → touch controls appear. Press keyboard → `TouchMode = false` → touch controls fade.
- [ ] **Camera feel**: CameraRig pitch range is -8 to 62 degrees. Confirm zoom range (3.5–16) feels right. Auto-yaw behind player triggers after 1.4s idle — confirm it doesn't snap jarringly.

---

## 9. Data Sources — every fact must have a NASA/ESA citation (`Data.cs`)

Each `DiscoveryDef` has a `source` field. All 24 must be non-empty strings with a real URL or citation.

- [ ] **Audit all 24 `source` fields** in `Data.cs` — grep for empty `source = ""` and fill them.
- [ ] **Moon discoveries** (6): confirm sources cite NASA/JAXA/ESA lunar data.
- [ ] **Mars discoveries** (6): Perseverance/Curiosity/MAVEN papers or nasa.gov pages.
- [ ] **Europa discoveries** (6): Galileo mission + Hubble plume papers.
- [ ] **Titan discoveries** (6): Cassini-Huygens mission data.
- [ ] Work with Jafar — the source strings appear on discovery cards (Jafar's UI). The format is: `"NASA/ESA: short title — url"` or similar. Align on the display format.
- [ ] **Cross-check gravity/temp/day values** in `WorldDef` and `PlanetInfo` against NASA fact sheets. These numbers appear in Travel and Map UI — judges may notice wrong values.

---

## 10. Performance — CUT (final 12 h: judges see a laptop, not a phone) (`Astronaut.cs`, `Robot.cs`, `CameraRig.cs`)

DevBridge logs show 43–59 fps during testing. Target: steady 60 fps on a mid-range Android.

- [ ] **Profile in Play mode**: use Unity Profiler while in a world with storm active + all 6 POIs visible. Find the heaviest `Update()` call.
- [ ] **Astronaut.Animate()**: this runs every frame and rebuilds transform positions for body parts. If called in `Update()`, consider caching transform lookups — avoid `GetComponent` calls inside it.
- [ ] **Land mesh**: terrain mesh is baked on world load. Confirm it's not being rebuilt every frame.
- [ ] **Robot scanning beam**: `beamT` scale pulses every frame. Confirm it's a simple `Mathf.Sin` — this is fine.
- [ ] **Camera clipping check**: `CameraRig.Apply(land)` calls a terrain height query every frame. Confirm it uses a cached result if the camera hasn't moved.
- [ ] Ask Seymur to check mobile URP settings (`Assets/Settings/Mobile_*`) — rendering is his domain, but flag if Profiler shows the GPU bottleneck is in a draw call you can influence.

---

## 11. Merge Jafar's port + teammate requests (added 2026-11-14)

### 11a. Merge `jafar/port-astro-fixes` into my work — do this FIRST

Jafar ported the newer prototype (branch `jafar/port-astro-fixes`, commit `9afd17b`). It edits my files: `Game.cs`, `Data.cs`, `Mission.cs`, `Save.cs`, `GameInput.cs`, plus new `Core/SelfCheck.cs`. It was branched **before** my 3 commits (`8561bcc`, `e6bf152`, `dc28e69`), so it **conflicts with `main` in `Mission.cs`** (Data.cs and Game.cs auto-merge). `seymur/beacons` is built on the port, so it has the same conflict.

Conflicts to resolve in `Mission.cs` (keep both sides' intent) — **resolved on `huseyn/merge-port` (`7be0455`)**; Moon storm set to 90–110 s, `BipCold` no longer exists so the Titan `tip` covers it:
- [x] **Flags line**: keep my `saidCold` and `saidVestHint` + the port's fields.
- [x] **First hazard timer in `Begin()`**: port uses random `60–95 s` (solar) / `80–115 s` (dust) + `rainTimer`. My balance pass used fixed `95 s`. → Take the port's random range, but keep the Moon's first storm late enough (≥ ~80 s) so it still feels tutorial-like.
- [x] **Begin() greeting**: port says `w.def.tip` + auto-POI tip. Mine says `Data.BipCold` on Titan. → Keep the port's tips; my Titan cold line already fires from rain via `saidCold`, so drop the duplicate if it double-talks.
- [x] **Compass tip**: use the port's `Loc.T("tip_compass")` (localized), keep my `saidVestHint` line above it.
- [x] **Rescue cap**: both added one. → Use the port's `MaxRescues` + `OnRescueLimit` event (proper fail state), drop my `rescues >= 3 → ShowSummary(false)`. Confirm `Game.cs` handles `OnRescueLimit`.
- [x] **Dust storm phases**: port has a 15 s countdown banner + beeps + `BipDustWarn`. Mine has an 8 s warning. → Take the port's warning, keep my `dustActive` movement drag and the 150–180 s re-roll.
- [ ] Press Play, run title → map → travel → world → scan → card + quiz → return → summary on all 4 worlds with **zero Console errors**. Run `SelfCheck`.
- [ ] Re-check §2 balance numbers after the merge (the port's quiz and timers change mission length).
- [x] Merge to `main` (done by Jafar). Team rule now: merge `origin/main` into your branch, don't rebase pushed branches.

Port already covers (check off / don't redo): 3-rescue limit (§4), `Data.MaxDisc` + parameterised star goals, world unlock gating (§7, see below), `GameInput` UI focus for keyboard/gamepad (§8).

- [x] **§7 unlock decision — settled: `UnlockAll = true`.** The port adds gating (`Data.UnlockNeed`, `Data.Previous`, map hint). Seymur's branch sets `Data.UnlockAll = true` for testing. My recommendation stays: ship with `UnlockAll = true` for judges. No new `Save.IsWorldUnlocked` API needed — use the port's.

### 11b. Requests from Jafar (`jafarplan.md`)

- [x] **Return-to-base getter** (`Mission.cs`, Jafar Step 1) — done by Jafar on `jafar/step1-hud` as public `Mission.o2Use`. Known gap: it's the drain *right now*, so standing still underestimates the trip home. Original ask: expose something like `public float SecondsToBase()` (distance to base ÷ walk speed) and `public float O2SecondsLeft()` (o2 ÷ current drain rate) so the HUD can show "Return to base!" when O2 left < time to walk back.
- [x] **Tutorial-seen flag** (`Save.cs`, Jafar Step 1) — done by Jafar on `jafar/step1-hud`. Original ask: add `Save.TutorialSeen` (get/set, PlayerPrefs) and clear it in `ResetAll()`.
- [x] **Specific sources** (`Data.cs`, Jafar Step 2, ties into §9): replace vague `"NASA"` / `"NASA Science"` with the real page name (e.g. "NASA Moon Fact Sheet"). Done by Jafar (Step 2). The game is English only now.
- [x] **NASA DONKI solar storms** (Jafar Step 5b — my half):
  - [x] New `Core/SpaceWeather.cs`: on game start, one `UnityWebRequest` GET to `https://api.nasa.gov/DONKI/FLR?startDate=<today-30d>&endDate=<today>&api_key=<key>` (key is in `README.md`; `DEMO_KEY` only for testing). Parse with `JsonUtility` (wrap the array). Keep the latest flare's `classType` and `peakTime`.
  - [x] **Fallback**: no internet / ~5 s timeout / error → use one built-in real X-class flare with its date. Never block the game on the network. Optional: cache last result in `PlayerPrefs`.
  - [x] Expose for others: flare class string, date, `IsLive` (live vs saved), and strength 0..1 (C = weak, M = medium, X = strong). Jafar's HUD shows "Real flare: X1.2 on 3 Nov 2026 (NASA DONKI)" + "LIVE NASA DATA"/"saved data" tag; Seymur scales the storm visuals from the strength.
  - [x] **Gameplay** (`Mission.cs`): storm timer/phases unchanged; flare strength scales the storm's radiation multiplier (currently fixed `8f`) and the warning time.
  - **Status (branch `huseyn/space-weather`):** `SpaceWeather.cs` done. NASA's FLR endpoint currently returns **404** (CME/GST with the same key work), so the chain is: live flare → **flare named in DONKI CME records** (CMEs linked to a FLR event carry the class in their note, e.g. "M3.5 class flare"; checked: Oct 2024 picks the real X9.0) → fastest live CME → last saved result → built-in X9.0 flare of 3 Oct 2024. NASA-only by team decision (no NOAA). Live now: M3.5, 5 Nov 2026. Picks the *strongest* event of 30 days, not the latest (more dramatic, still real). Radiation multiplier = Lerp(5, 10, strength) (M-class ≈ the balanced 8×), warning 18–24 s. DevHooks: `flare X5.0`. API for Jafar/Seymur: `SpaceWeather.IsFlare, ClassType, CmeSpeed, PeakUtc, Strength, From/IsLive, Label, OnUpdated`.
  - [x] Done when (online ✅ live M3.5 flare, 0 errors; offline ✅ 14 Nov: unknown host → built-in X9.0, 5 s timeout → saved M3.5, http blocked → no exception; game in the world at full fps while requests wait): online shows a real recent flare, offline plays the same via fallback, no Console errors either way. Editor test switch: write `bad` / `timeout` / `http` / `nocache` into `DevBridge/donki_test.txt` before Play. DevHooks `weather` prints the values. Public API unchanged.

### 11c. Requests from Seymur (`seymurplan.md`)

- [x] Readable hazard state for visuals: `hazardPhase`, `stormActive`, `dustActive` are public via `Game.I.mission` (confirmed by Seymur, no change needed).
- [x] New `WorldDef` look fields: Seymur now edits the look lines of `Data.cs` himself (team rule, 14 Nov). I keep the gameplay lines.
- [ ] Photo mode: `tp`, `cam`, `shot`, `timescale` already exist. Only `hud off` / `hud on` is missing (see §0).
- [ ] ~~Share Profiler captures~~ (cut with §10).

---

## Priority Order for the Hackathon (old — use §0 instead)

| # | Task | Time est. | Why first |
|---|------|-----------|-----------|
| 0 | Merge Jafar's port, resolve `Mission.cs` conflict (§11a) | 45 min | Everyone builds on it; blocks Seymur |
| 0b | SpaceWeather.cs + DONKI storm strength (§11b) | 1.5 h | "Live NASA data" is our pitch moment |
| 0c | Return-to-base getter + tutorial flag (§11b) | 20 min | Unblocks Jafar's HUD/tutorial |
| 1 | Fix 2 compiler warnings (§1) | 15 min | Zero-cost polish |
| 2 | Test all 4 worlds end-to-end (§2, §4) | 1 h | Discover what's broken |
| 3 | Wire Bip mood + cold warning (§6) | 30 min | Player feedback is crucial |
| 4 | Tune balance per world (§2) | 1–2 h | Biggest gameplay impact |
| 5 | Hazard warnings + outcomes (§3) | 1 h | Fairness for new players |
| 6 | Win/lose flow (§4) | 30 min | Required for judges to finish a run |
| 7 | Audit data sources (§9) | 1 h | Judges check these |
| 8 | Input testing on touch (§8) | 30 min | Mobile demo |
| 9 | Performance pass (§10) | 1 h | Only if below 55 fps consistently |
| 10 | Save/progress (§7) | 20 min | Mostly already done |

---

## Shared / Cross-team notes

- **`Data.cs` and `Game.cs` are mine** — if Seymur needs a new world field (e.g. fog density) or Jafar needs a new event (e.g. `OnJournalOpen`), tell me in chat. I'll add it and push quickly.
- **Don't touch `SampleScene.unity`** — everything is built in code. No scene commits.
- **Branch**: work on `huseyn/<topic>`, merge to `main` only after pressing Play with no console errors.
- **Demo device**: before the final submit, test on a real Android or iPhone if possible. Device Simulator is not a substitute.
