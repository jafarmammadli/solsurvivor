# SolSurvivor: Team Plan (NASA Space Apps hackathon)

Three people, three parts, one playable game. Each of us works with our own Claude Code. **Stay inside your own files** so we never fight over merge conflicts.

**Status (14 Nov): under 12 hours left.** This plan is cut down to what we can finish. Anything in a "Cut" list is not to be done.

| Person | Part | Owns these files (under `Assets/AstroScout/` unless a full path is given) |
| --- | --- | --- |
| **Huseyn** | 1. Core gameplay & player | `Scripts/Core/Game.cs`, `Mission.cs`, `Data.cs` (gameplay lines), `Save.cs`, `GameInput.cs`, `DevHooks.cs`, `SpaceWeather.cs`, `SelfCheck.cs`, `Scripts/Player/*` |
| **Seymur** | 2. Worlds, visuals & build | `Scripts/World/*`, `Scripts/Core/Gfx.cs`, `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs`, the **look lines** of `WorldDef` in `Data.cs`, `/Assets/Settings/*`, `/ProjectSettings/*`, the Windows build |
| **Jafar** | 3. UI, content, pitch & merging | `Scripts/UI/*`, `Scripts/Core/Loc.cs`, `Sfx.cs`, `Resources/Fonts/*`, `README_AZ.md`, `/README.md`, `/PLAN.md`, video, slides, submission. **Jafar merges branches into `main`.** |

- **`Data.cs` is split.** Seymur edits only the look of a world: sky, sun, ambient, fog, haze and ground colour lines, and the look fields of `WorldDef`. Everything else in `Data.cs` (oxygen, power, radiation, hazards, discoveries, facts, unlock rules) is Huseyn's.
- **`Editor/DevBridge.cs`** is a shared test tool. Nobody edits it.
- Each person edits their own plan file (`huseynplan.md`, `seymurplan.md`, `jafarplan.md`).
- **UI profile:** all UI matches `UI_STYLE.md` (tokens in `Scripts/UI/Theme.cs`). No colour literals in `Scripts/UI`.

## What we deliver

Judges will **not play the game**. They see:

1. A **30-second video**.
2. **Slides** and a short pitch, then questions.
3. A **live demo run from the Unity Editor** on one laptop. It must be the Editor, because the `storm` and `flare` dev commands only exist there. The video is the backup.
4. One **Windows build** as a second backup.

The name is **SolSurvivor** everywhere: title screen, README, slides, form.

No Android APK. Touch controls are checked in the Device Simulator only.

---

## Quick start (everyone)

1. Install **Unity 6000.3.22f1** (Unity 6.3 LTS).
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
- Merge small and often (every 1–2 hours). Push your branch and tell Jafar; he merges it.
- **Before every merge:** menu `Astro Scout > Self Check` passes, one full loop (title → map → travel → world → scan → card → summary), zero Console errors.
- Avoid committing scene changes (`SampleScene.unity`). Everything is created in code, so put your changes there.

## Working with Claude Code

Start every session with:

> Read `PLAN.md`. I am **<your name>**. Only edit the files listed for my part. If I need a change in someone else's file, tell me instead of editing it.

---

## Part 1: Huseyn: Core gameplay & player

**Goal:** the loop is fair, finishes cleanly and has no bugs in the demo. Details: `huseynplan.md`.

Must do, in order:
- [ ] Test `SpaceWeather` with the network off: the Moon storm plays the same from saved data, no errors, no stall.
- [ ] Bug bash the full loop on all 4 worlds, both fail endings and Try Again.
- [ ] Balance: one timed run per world, 3–5 minutes for a careful player. Change numbers only.
- [ ] Add a `hud off` / `hud on` dev command for clean clips; check `storm` and `flare` work mid-mission.
- [ ] Five bullets for Jafar on how the DONKI data works (slides and Q&A).
- [ ] If time: cross-check gravity, temperature and day length against NASA fact sheets.

Cut: performance pass, gamepad testing, "all clear" delay after hazards, world-unlock API, new mechanics.

## Part 2: Seymur: Worlds, visuals & build

**Goal:** four worlds that look different on video, and a storm that shows the real flare. Details: `seymurplan.md`.

Done, waiting for the merge (`seymur/europa-titan` holds all of it): real Moon and Mars skies, storm visuals scaled by the real flare, Mars dust storm, Europa and Titan looks.

Must do, in order:
- [ ] Get `seymur/europa-titan` merged into `main` now (Jafar merges).
- [ ] Set the Titan haze in `Data.cs` himself (look lines are his now; he was waiting on Huseyn).
- [ ] First Windows build right away: no pink materials, fog works, sky reflections work, fonts show, the real flare loads.
- [ ] Clips and screenshots to Jafar by T−5 h.
- [ ] Check every discovery beacon is still visible after the new fog and haze.
- [ ] Rebuild Windows once after the feature freeze.

Cut: ParticleSystem rewrite of effects, radiation shimmer on Europa, indexed terrain mesh, post-processing, map polish, parent planets in the travel scene, phone frame-rate and memory targets, baseline profiling.

## Part 3: Jafar: UI, content, pitch & merging

**Goal:** the pitch is clear and honest, and the live demo cannot fail. Details: `jafarplan.md`.

Done: real-flare line in the HUD, text in `Loc`, music, touch fixes, judges' `README.md`, pitch drafts in `PITCH.md`.

Must do, in order:
- [ ] Merge `jafar/pitch` and `seymur/europa-titan` into `main`.
- [ ] Title screen says SOLSURVIVOR (`game_name` in `Loc.cs`); same name in `README.md` and `PITCH.md`.
- [ ] Q&A sheet and a 2-minute live demo script in `PITCH.md`; rehearse the demo twice.
- [ ] Real slides from the `PITCH.md` draft.
- [ ] 30-second video by T−3 h.
- [ ] One 15-minute touch check in the Device Simulator.
- [ ] Announce the freeze at T−6 h; tag `submission` after the last fix.
- [ ] Submit by T−2 h.

Jafar himself (not Claude):
- [ ] Ask the organisers **today**, in writing, if a prototype started before 14 November is allowed. Say it honestly in the form.
- [ ] Pick the Space Apps challenge we enter.
- [ ] Make the GitHub repo public before submitting. This also publishes our NASA API key, so make a new key after the event.
- [ ] Confirm the exact deadline time with the team.

Cut: new UI screens, new features, full `README_AZ.md` rewrite.

---

## Countdown (T = submission deadline)

| When | Milestone |
| --- | --- |
| Now | Merge `jafar/pitch` and `seymur/europa-titan`. Seymur makes the first Windows build. |
| T−6 h | **Feature freeze.** Only bug fixes after this. Seymur rebuilds Windows. |
| T−5 h | Seymur's clips and screenshots are with Jafar. |
| T−3 h | Video and slides done. Rehearse the live demo twice. |
| T−2 h | Submit: video, slides, repo link, AI-use note. Tag `submission`. |

## Definition of done

- Press Play, then title → map → travel → world → find discoveries → return → summary, with no errors in the Console.
- The Moon storm shows a real NASA flare, online and offline.
- Every fact on a card has a source.
- The live demo is rehearsed twice; the video is the backup.
- Video, slides and form are sent before the deadline.
