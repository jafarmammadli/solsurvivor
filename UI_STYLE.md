# SolSurvivor UI profile: "Chunky Toy"

Every screen, HUD element and new piece of UI must match this page. In code, the profile is `Assets/AstroScout/Scripts/UI/Theme.cs` (tokens + the `Chunky` effect) and the component helpers in `UIKit.cs`. **If it is not in Theme, it should not be on screen.**

## The idea in one line
Solid, flat, toy-like shapes with a **thick ink outline**, a **hard drop shadow** and a **darker lip under every button**, so the UI reads clearly over any 3D scene and feels friendly for kids.

| We take from | What |
|---|---|
| Astroneer | Solid flat colour, colour-coded resources, icons instead of words |
| Splatoon / Brawl Stars | Thick outlines, button lip that presses down, pop-in animation, heavy type |
| Super Mario Odyssey | HUD only in the corners, dialogue at the bottom centre, centre of the screen kept clear |
| Subnautica | One clear vital that pulses when low, no extra text |
| Angry Birds / Cut the Rope | The results screen leads with big stars |

## Colour tokens (`Theme.*`)
| Token | Hex | Use |
|---|---|---|
| `Ink` | `#0b1026` | Outlines, shadows, text on light or bright fills |
| `Panel` | `#1b2350` | Default surface. **Opaque, never glass** |
| `PanelHi` | `#2b377a` | Secondary buttons, striped rows |
| `PanelLo` | `#121836` | Wells: meter tracks, empty stars and pips, locked items |
| `Stage` | `#081028` | The discovery card's animation stage |
| `Paper` | `#f6f2e7` | Light surfaces: Bip, the real-number box, key caps, the lesson box |
| `Text` / `TextDim` / `TextOff` | `#ffffff` / `#aab6e0` / `#5d6896` | Text on dark: main, secondary, not yet found |
| `Primary` | `#ffd166` | **The one main action per screen**, rewards, stars |
| `Brand` | `#4cc9f0` | Scan, O2, info, links |
| `Good` | `#5ddc8a` | Success, live data, radiation OK |
| `Warn` | `#ff9f43` | Warnings (storm coming, power low) |
| `Danger` | `#ff5d5d` | Danger (go home now, wrong answer, mission failed) |
| `Scrim` | `Ink` at 78% | Behind every modal |

World accents (Moon cyan, Mars orange, Europa ice, Titan amber) live in `Data.cs`. They are only used for the card tag, the card's Continue button, journal headers and compass markers.

**Rule: on any bright fill (Primary, Brand, Good, Warn, Danger, Paper), the text is `Ink`. On dark fills, the text is `Text`.**

## Shape and space
- Outline: 4 px Ink (3 px on pills, tracks and chips). Text over the 3D world gets a 2.5 px outline (`UI.Shade`).
- Drop shadow: 6 px straight down, Ink at 50%.
- Button lip: 8 px (6 px on buttons under 80 px tall), the face colour × 0.68. Pressing sinks the face onto the lip.
- Radius: 20 for panels and buttons, 12 for inner boxes and chips, full pill for tags.
- Spacing: an 8-point grid (`S1`..`S6` = 8, 16, 24, 32, 48). The HUD keeps a 32 px margin from the screen edge.
- Focus (keyboard or pad): the button outline turns white.

## Type (Nunito only, `TextStyle`)
| Style | Font | Size | Use |
|---|---|---|---|
| Display | Black | 124 | The logo only (cyan extrusion, 6 px outline) |
| H1 | Black | 60 | Screen titles |
| H2 | Black | 40 | Section headers, alerts |
| Body | Bold | 30 | Sentences (line spacing 1.12) |
| Small | SemiBold | 24 | Labels, hints, credits |
| Tag | Black | 22 | Pills |
| Number | Black | 38 | Counts and real numbers |

## Components (use these, never raw `Image` + colour)
| Helper | What it makes |
|---|---|
| `UI.Surface(parent, name, PanelStyle.Card/Paper/Inset/Flat, …)` | A panel. Card is navy with outline and shadow; Paper is light; Inset is a dark well; Flat is a plain row |
| `UI.Btn(parent, name, label, BtnStyle.Primary/Secondary/Ghost/Good/Danger/Brand/Accent, …)` | A chunky button. Icon and label are centred together, and long labels shrink to fit |
| `UI.SetBtnColor(btn, style)` | Recolours a button after build (quiz answers, vest toggle) |
| `UI.AlignLeft(btn)` | List-item buttons (journal) |
| `UI.Label(parent, name, text, TextStyle, colour, …, onWorld)` | Text in the type scale. `onWorld: true` adds the outline |
| `UI.Pill(…)` / `UI.FitPill(…)` | Tags and chips that size to their text |
| `UI.Track(…)` / `UI.SetFill(fill, k)` | Meter and progress bars |
| `UI.IconChip(…)` | A square coloured chip holding an icon |
| `UI.Scrim(root)` + `PopIn` | Modal backdrop, and the 0.22 s back-ease pop |
| `UI.Chunk(graphic, outline, lip, drop)` | The look on anything else (icons and circles keep their silhouette) |

## HUD zone map (1920×1080 reference, 32 px margin)
```
┌───────────────────────────────────────────────────────────────┐
│ [O2]▬▬▬▬ 92%        ( compass strip )          [II] [★ 1/6]   │
│ [⚡]▬▬▬▬ 97%        ( Shelter · 36 m )               ●●○○○○   │
│ [☢]▬▬▬▬  7%   [ STORM! Take shelter!            ]             │
│               [ Real flare X5.0 · 5 Nov  (LIVE)  ]            │
│                                                               │
│                      centre stays clear                       │
│                     (scan ring only)                          │
│                                                               │
│                     [E] SCAN: Crater                          │
│ [WASD] move     (●) Bip: "Let's find 6 discoveries!"          │
│ [Space] jump                                                  │
└───────────────────────────────────────────────────────────────┘
```
- **Top-left: vitals.** Icon chip, track, then the number outside the track. Low: the bar pulses at 2 Hz and the chip takes the warning colour.
- **Top-centre: compass, plus a distance pill.** The pill turns `Danger` for "return to base" and `Warn` for "find shelter".
- **Under the compass: one alert slot.** The banner (Warn / Danger / Good) with the NASA flare strip tucked under it. Nothing else goes there.
- **Top-right: pause and discoveries.**
- **Bottom-centre: Bip.** On narrow screens with touch controls, Bip lifts above the controls.
- **Bottom-left:** key caps (desktop) or the joystick (touch). **Bottom-right:** jump and scan (touch). Vest and Finish sit above Bip.

## Do / don't
- Do: one `Primary` button per screen. Everything else is Secondary or Ghost.
- Do: icons first, short words. Kids scan, they do not read.
- Do: opaque panels. Don't: translucent `new Color(1,1,1,0.14f)` "glass" buttons.
- Don't: put text inside a bright meter fill, or stack more than one bar in the screen centre.
- Don't: write colour literals in `Scripts/UI`. Add a token to `Theme.cs` if you really need a new one. Explainer art in `Explainers.cs` / `A2` is exempt.

## Check before you commit
```sh
grep -n "new Color(" Assets/AstroScout/Scripts/UI/{HUD,Screens,CardUI}.cs   # only the fade (dynamic) and A2 art should show
```
Then take screenshots through DevBridge (`title`, `map`, `select moon`, `world moon`, `storm`, `set o2 10`, `card 0`, `pause`, `summary`, `journal`, `touch on`) and compare them against this page.
