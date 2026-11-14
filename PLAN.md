# SolSurvivor: Team Plan (NASA Space Apps hackathon)

Three people, three parts, one playable game. Each of us works with our own Claude Code. **Stay inside your own files** so we never fight over merge conflicts.

| Person | Part | Owns these files (under `Assets/AstroScout/`) |
| --- | --- | --- |
| **Huseyn** | 1. Core gameplay & player | `Scripts/Core/Game.cs`, `Mission.cs`, `Data.cs`, `Save.cs`, `GameInput.cs`, `DevHooks.cs`, `Scripts/Player/*` |
| **Seymur** | 2. Worlds & visuals | `Scripts/World/*`, `Scripts/Core/Gfx.cs`, `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs` |
| **Jafar** | 3. UI, content & pitch | `Scripts/UI/*`, `Scripts/Core/Loc.cs`, `Sfx.cs`, `Resources/Fonts/*`, `README_AZ.md`, demo + submission |

---

## Quick start (everyone)

1. Install **Unity 6000.3.22f1** (Unity 6.3 LTS) with Android/iOS modules if you want to test on a phone.
2. Clone the repo:
   ```bash
   git clone https://github.com/jafarmammadli/solsurvivor.git
   ```
3. Open the folder in Unity Hub (it takes a few minutes the first time while Unity rebuilds `Library/`).
4. Open `Assets/Scenes/SampleScene.unity` and press **Play**. The game builds itself from code (`Boot` in `Game.cs`). You don't need any prefabs.

## Git workflow

- `main` must **always be playable**. Never push broken code to `main`.
- Work on your own branch: `huseyn/<topic>`, `seymur/<topic>`, `jafar/<topic>`.
- Keep up to date: update your branch with `git merge origin/main`; on `main` use `git pull --ff-only`. Never rebase or force-push a branch that is already pushed.
- Merge small and often (every 1–3 hours) with a PR or a fast merge after pressing Play once.
- Avoid committing scene changes (`SampleScene.unity`). Everything is created in code, so put your changes there.

## Working with Claude Code

Start every session with:

> Read `PLAN.md`. I am **<your name>**. Only edit the files listed for my part. If I need a change in someone else's file, tell me instead of editing it.

---

## Part 1: Huseyn: Core gameplay & player

**Goal:** the game loop is fun, fair and finishes cleanly. Go far and find more, but get back to base in time.

Files: `Core/Game.cs` (flow + wiring), `Core/Mission.cs` (oxygen/energy/radiation rules), `Core/Data.cs` (worlds, 24 discoveries, real facts), `Core/Save.cs`, `Core/GameInput.cs`, `Core/DevHooks.cs`, `Player/Astronaut.cs`, `Player/Robot.cs`, `Player/CameraRig.cs`.

Tasks:
- [ ] Balance oxygen / energy / radiation per world so a mission takes about 3–5 minutes.
- [ ] Hazards (solar storm, dust storm, radiation, cold): clear warnings and fair outcomes.
- [ ] Clear win/lose rules: return to base and get a summary; run out of oxygen and get a fail screen + retry.
- [ ] Movement feel: real gravity per world (Moon, Mars, Europa, Titan), jetpack and Titan gliding.
- [ ] Bip the robot: follows the player, points at nearby discoveries, helps the scan.
- [ ] Progress + save: unlocked worlds, found discoveries, suit choice.
- [ ] Keyboard **and** touch input both work (test in the Device Simulator).
- [ ] Check every fact/number in `Data.cs` has a NASA/ESA source (together with Jafar).

Shared files: **`Game.cs` and `Data.cs` belong to Huseyn.** If Seymur or Jafar need a new hook, field or event there, they ask Huseyn in chat. Huseyn adds it and pushes quickly.

## Part 2: Seymur: Worlds & visuals

**Goal:** every world looks different, readable and pretty, and runs at 60 fps on a phone.

Files: `World/WorldScene.cs`, `World/Land.cs` (terrain), `World/Models.cs` (base, rocks, props), `World/Effects.cs` (dust devils, Europa plumes, Titan methane rain), `World/SolarMap.cs`, `World/Travel.cs` (rocket trip), `Core/Gfx.cs` (materials/meshes), `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs`.

Tasks:
- [ ] Give each of the 4 worlds its own look: terrain shape, colors, sky, lighting.
- [ ] Make discovery spots visible from a distance (glow / beacon / marker).
- [ ] Polish effects: Mars dust devils, Europa water plumes, Titan methane rain + haze.
- [ ] Solar system map: planets readable, selection feels good, locked/unlocked states.
- [ ] Rocket travel animation between map and world (short, skippable).
- [ ] Performance: test on mobile URP settings (`Assets/Settings/Mobile_*`) and keep it at 60 fps.
- [ ] Capture good-looking screenshots/clips for Jafar's demo video.

Need a new world field (e.g. fog color)? Ask Huseyn to add it to `WorldDef` in `Data.cs`.

## Part 3: Jafar: UI, content & pitch

**Goal:** a kid (or a judge) understands what to do in 10 seconds and learns something real from every discovery. Then we win the pitch.

Files: `UI/HUD.cs`, `UI/Screens.cs` (title, pause, summary, settings), `UI/CardUI.cs` (discovery cards), `UI/Explainers.cs` (educational animations), `UI/Controls.cs` (touch joystick/buttons), `UI/UIKit.cs`, `UI/Icons.cs`, `Core/Loc.cs` (UI texts, English only), `Core/Sfx.cs`, `Resources/Fonts/*`, `README_AZ.md`.

Tasks:
- [ ] HUD: oxygen/energy/radiation bars that are clear at a glance, plus a "return to base" warning.
- [ ] First-time tutorial/onboarding (move, jump, scan, return).
- [ ] Discovery cards + explainers: short, accurate, fun; show the NASA/ESA source on each card.
- [x] English only (Azerbaijani removed 14 Nov, no language switch).
- [ ] Sound effects + music on/off.
- [ ] Touch controls feel good on a phone screen.
- [ ] **Pitch:** project description, 30-second demo video, slides, Space Apps submission form (include the "Use of Artificial Intelligence" note: code and text made with Claude).
- [ ] Update `README_AZ.md` + add an English README section for the judges.

---

## Timeline (adjust to the hackathon clock)

| When | Milestone |
| --- | --- |
| Start | Everyone clones, presses Play, makes a branch. Agree on any `Data.cs` / `Game.cs` changes. |
| +4 h | First merge: each part has one visible improvement in `main`. |
| +12 h | All 4 worlds playable from start to summary. |
| +24 h | Content complete (all texts, sources, sounds). Start recording the demo. |
| Final −6 h | **Feature freeze.** Only bug fixes. Build for PC + Android. |
| Final −2 h | Submit: video, slides, repo link, AI-use note. |

## Definition of done

- Press Play, then title → map → travel → world → find discoveries → return → summary, with no errors in the Console.
- Works with keyboard and touch.
- Every fact on a card has a source.
- Demo video and submission are sent before the deadline.
