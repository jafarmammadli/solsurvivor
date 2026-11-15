# SolSurvivor

Team: Yaxsi oglanlar qrupu · NASA Space Apps Challenge 2026

A 3D exploration game for kids. A junior astronaut and the robot Bip walk on the Moon, Mars, Europa and Titan, find 24 real discoveries, and have to get back to base before the oxygen runs out. The Moon's solar storm is driven by a **real solar flare fetched live from NASA DONKI**.

## For the judges

### What the game is

- Four worlds you can walk on: the Moon, Mars (Jezero crater), Europa and Titan. Each one uses its real gravity, so a jump on the Moon really is six times higher than on Earth.
- 24 discoveries. Scan one and you get a card: a short animation that explains it, one real number, and the source it came from.
- Mission pressure that teaches planning: oxygen, power and radiation dose. Go far and you find more, but you must return to base in time. Bip carries you back if you run out, but the third rescue ends the mission.
- **Forecaster: predict a real solar storm.** When you land on the Moon, Bip shows the fastest CME (a cloud of solar plasma) that NASA DONKI recorded in the last 30 days, with its real speed and date, and asks how long it takes to cross the 150 million km to you. Your answer becomes the countdown under the compass. The storm then arrives at the real time, distance ÷ speed. If you guessed too late you get only 6 seconds of warning; if you guessed too early you wait in the shelter for nothing. After the storm, Bip shows the maths. A forecast within 25% scores a bonus.
- Each world has its own hazard: solar storms on the Moon, dust storms on Mars, Jupiter's radiation on Europa, cold and methane rain on Titan.
- Science points with combos, a "perfect scan" timing bonus, and three bonus goals per world (for example "Ride out a storm in shelter").
- A shelter panel during storms shows the nearest base or cave and how much dose the shield saved you.
- **Scan-to-Survive:** a discovery is also a survival tool. Scanning it helps you right away and unlocks a suit mod that stays for every later visit. Press E away from the base (or tap the tool button) to use it:

  | World | Scan | You get |
  | --- | --- | --- |
  | Moon | LRO pit | The cave is pinned on the storm compass. Inside, the heater and lamp barely drain (the pit floor stays near +17 °C) |
  | Moon | Polar ice | +25 oxygen. In the dark crater, press E to melt ice into oxygen (costs power, 20 s cooldown) |
  | Moon | Moon dust | Regolith shield: halves radiation, drains power |
  | Mars | MOXIE | +20 oxygen. Mini-MOXIE turns power into oxygen, slower in a dust storm |
  | Mars | Ingenuity | +15 power. The jetpack uses less power |
  | Europa | Radiation vault | Vault armor: halves radiation anywhere, but slower and drains power |
  | Europa | Ice borehole (Juno) | The brown cracks become radiation-quiet spots |
  | Titan | Huygens pebbles | +15 power. The heater uses less power |
  | Titan | Glide (Dragonfly) | The wings sink slower |

  The mission report lists your suit mods and the strongest real flare you have ridden out in shelter.
- For teachers: every visit appends one line of JSON to `ngss_telemetry/<date>.jsonl` in the game's data folder (`Application.persistentDataPath`). It records the survival decisions behind MS-PS4-2 (shielding), MS-ETS1-1 (trading power for oxygen or protection) and MS-ESS1-2 (real gravity), for example seconds spent in shelter during a storm, oxygen made with MOXIE and ice melted, and the child's CME arrival forecast next to the real distance ÷ speed answer.
- The trip starts with a rocket launch modelled on NASA's Artemis I (SLS on Mobile Launcher 1 at pad 39B).
- A quiz of up to three questions and a three-star mission report at the end of every visit.

### How to play

Open the project in **Unity 6000.3.22f1** (Unity 6.3 LTS, URP), open any scene and press **Play**. The whole game builds itself from code; there are no prefabs to set up.

| | Keyboard | Phone |
| --- | --- | --- |
| Move | WASD or arrows, Shift to run | Drag on the left side of the screen |
| Jump / jetpack | Space, hold in the air for the jetpack (glide on Titan) | Jump button, hold for the jetpack |
| Scan a discovery | E | SCAN button |
| Suit mod on/off, melt ice | E away from the base | Tool button |
| Camera | Q / R or right mouse drag, wheel to zoom | Drag the screen, pinch to zoom |
| Pause | Esc | Pause button |

A gamepad works too. The first mission has a four-step tutorial.

### Real NASA and ESA data

**Live: NASA DONKI space weather.** When the game starts it asks NASA's DONKI database (`api.nasa.gov/DONKI`) for the last 30 days and keeps the strongest solar flare: its class (for example M3.5) and its date. If DONKI's flare list is unavailable it reads the flare class from DONKI's CME records, and failing that uses the fastest CME. That event drives the Moon's solar storm:

- the flare class sets the storm's radiation (about 5 times normal for a weak flare, up to 10 times for a strong X-class flare) and how much warning you get;
- the storm warning shows the event, for example "Real flare: M3.5 on 5 Nov 2026 (NASA DONKI)", with a "LIVE NASA DATA" tag;
- Bip explains what flare classes mean (A, B, C, M, X, each ten times stronger than the one before).

The game also keeps every CME from that window with its speed (DONKI's most accurate analysis) for the Forecaster, saved for offline use. Until one online run has saved CMEs, the Moon has no forecast panel and the storm comes at a random time as before.

**Real Sun option.** Turn it on (no forecast panel in this mode) and storms follow the Sun itself: every eruption from the last month, replayed with the real time between them (one real day = 20 seconds of mission).

The game never waits for the network. Offline it uses the last result it saved, and on a first run with no internet a built-in real event (the X9.0 flare of 3 October 2024). The tag then reads "saved data".

**On the cards.** Every discovery card names its source. The numbers come from:

- NASA Planetary, Moon, Mars, Jupiter and Saturn fact sheets (gravity, distances, temperatures, day lengths)
- NASA Lunar Reconnaissance Orbiter (temperatures inside Moon pits) and NASA/JPL (ice at the Moon's poles)
- NASA/JPL Perseverance, Ingenuity and MOXIE (Jezero's ancient lake, 72 helicopter flights, 122 g of oxygen made from Martian air)
- NASA Europa Clipper and Juno (ice shell, ocean, radiation vault, oxygen production)
- NASA/ESA Cassini radar and ESA's Huygens landing on Titan (methane seas, the 2005 landing)
- NASA/JHU APL Dragonfly (flying on Titan)

**In the sky.** The night sky on the Moon and Europa is NASA's real star map: *Deep Star Maps 2020*, NASA/Goddard Scientific Visualization Studio (https://svs.gsfc.nasa.gov/4851), from the Hipparcos-2, Tycho-2 and Gaia DR2 catalogs (Gaia: ESA/Gaia/DPAC).

### Team

| | Part |
| --- | --- |
| Huseyn | Gameplay: mission rules, player, save, the DONKI fetch |
| Seymur | Worlds and visuals: terrain, skies, effects, map, rocket travel |
| Jafar | UI, content and pitch: HUD, cards, explainers, sound, texts |

### Use of Artificial Intelligence

The code and the in-game text were written with Claude (Anthropic's AI assistant), directed and reviewed by the team. We checked the facts and numbers on the cards against the NASA and ESA sources named on each card. No AI-generated images, video or audio files are used: all models, textures, sounds and music are generated by the game's own code at run time, apart from NASA's star map image. The game does not use the NASA logo or any agency insignia.

Font: Nunito (SIL Open Font License), see `Assets/AstroScout/Resources/Fonts/Nunito_OFL.txt`.

## For the team

- Plan and file ownership: `PLAN.md`. Pitch material (slides, video script, form text): `PITCH.md`.
- Azerbaijani notes: `Assets/AstroScout/README_AZ.md`.

### NASA API (DONKI)

- Key: `7Njwz7HqdDLggmthbFPg7PqzwNC7DGjWpwP8fqcj` (or `DEMO_KEY`, which allows very few requests per hour)
- Example: `https://api.nasa.gov/DONKI/CME?startDate=2026-10-15&endDate=2026-11-14&api_key=KEY`
- The `FLR` endpoint has returned 404 since November 2026, so the game falls back to `CME` records.
- Docs: https://api.nasa.gov (DONKI section)
