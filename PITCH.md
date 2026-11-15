# Pitch material (Jafar)

Drafts for the slides, the 30-second video and the Space Apps form. Things in [square brackets] still need a decision or a number from us.

## Open questions before we submit

1. **Start-date rule.** Space Apps projects are meant to be started during the hackathon (14 Nov). Our prototype is older. Ask the local organisers now, in writing, whether we can submit it and how to describe it. The form text below has a sentence for this under "Hackathon journey"; change it to match their answer. Do not submit before we have the answer.
2. **Name.** SolSurvivor everywhere (repo, title screen, form, slides). Decided.
3. **Challenge.** [Which Space Apps challenge are we entering?] The summary's first line should use that challenge's own words.

## Slides (5 slides, about 3 minutes)

**1. The problem**
- Kids hear that space is "dangerous" and "far away", but the numbers mean nothing to them. What does 1.6 m/s² feel like? What is an M-class flare?
- Space facts are usually read, not felt. And real space-agency data rarely reaches a ten-year-old.
- Speaker note: one sentence, one picture. Do not explain the game yet.

**2. Our game**
- You are a junior astronaut with a robot friend, Bip. Walk on the Moon, Mars, Europa and Titan.
- Find 24 real discoveries. Each one gives a card: a short animation, one real number, the source.
- Oxygen, power and radiation make you plan: go far to find more, but get home in time.
- **Forecaster (the core idea):** you land on the Moon and Bip shows a real CME that NASA recorded this month: its date and its speed. You predict how long it takes to reach you (distance ÷ speed). Your forecast becomes your countdown, and the real physics decides when the storm hits. Guess too late and you get 6 seconds of warning. Afterwards Bip shows the maths. Kids don't read about space weather; they forecast it, the way NOAA's forecasters do.
- **Scan-to-Survive:** every discovery is also a survival tool. Scan the LRO pit and the cave is pinned as a storm shelter. Scan the polar ice and you get oxygen, and can melt more in the dark crater. Scan MOXIE and you can turn power into air.
- Picture: the solar system map next to a discovery card.

**3. Real NASA and ESA data, and live DONKI**
- Every card names its source: NASA fact sheets, LRO, Perseverance, MOXIE, Ingenuity, Juno, Europa Clipper, Cassini, ESA Huygens.
- Each world uses its real gravity. You feel the difference when you jump.
- **Live:** the Forecaster question uses the fastest real CME from NASA DONKI in the last 30 days, with DONKI's measured speed. The storm's strength comes from a real flare from NASA DONKI, fetched when the game starts. Today's is [M3.5, 5 Nov 2026 — check on the day]. A stronger flare means more radiation in the game.
- Offline it falls back to saved data and says so on screen. We never fake the "LIVE" tag.
- Picture: the storm warning with "Real flare: M3.5 on 5 Nov 2026 (NASA DONKI)" and the LIVE NASA DATA tag.

**4. Live demo (60 to 90 seconds)**
- Map → launch to the Moon → **Forecast panel: read the real CME speed out loud, pick the right answer** → walk and jump → scan one discovery → card.
- Point at the countdown under the compass ("that is my forecast"), trigger the storm, run to shelter. After All clear, Bip shows distance ÷ speed and "Good forecast +300".
- Real Sun must be OFF for the panel (title screen button). Before the demo, press Play once with Wi-Fi so the CMEs are saved. If the venue has no internet and no CME is saved, the panel is skipped; do not use the `cme` dev command on stage, because it is labelled TEST.
- Return to base → quiz → mission report with stars.
- Backup: the 30-second video, in case the laptop or the network fails. Test the venue Wi-Fi first; if DONKI is unreachable the tag will read "saved data", and we say that out loud.

**5. Team and what is next**
- Huseyn: gameplay. Seymur: worlds and visuals. Jafar: UI, content and pitch.
- Built in Unity; the whole game is generated from code, including sound and music.
- Code and text were written with Claude (AI); we checked the facts against the sources.
- Next: more worlds, more DONKI events (geomagnetic storms, solar particles), [Azerbaijani language].
- **Next: the classroom link.** A school does not need a new system to use the game. The student presses "Send to teacher" on the mission report, types a name and a class code, and the report (discoveries, stars, quiz, dose, rescues) goes to the teacher. The teacher page shows the class in one table and suggests a mark on the Lithuanian 10-point scale (quiz 40%, discoveries 30%, low dose 20%, no rescues 10%). The teacher decides the grade.
- What is real today: the student panel is in the game and `classroom/teacher.html` opens in any browser, with the suggested mark. There is no server yet, so the report travels by copy and paste, and the first rows are samples (marked "sample"). Say this out loud. Next step: sign-in with school accounts, then the mark goes into the e-diary the school already uses (TAMO, Mano Dienynas, EDUKA; these are private companies, not government systems).
- The teacher page is a demo concept. It follows the public look of Lithuanian government sites (smsm.lrv.lt) but is not an official page, and we have not talked to the ministry, NŠA or the e-diary companies. Do not say or imply otherwise. The topic list on the page is not yet mapped to exact lines of the Bendrosios programos.
- Picture: the student panel next to the teacher table.

## 30-second video script

Clips come from Seymur. Record at 1920×1080, sound on, no editor UI. Times are targets.

| Time | Picture | Text on screen / voice |
| --- | --- | --- |
| 0–3 s | Title screen, slow orbit around the astronaut and Bip | "What does it feel like to walk on another world?" |
| 3–7 s | Solar system map, pick the Moon, press Launch | "Four real worlds. Real gravity." |
| 7–11 s | Rocket travel, then the landing fade-in on the Moon | "384,400 km. Radio delay: 1.3 seconds." |
| 11–15 s | Walk, one long Moon jump, the compass dot, the scan ring filling | "Find 24 real discoveries." |
| 15–20 s | Discovery card: animation playing, the real number and the source line | "Every card: a real number and its NASA or ESA source." |
| 20–26 s | Moon storm: orange banner, the line "Real flare: M3.5 … (NASA DONKI)" with the LIVE NASA DATA tag, run into the cave, "You are sheltered" | "This storm is real. Today's solar flare, live from NASA DONKI." |
| 26–30 s | Mission report with three stars, then the game name | "SolSurvivor. Explore. Learn. Get home." |

Clips to ask Seymur for: title orbit, map and launch, travel and landing, a Moon jump plus a scan, one card (the Moon pit or ice card reads well), the storm from warning to shelter, a three-star report.

## Space Apps form text

**Project name:** SolSurvivor

**High-level summary (about 100 words)**

SolSurvivor is a 3D exploration game that lets children feel real space science instead of reading it. A junior astronaut and the robot Bip walk on the Moon, Mars, Europa and Titan under each world's real gravity, and scan 24 discoveries. Each discovery opens a card with a short animation, one real number and its NASA or ESA source. Oxygen, power and radiation make the player plan every trip. On the Moon, children become space weather forecasters: they take a real coronal mass ejection fetched live from NASA's DONKI database, work out from its measured speed when it will arrive, and bet their walk on that forecast.

**Detailed project description**

What it does. The player picks a world on a solar system map, flies there, and explores on foot with a jetpack (wings on Titan). A compass points to the nearest discovery. Scanning it opens a card that explains the science with a short animation, shows one real number, and names the source. Science points, combos, a "perfect scan" timing bonus and three bonus goals per world reward careful play. A visit ends at the base with a quiz of up to three questions and a mission report with up to three stars.

How it teaches. The numbers are not decoration: they are the rules. Gravity is each world's real value, so jumps differ. Oxygen runs down faster when you run. Radiation dose climbs outside shelter, and a shield vest lowers it but slows you down. On Mars a dust storm dims the Sun and solar power refills slowly. Children learn by making the trade-offs real explorers make. With Scan-to-Survive, each discovery also changes the rules: the LRO pit becomes a pinned storm shelter, polar ice and MOXIE make oxygen at a power cost, and Europa Clipper's vault becomes armour. Every visit writes one line of NGSS learning evidence (MS-PS4-2, MS-ETS1-1, MS-ESS1-2) to a local file for teachers.

Forecaster. On landing, Bip shows the fastest CME that DONKI recorded in the last 30 days: when it left the Sun and its measured speed. The child picks how long it needs to cross 150 million km (three choices; a tip gives the distance it covers per hour). That answer becomes the countdown on screen, but the storm arrives at the real time, distance ÷ speed. A forecast that is too late leaves only 6 seconds to reach shelter, and one that is too early wastes exploring time. After the storm Bip shows the calculation, and the guess and the true value go into the teachers' NGSS log.

Live space weather. At start-up the game requests the last 30 days from NASA DONKI and keeps the strongest solar flare. Its class scales the Moon storm's radiation and the warning time, and the warning shows the real event and date with a "LIVE NASA DATA" tag. Bip explains what flare classes mean. If there is no internet the game uses the last saved event, or a built-in real one (the X9.0 flare of 3 October 2024), and labels it "saved data". During a storm a shelter panel points to the nearest base or cave and shows how much dose the shield saved. A "Real Sun" option replays every eruption of the last month with the real time between them (one real day = 20 seconds).

How it is built. Unity 6 (URP), C#. Everything is generated from code at run time: terrain, models, textures, interface, sound effects and music. The only imported assets are the open-source Nunito font and NASA's star map. The rocket launch is modelled on NASA's Artemis I. It runs with keyboard, gamepad and touch.

**Space agency data used**

- NASA DONKI (Space Weather Database Of Notifications, Knowledge, Information), via api.nasa.gov: solar flares and coronal mass ejections (start time and measured speed) fetched live.
- NASA Planetary Fact Sheets (Moon, Mars, Jupiter and Saturn systems): gravity, distances, temperatures, day lengths.
- NASA Lunar Reconnaissance Orbiter: temperatures in lunar pits. NASA/JPL: water ice at the lunar poles.
- NASA/JPL Mars 2020: Perseverance (Jezero lake delta), MOXIE (oxygen from CO₂), Ingenuity (72 flights).
- NASA Juno and Europa Clipper: Europa's ice shell, ocean, radiation and oxygen production.
- NASA/ESA/ASI Cassini–Huygens: Titan's seas (Cassini radar) and ESA's Huygens landing, 14 January 2005.
- NASA/JHU APL Dragonfly: flight on Titan.
- NASA/Goddard Scientific Visualization Studio, Deep Star Maps 2020 (svs.gsfc.nasa.gov/4851; Hipparcos-2, Tycho-2, Gaia DR2 — Gaia: ESA/Gaia/DPAC): the night sky on the Moon and Europa.
- NASA Artemis I (SLS on Mobile Launcher 1, Launch Complex 39B): reference for the rocket launch. [Seymur: confirm the exact source.]

**Hackathon journey**

[Adjust after the organisers answer.] We want to be clear about what was made when. An early prototype of this game existed before the hackathon. During the event we [moved it into this repository, added the live NASA DONKI solar storm, a first-time tutorial, specific sources on every card, music, touch-control fixes, and reworked the worlds and the interface]. The commit history in our repository shows what was added on which day.

**Use of Artificial Intelligence**

We used Claude (Anthropic) to write the game's code and its text, including the discovery cards and this description. Team members directed the work, reviewed it and tested the game. We checked the facts and numbers on the cards against the NASA and ESA sources named on each card. No AI-generated images, video or audio files are in the project: models, textures, sound and music are produced by the game's own code. The game does not use the NASA logo, flags or mission insignia.

**References**

- NASA DONKI: https://kauai.ccmc.gsfc.nasa.gov/DONKI/ and https://api.nasa.gov
- NASA Planetary Fact Sheets: https://nssdc.gsfc.nasa.gov/planetary/factsheet/
- Unity 6 (game engine), Nunito font (SIL Open Font License)
- Claude (Anthropic), used as described above
- [Add the page for each card source before submitting; the list is in `Data.cs`.]
