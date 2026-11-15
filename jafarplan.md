# Jafar's plan: UI, content and pitch

This is my part of the team `PLAN.md`. I own `Scripts/UI/*`, `Core/Loc.cs`, `Core/Sfx.cs`, `Resources/Fonts/*`, `README_AZ.md`, `README.md`, `PLAN.md`, and the demo and submission. I also merge everyone's branches into `main`. If I need a change in Huseyn's files (`Game.cs`, `Data.cs`, `Mission.cs`, `Save.cs`, `Player/*`) or Seymur's (`World/*`, `Gfx.cs`, `Shaders/*`), I ask them instead of editing.

> **UI restyle done while you were off (15 Nov):** every screen now follows the "Chunky Toy" profile in `UI_STYLE.md` (tokens and the `Chunky` effect in `Scripts/UI/Theme.cs`, components in `UIKit.cs`). `game_name` is now SOLSURVIVOR and fits the title. `README.md` and `PITCH.md` still need the rename.

## Final hours (rewritten 15 Nov after the review of `main` — do this list, the steps below are reference)

Judges will not play: they see a video, slides and a live demo run from the Editor, then ask questions. Feature freeze is 6 hours before the deadline. Every teammate branch is merged; nothing is waiting for me to merge.

Done: all merges (Seymur's visuals, launch, star map and perf; Huseyn's QA pass, UI restyle and juice pass), real-flare line in the HUD, text in `Loc`, music, touch fixes from code review, judges' `README.md`, pitch drafts. The title screen says SOLSURVIVOR (Huseyn changed `game_name`).

- [ ] **Play, then push.** Local `main` has the `huseyn/juice` merge (`49a1460`) that is not on GitHub. Press Play, one Moon loop (title → map → launch → scan → card → `storm` → cave → base → quiz → report), zero Console errors, then `git push`.
- [ ] **Listen once with headphones.** Nobody has heard the music. Check: the loop has no click at 16 s, it gets quieter under a card, the sound toggle stops it. Also the find chime: it may play twice at once (Huseyn has the fix).
- [ ] **Rename in the docs.** `README.md` line 1 still says "in-game title: ASTRO SCOUT". `PITCH.md`: open question 2, "Project name" and the "[Game name]" spots. Same in `README_AZ.md` line 1.
- [ ] **Bring `README.md` and `PITCH.md` up to date with tonight's code.** New and worth one line each: science points with combo and three bonus goals per world, the timing scan ("perfect scan"), the shelter panel with "dose avoided", the Real Sun option (storms follow the real timing of last month's flares), the Artemis I launch, the real NASA star map. Add the star map and Artemis I to "Space agency data used" (Seymur sends the credit lines).
- [ ] **Live demo script, 2 minutes, from the Editor** (add to `PITCH.md`): title → map → Moon (press Skip on the launch if short of time) → scan one discovery, show the card and its source → `storm` → run to the cave during the countdown (about 21 s for today's M3.5; send `storm` a second time to skip the wait) → point at the real-flare line and the shelter panel → base → quiz → report. **Do not use `flare X5.0`**: the HUD would print a made-up flare as "Real flare … (NASA DONKI)". Plain `storm` uses the real event. Keep Real Sun off for the demo so the flare matches the slide. Rehearse twice. The video is the backup.
- [ ] **Q&A sheet** (add to `PITCH.md`): which NASA data and what is live, what happens offline, how AI was used, who it is for, what is real science and what is game, what existed before the hackathon, what comes next. Huseyn's five DONKI bullets are in `huseynplan.md` §0; copy them in.
- [ ] **Real slides** from the `PITCH.md` draft, with Seymur's screenshots.
- [ ] **Video, 30 s, by T−3 h**, from Seymur's clips, following the script in `PITCH.md`.
- [ ] **Touch:** one 15-minute Device Simulator check. The whole HUD was restyled after my Step 5 review, so look at the new parts: score, goals list, shelter panel and the points pop-ups must not sit under the joystick, jump or SCAN buttons. Fix only what is broken.
- [ ] **Small HUD fix, only if there is time:** `HUD.cs:371` and `HUD.cs:459` test `hazardPhase >= 1`, which now includes the new "All clear" phase (3). For 2.5 s the compass still says Shelter and the flare strip stays up under an "All clear!" banner. Use phases 1–2, like `HUD.cs:617` does.
- [ ] **Merge duty:** announce the freeze at T−6 h. Tag `submission` after the last fix.
- [ ] **Submit by T−2 h:** video, slides, repo link, AI-use note.

Only I can do these (not Claude):
- [ ] Ask the organisers, in writing, about the "started on 14 November" rule.
- [ ] Pick the Space Apps challenge we enter (open question 3 in `PITCH.md`).
- [ ] Make the repo public before submitting; make a new NASA API key after the event (the key is in the repo).
- [ ] Confirm the exact deadline time with the team.

**Cut, do not do:** new UI screens, new features, full `README_AZ.md` rewrite.

---

## Polish pass (15 Nov, `jafar/scan-to-survive`)
Done: Forecaster panel and walk-in habitats committed and verified; mission report lesson box, one-line button labels, key hints fade, brighter Moon habitat. The list of what is left is at the end of `seymurplan.md`; Seymur continues from there. The Editor save was reset during testing and then restored by bot runs (all 4 worlds 6/6, three stars); best scores are the bot's now.

## Where the game stands

- Unity 6000.3.22f1 (URP). The whole game builds itself from code (`Boot` in `Game.cs`). There are no prefabs.
- Loop: title → solar system map → rocket travel → world (Moon, Mars, Europa, Titan) → walk, jetpack and scan → discovery card with an explainer animation → return to base → mission report.
- Mission pressure: oxygen, power, radiation dose, solar and dust storms, shelters, and Bip the robot rescuing you.
- The game is **English only** (team decision, 14 Nov). UI text is in `Loc.cs`, card and Bip text in `Data.cs`. A sound toggle is on the title and pause screens.
- Sound is procedural: SFX, world ambience and one music loop (`Sfx.cs`).
- The first mission has a four-step tutorial.
- Every card names a specific source.

**Important:** my local `Desktop\SolSurvivor copy` (the astro-scout repo) is **newer** than this repo. 18 `.cs` files differ and `Core/SelfCheck.cs` exists only there. The newer code adds:
- a quick quiz after each card
- world unlock gating (`Data.UnlockNeed`, `Data.Previous`, plus a hint on the map)
- a limit of 3 Bip rescues per mission
- `Data.MaxDisc` instead of a hardcoded 6, with star goals that use parameters
- HUD text that only rebuilds when it changes (no per-frame garbage), tap to skip the speech bubble, and a vest button that changes color
- `Sfx.StopJet` (the jetpack sound no longer keeps playing in menus)
- keyboard and gamepad focus on buttons (`UI.Focus`)

---

## Step 0: Bring the newer code in (DONE, merged to `main`)

1. Tell Huseyn and Seymur in chat: "I'm merging the newer prototype into main. Pull before you start, it touches your files too."
2. `git checkout -b jafar/port-astro-fixes`
3. Copy `Assets/AstroScout/**` (including `.meta` files, `SelfCheck.cs` and the 5 uncommitted edits) from `Desktop\SolSurvivor copy` over this repo.
   Do **not** copy `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `_OldPrototype/`, `graphify-out/`, `Claude outputs/`, or the `.csproj`/`.slnx` files.
4. Open in Unity and press Play. Run the full loop with **zero Console errors**: title → map → travel → world → scan → card + quiz → return → summary.
5. Commit, push and merge to `main`. Ping the team to update: `git merge origin/main` into their branches (`git pull --ff-only` on `main`).

## Step 1: HUD and the first 10 seconds (`UI/HUD.cs`, `Loc.cs`)

- [x] Make the oxygen, power and radiation bars readable at a glance (size, contrast, icons, flash when low).
- [x] Add a "Return to base!" warning when the oxygen left is less than the time needed to walk back. This needs the distance to base and the O2 drain rate. Ask Huseyn for a small getter in `Mission` if one doesn't exist.
- [x] Add a first-time tutorial with 4 short steps (move, jump/jetpack, scan, return to base). Reuse the existing HUD bubble queue and do not build a new system. Each step advances when the player actually does it.
- [x] Add a "tutorial seen" flag. Ask Huseyn to add it to `Save.cs`.

## Step 2: Cards, explainers and facts (`UI/CardUI.cs`, `UI/Explainers.cs`)

- [x] Every card shows its source clearly.
- [x] Make vague sources specific (for example "NASA" becomes "NASA Moon Fact Sheet", and "NASA Science" becomes the page name). Do this together with Huseyn, because the text lives in `Data.cs`.
- [x] Proofread all 24 discoveries (English only now). Keep them short and kid-level, and check every number against the source.
- [x] Watch every explainer animation once and fix anything unclear or broken.

## Step 3: Text and settings (`Loc.cs`, `UI/Screens.cs`)

- [x] Search for hardcoded strings outside `Loc`/`L` and move them in.
- [x] Azerbaijani removed: English only, no language switch.

## Step 4: Sound (`Core/Sfx.cs`)

- [x] Add one light music loop. Make it procedural like the existing SFX, or use one CC0 track in `Resources`. It follows the existing sound on/off toggle (`Save.Sound`).
- [x] Lower the music while a card or explainer is open.
- [x] Check that `StopJet` runs on pause, cards and menus.

## Step 5: Touch controls (`UI/Controls.cs`)

- [ ] (now in the final list above) Test in the Device Simulator on a landscape phone: joystick size and dead zone, how easy the jump and SCAN buttons are to reach, and the "turn your phone" prompt.
- [ ] Check that the camera drag and pinch zoom don't fight the joystick.

## Step 5b: Real solar storms from NASA DONKI (team task: Huseyn + Jafar)

Goal: the Moon's solar storm uses a **real solar flare** from NASA's DONKI space-weather database, so we can say "live NASA data" in the pitch.

How:
1. **Fetch (new file `Core/SpaceWeather.cs`, Huseyn).** When the game starts, one `UnityWebRequest` GET to
   `https://api.nasa.gov/DONKI/FLR?startDate=<today-30d>&endDate=<today>&api_key=<key>`
   (our key: `7Njwz7HqdDLggmthbFPg7PqzwNC7DGjWpwP8fqcj`, also in `README.md`; `DEMO_KEY` only for testing, because it allows very few requests per hour).
   Other DONKI endpoints with the same parameters, if we need them later: `CME` (coronal mass ejections), `GST` (geomagnetic storms), `SEP` (solar energetic particles).
   Parse it with `JsonUtility` (wrap the array). Keep the latest flare: `classType` (e.g. "X1.2", "M5.0") and `peakTime`.
2. **Fallback.** If there is no internet, a timeout of about 5 s, or an error, use one built-in real flare, such as a well-known recent X-class flare with its date. The game must never wait on the network. Caching the last result with `PlayerPrefs` is optional.
3. **Gameplay (`Mission.cs`, Huseyn).** The storm timer stays the same (`hazardTimer`, phases 0→1→2). Only the strength comes from the flare class: C = weak, M = medium, X = strong. This scales the radiation multiplier during the storm (now a fixed `8f` on line ~107) and the warning time.
4. **UI (`HUD.cs` + `Loc.cs`, Jafar).** The storm warning says, for example: "Real flare: X1.2 on 3 Nov 2026 (NASA DONKI)". Add a small "LIVE NASA DATA" or "saved data" tag. Add a card or explainer line on what solar flare classes mean.
5. **Pitch.** Show this in the demo video and slides as our use of live NASA data.

Done when: online it shows a real recent flare, offline it plays the same with the fallback, and there are no Console errors either way.

## Step 6: Pitch and submission (start NOW, done before T−2 h)

- [x] Add an English README section for the judges: what the game is, how to play, the real science used, the team, and the AI-use note. Update `README_AZ.md` to match.
- [ ] Make a 30-second demo video (ask Seymur for good clips). Show the map → landing → scan → card → summary.
- [ ] Make slides: problem → our game → real NASA/ESA data → live demo → team.
- [ ] Fill in the Space Apps form, including the "Use of Artificial Intelligence" note (code and text were made with Claude).
- [ ] **Risk:** `README_AZ.md` says Space Apps projects must be started on 14 November, but this prototype is older. Be honest about it in the submission and confirm with the organisers early.

## Timeline

| When | My milestone |
| --- | --- |
| +1 h | Step 0 merged, team pulled |
| +4 h | First visible HUD/tutorial improvement in `main` |
| +12 h | Steps 1–3 done |
| +24 h | Steps 4–5 done, start recording the demo |
| Final −6 h | Feature freeze: only bug fixes |
| Final −2 h | Video, slides, repo link and AI note submitted |

## Definition of done (my part)

- A kid (or a judge) knows what to do within 10 seconds.
- Every card has a specific, correct source.
- All text is clear, kid-level English.
- Touch controls feel good on a phone.
- Video, slides and form are submitted before the deadline.
