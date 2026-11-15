# SolSurvivor: Team Plan (NASA Space Apps hackathon)

Three people, three parts, one playable game. Each of us works with our own Claude Code. **Stay inside your own files** so we never fight over merge conflicts.

**Status (15 Nov, early morning): every branch is merged into `main`.** Nothing of Huseyn's or Seymur's is waiting. What is left is the pitch, the clips, one honest offline test and bug fixes. Anything in a "Cut" list is not to be done.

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

The name is **SolSurvivor** everywhere. The title screen is done (`game_name` = SOLSURVIVOR); `README.md` line 1 and `PITCH.md` still say ASTRO SCOUT.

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

**Goal:** the demo path has no bugs and the offline story is true. Details: `huseynplan.md`.

Done and in `main`: win/lose flow, hazards with an "All clear" phase, balance pass, `hud off`, photo mode, the `bot`, DONKI notes for the Q&A, fact cross-check, the UI restyle (`UI_STYLE.md`), the juice pass (score, combo, bonus goals, timing scan, shelter panel, card and explainer polish) and the "Real Sun" option.

Must do, in order:
- [ ] Full loop on all 4 worlds on today's `main` (the juice pass, the restyle and Seymur's new launch only met each other at 01:13): zero Console errors, Self Check passes.
- [ ] One real Wi-Fi-off run (adapter off, not the `offline` command): Moon storm shows "saved data", no errors, no stall.
- [ ] Bug: the dev `flare` command with a made-up class still prints "Real flare … (NASA DONKI)". See `huseynplan.md`.
- [ ] Bug: the find chime plays twice.
- [ ] Be ready to answer the DONKI questions in the Q&A.

Cut: every P2 item of the juice list (rare event, ranks, sticker album, shelter upgrades), the card mini-question, performance pass, gamepad testing, new mechanics.

## Part 2: Seymur: Worlds, visuals & build

**Goal:** the clips and the backup build show the game as it is in `main` now. Details: `seymurplan.md`.

Done and in `main`: real Moon and Mars skies, NASA star map on the airless worlds, storm visuals scaled by the real flare, Mars dust storm, Europa and Titan looks, Titan haze and rain, Artemis I launch, map guidance, faster world load, pole fix, first Windows build, beacon visibility check.

Must do, in order:
- [ ] Clips and screenshots to Jafar. This blocks the video and the slides.
- [ ] Rebuild Windows from today's `main` and look at it: Mars and Titan fog, Europa and Titan sky, star map, title says SOLSURVIVOR, the real flare loads.
- [ ] Give Jafar the credit lines for the NASA star map and the Artemis I reference (for the form's data list).
- [ ] Rebuild Windows once after the feature freeze.

Cut: ParticleSystem rewrite of effects, radiation shimmer on Europa, indexed terrain mesh, post-processing, more map polish, phone frame-rate targets.

## Part 3: Jafar: UI, content, pitch & merging

**Goal:** the pitch is clear and honest, and the live demo cannot fail. Details: `jafarplan.md`.

Done: every branch merged, real-flare line in the HUD, text in `Loc`, music, touch fixes, judges' `README.md`, pitch drafts in `PITCH.md`.

Must do, in order:
- [ ] Press Play on local `main` (the `huseyn/juice` merge is not pushed yet), one Moon loop, then push.
- [ ] Listen to the game with headphones: music, find chime, storm warning. Nobody has.
- [ ] `README.md` and `PITCH.md`: name is SolSurvivor; add what landed tonight (score and goals, timing scan, shelter panel, Real Sun option, Artemis I launch, NASA star map).
- [ ] Live demo script and Q&A sheet in `PITCH.md`; rehearse twice. Use `storm` only, never a made-up `flare` class.
- [ ] Real slides, then the 30-second video by T−3 h.
- [ ] One 15-minute touch check in the Device Simulator (the whole HUD was restyled after the last touch review).
- [ ] Announce the freeze at T−6 h; tag `submission` after the last fix.
- [ ] Submit by T−2 h.

Jafar himself (not Claude):
- [ ] Ask the organisers, in writing, if a prototype started before 14 November is allowed. Say it honestly in the form.
- [ ] Pick the Space Apps challenge we enter.
- [ ] Make the GitHub repo public before submitting. This also publishes our NASA API key, so make a new key after the event.
- [ ] Confirm the exact deadline time with the team.

Cut: new UI screens, new features, full `README_AZ.md` rewrite. One exception, Jafar's call on 15 Nov: the classroom link (a "Send to teacher" panel on the mission report in `Screens.cs`, and `classroom/teacher.html`). No server; the report travels by copy and paste. It is a "what is next" slide, not part of the live demo.

---

## Countdown (T = submission deadline)

| When | Milestone |
| --- | --- |
| Now | Everything is merged. Jafar plays `main` once and pushes. Seymur sends clips. Huseyn does the Wi-Fi-off run. |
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
