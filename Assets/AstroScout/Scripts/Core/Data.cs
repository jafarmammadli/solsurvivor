using UnityEngine;

namespace AstroScout
{
    public enum Hazard { SolarStorm, DustStorm, Radiation, Cold }

    public class DiscoveryDef
    {
        public string kind;        // what it is (also selects the 3D model and the animation)
        public Vector2 pos;        // x,z in the world (ignored for auto discoveries)
        public bool auto;          // found by doing something (jump / glide), not by scanning
        public string label;            // short name for the compass
        public string title, text, data, source;
        public string bipFound;         // what Bip says right after the card closes
        public string[] steps;          // the explainer's 3 beats, shown as numbered chips under the animation
        // Scan-to-Survive: what the find does for you right now, and the suit mod it unlocks for good (Loc "mod_<k>", "modgot_<k>")
        public float o2Gain, powGain;
        public string mod;
    }

    public class WorldDef
    {
        public string id;
        public string name, site, intro;
        public int seed;
        public Color accent;
        public float gravity;             // m/s^2 (real value)
        public float o2Drain = 1f, heater, radRate;
        public Hazard hazard;
        // look
        public Color skyTop, skyHorizon, skyBottom, skyGlow;
        public float glowStrength, skyExp;
        public float glowExp = 5f, glowMix;         // sun glow falloff; 0 = adds light, 1 = tints the sky (Mars blue aureole)
        public Color hazeColor; public float haze;  // horizon haze band (0 = none)
        public float sunDeg = 0.53f;                // real angular size of the Sun from this world, degrees
        public Color sunColor; public float sunIntensity, sunElev, sunAz;
        public Color ambSky, ambEquator, ambGround;
        public bool fog; public Color fogColor; public float fogStart, fogEnd;
        public bool stars;
        // real star map (Resources/Sky/starmap_2020, NASA SVS): brightness (0 = random procedural stars instead),
        // and which part of the celestial sphere is overhead (zenith RA/Dec, degrees) plus a turn around the zenith
        public float starMap, zenithRA, zenithDec, skySpin;
        public Color ground, groundDark, groundLight, rock;
        public float groundSmooth;
        // facts
        public string temp, day, trip, radio, distance;
        public string gravityTxt;
        public DiscoveryDef[] disc;
        // rules (read these instead of checking the world id in code)
        public bool glide;                          // wings instead of a jetpack
        public bool noPrints;                       // ground doesn't keep footprints
        public bool hazeLamp;                       // lamp always on in thick haze, costs no power
        public float radioMin, radioMax;            // one-way radio delay in minutes (0 = seconds, see radio text)
        public string ambient = "hum"; public float ambientVol = 0.12f;
        public float travelSize = 34f;              // target planet size in the travel scene
        public float starDose;                      // star 3: dose under this; 0 = never run out of power
        public string tip, lesson;                       // extra Bip line at start, lesson in the report
        public string[] goals;                      // 3 bonus goals (keys, see Mission.Goal / Loc "goal_<key>")
        public string shelterFact, caveFact;        // real line on the shelter panel (base / cave)
        public string tool;                         // the suit mod you can switch on/off here (a "mod" of one of this world's discoveries), or null
    }

    public class PlanetInfo
    {
        public string id; public string name, blurb, why;
        public float gravity; public string temp, day, sunlight; public string moons;
        public string worldId;      // set when you can land
        public Color color; public float size, orbit, angle;
        public string parent;       // for moons
        public string source;
    }

    public static class Data
    {
        public static WorldDef Get(string id)
        {
            foreach (var w in Worlds) if (w.id == id) return w;
            return Worlds[0];
        }

        public static readonly WorldDef[] Worlds =
        {
            // ======================================================== MOON
            new WorldDef
            {
                id = "moon", seed = 11, accent = Gfx.Hex("#4cc9f0"),
                name = "The Moon", site = "South pole",
                intro = "Welcome to the Moon's south pole! The Sun always stays low here, so shadows are very long. Let's find 6 discoveries! Watch your oxygen and power — we refill at the base.",
                gravity = 1.62f, gravityTxt = "1.6 m/s²",
                o2Drain = 0.95f, heater = 0.12f, radRate = 0.12f, hazard = Hazard.SolarStorm,   // balance 14 Nov: easy apart from the storm
                // No air: black sky even in daylight, no glow around the Sun (NASA LRO/Apollo imagery).
                skyTop = new Color(0.002f, 0.002f, 0.003f), skyHorizon = new Color(0.004f, 0.004f, 0.005f), skyBottom = new Color(0.002f, 0.002f, 0.003f),
                skyGlow = new Color(0.9f, 0.88f, 0.8f), glowStrength = 0f, skyExp = 0.5f,
                // South pole: the Sun never rises more than ~1.5° + distance from the pole (Artemis sites 84-89°S -> <= ~7°).
                sunColor = Gfx.Hex("#fffaf2"), sunIntensity = 2.1f, sunElev = 7f, sunAz = 160f, sunDeg = 0.53f,   // az 160: clear of the big hill at (100,-80), which hid the 7° Sun from the base
                // No sky light: shadows are lit only by sunlit regolith around them (ground bounce), plus faint earthshine.
                ambSky = new Color(0.05f, 0.055f, 0.07f), ambEquator = new Color(0.08f, 0.08f, 0.085f), ambGround = new Color(0.07f, 0.068f, 0.065f),
                fog = false, stars = true,
                // Moon south pole: the zenith is the Moon's south pole, ~1.5° from the south ecliptic pole (RA 6h, Dec −66.6°)
                starMap = 1.2f, zenithRA = 90f, zenithDec = -66.6f, skySpin = 0f,
                ground = Gfx.Hex("#8b8d93"), groundDark = Gfx.Hex("#4d4f56"), groundLight = Gfx.Hex("#b9bbc0"), rock = Gfx.Hex("#77797f"), groundSmooth = 0.05f,
                temp = "Day +127 °C, night −173 °C",
                day = "29.5 Earth days",
                trip = "≈ 3 days",
                radio = "1.3 seconds",
                distance = "384,400 km",
                travelSize = 40f, starDose = 40f,
                lesson = "Lesson: shelter stops radiation during a storm, but you lose exploring time.",
                goals = new[] { "storm_shelter", "all_no_rescue", "fast" }, tool = "shield",
                shelterFact = "Real: NASA's Artemis plans cover Moon habitats with a few metres of soil (regolith) to block radiation.",
                caveFact = "Real: NASA's LRO photographed a 100 m pit in Mare Tranquillitatis. In 2024 radar showed it opens into a cave: a natural storm shelter.",
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", steps = new[] { "Same push", "Weaker pull", "Higher jump" }, auto = true, label = "Jump!",
                        title = "Low gravity on the Moon",
                        text = "The Moon's gravity is 6 times weaker than Earth's. The same push sends you 6 times higher, and you float down slowly.",
                        data = "1.6 m/s²  ·  Earth: 9.8 m/s²",
                        source = "NASA Moon Fact Sheet",
                        bipFound = "Super jump! Now try the jetpack: hold Space in the air. But it eats power!" },
                    new DiscoveryDef { kind = "antenna", steps = new[] { "Radio sent", "Light-speed trip", "Wait for reply" }, pos = new Vector2(30, 50), label = "Antenna",
                        title = "A radio message to Earth",
                        text = "Radio waves travel at the speed of light. A message from the Moon reaches Earth in just 1.3 seconds — so you can almost chat live with people on Earth.",
                        data = "384,400 km  →  1.3 s",
                        source = "NASA Moon Fact Sheet (Earth–Moon distance)",
                        bipFound = "On Mars a reply can take up to 44 minutes. You'll see!" },
                    new DiscoveryDef { kind = "ice", o2Gain = 25f, mod = "ice", steps = new[] { "Low Sun", "Crater in shadow", "Ice stays frozen" }, pos = new Vector2(-62, 28), label = "Shadowed crater",
                        title = "Ice in eternal shadow",
                        text = "The Moon's axis is barely tilted, so sunlight never reaches the floors of some polar craters. It never gets warmer than −157 °C there, so water ice survives. Ice can become water, oxygen to breathe and rocket fuel.",
                        data = "colder than −157 °C",
                        source = "NASA/JPL: Ice at the Moon's poles (2018)",
                        bipFound = "The helmet lamp uses power in the dark. Let's not stay too long!" },
                    new DiscoveryDef { kind = "pit", powGain = 10f, mod = "pin", steps = new[] { "Hot day, cold night", "Inside: +17 °C", "Rock blocks radiation" }, pos = new Vector2(60, -26), label = "Cave",
                        title = "A Moon pit — a natural shelter",
                        text = "Moon days reach +127 °C and nights −173 °C. But the shaded floors of some pits stay near +17 °C all the time. The rock also blocks radiation — future astronauts might live in places like this.",
                        data = "+17 °C  ·  more than 200 pits",
                        source = "NASA LRO: Temperatures in Moon pits (2022)",
                        bipFound = "Remember: if a solar storm comes, run to this cave or to the base!" },
                    new DiscoveryDef { kind = "dust", mod = "shield", steps = new[] { "Earth sand: round", "Moon dust: sharp", "No wind or water" }, pos = new Vector2(-28, -58), label = "Dust sample",
                        title = "Moon dust is sharp as glass",
                        text = "There is no wind or water on the Moon, so dust grains never get smoothed — they stay sharp like tiny bits of glass. This dust wore down Apollo astronauts' boots and clung to their gear.",
                        data = "Wind: none  ·  Water: none",
                        source = "NASA Science: Moon dust and Apollo",
                        bipFound = "Don't forget to dust off before entering the base!" },
                    new DiscoveryDef { kind = "crater", steps = new[] { "No air", "Rocks hit", "Craters stay" }, pos = new Vector2(78, 46), label = "Fresh crater",
                        title = "Why so many craters?",
                        text = "On Earth, small space rocks burn up in the air as shooting stars. The Moon has no air, so every rock hits the ground and makes a crater. With no wind, marks last for millions of years — your footprints too!",
                        data = "Air pressure: ≈ 0",
                        source = "NASA Moon Fact Sheet",
                        bipFound = "Look behind you — your footprints are still there!" },
                }
            },

            // ======================================================== MARS
            new WorldDef
            {
                id = "mars", seed = 23, accent = Gfx.Hex("#ff7a45"),
                name = "Mars", site = "Jezero crater",
                intro = "Mars, Jezero crater! A lake was here billions of years ago. The air is very thin and mostly carbon dioxide. Let's look for ancient clues!",
                gravity = 3.71f, gravityTxt = "3.7 m/s²",
                o2Drain = 1f, heater = 0.1f, radRate = 0.06f, hazard = Hazard.DustStorm,
                skyTop = Gfx.Hex("#b07850"), skyHorizon = Gfx.Hex("#e0b48a"), skyBottom = Gfx.Hex("#9a6a4a"),
                // Daytime sky is butterscotch from suspended dust, but blue-grey around the Sun (dust scatters blue forward).
                skyGlow = Gfx.Hex("#a9bfd8"), glowStrength = 0.85f, skyExp = 0.7f, glowExp = 22f, glowMix = 0.8f,
                hazeColor = Gfx.Hex("#e9c7a2"), haze = 0.5f,
                // Mars is 1.52 AU out: the Sun looks ~2/3 as wide (0.35°) and whiter through the dust.
                sunColor = Gfx.Hex("#fff0e0"), sunIntensity = 1.45f, sunElev = 32f, sunAz = 120f, sunDeg = 0.35f,
                ambSky = Gfx.Hex("#a67c5c"), ambEquator = Gfx.Hex("#8a5c40"), ambGround = Gfx.Hex("#4a3022"),
                fog = true, fogColor = Gfx.Hex("#d6a57c"), fogStart = 60f, fogEnd = 320f, stars = false,
                ground = Gfx.Hex("#b0643c"), groundDark = Gfx.Hex("#6e3a22"), groundLight = Gfx.Hex("#d39a6a"), rock = Gfx.Hex("#7a4630"), groundSmooth = 0.08f,
                temp = "Average −65 °C",
                day = "≈ 24 hours 40 minutes",
                trip = "≈ 7 months (Perseverance: 203 days)",
                radio = "3–22 minutes",
                distance = "55–401 million km",
                radioMin = 3, radioMax = 22, ambient = "wind", ambientVol = 0.25f, travelSize = 60f, starDose = 25f,
                lesson = "Lesson: dust storms cut solar power — plan your energy.",
                goals = new[] { "devil", "all_no_rescue", "fast" }, tool = "moxie",
                shelterFact = "Real: Curiosity's RAD instrument measured about 0.7 mSv a day on Mars. Soil piled on a habitat cuts that a lot.",
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", steps = new[] { "Same push", "Weaker pull", "Higher jump" }, auto = true, label = "Jump!",
                        title = "Gravity on Mars",
                        text = "Mars has about 38% of Earth's gravity. Here you jump 2.6 times higher than on Earth. On the Moon it was 6 times higher!",
                        data = "3.7 m/s²  ·  Earth: 9.8 m/s²",
                        source = "NASA Mars Fact Sheet",
                        bipFound = "On Mars the jetpack uses more power than on the Moon — gravity is stronger." },
                    new DiscoveryDef { kind = "antenna", steps = new[] { "Radio sent", "Light-speed trip", "Wait for reply" }, pos = new Vector2(34, -46), label = "Antenna",
                        title = "Talking to Mars is slow",
                        text = "Mars is very far from Earth: a radio message takes 3 to 22 minutes. Say \"hello\" and you may wait up to 44 minutes for the reply! That's why rovers and astronauts must make many decisions on their own.",
                        data = "3–22 minutes (one way)",
                        source = "NASA Mars Fact Sheet (distance)",
                        bipFound = "Good thing I can think for myself! Beep-beep!" },
                    new DiscoveryDef { kind = "rust", steps = new[] { "Iron in rock", "Meets oxygen", "Red rust" }, pos = new Vector2(-50, -36), label = "Red rock",
                        title = "Why is Mars red?",
                        text = "Mars rocks, soil and dust contain iron. That iron has rusted — just like rust on an old bicycle. The rusty dust makes the whole planet look red.",
                        data = "Iron + oxygen → rust",
                        source = "NASA Mars Facts",
                        bipFound = "Your suit is covered in red dust now!" },
                    new DiscoveryDef { kind = "delta", steps = new[] { "River flows in", "Mud builds a delta", "Layers remain" }, pos = new Vector2(-62, 52), label = "Ancient delta",
                        title = "A lake once filled this crater",
                        text = "Billions of years ago a river flowed into this crater and filled a lake 35 km wide. Sand and mud from the river built a layered delta. The Perseverance rover searches these layers for signs of ancient life.",
                        data = "Lake: 35 km wide",
                        source = "NASA/JPL Perseverance: Jezero lake (2023)",
                        bipFound = "Each layer is a page — the history book of Mars!" },
                    new DiscoveryDef { kind = "moxie", o2Gain = 20f, mod = "moxie", steps = new[] { "CO2 air in", "Split it", "Oxygen out" }, pos = new Vector2(10, 16), label = "Oxygen machine",
                        title = "Oxygen from Martian air",
                        text = "Martian air is mostly carbon dioxide (CO₂). The MOXIE device on Perseverance split it to make pure oxygen — 122 grams in total, about what a small dog breathes in 10 hours. Future astronauts could make air and rocket fuel this way.",
                        data = "122 g of oxygen  ·  16 runs",
                        source = "NASA/JPL: MOXIE completes its mission (2023)",
                        bipFound = "Carrying oxygen from Earth is hard — making it on the spot is smart!" },
                    new DiscoveryDef { kind = "heli", powGain = 15f, mod = "rotor", steps = new[] { "Thin air", "Fast blades", "It flies!" }, pos = new Vector2(56, 40), label = "Helicopter",
                        title = "First flight on another planet",
                        text = "A small helicopter called Ingenuity flew 72 times on Mars: more than 128 minutes, 17 km, up to 24 meters high. Mars air is about 100 times thinner than Earth's, so flying was very hard.",
                        data = "72 flights  ·  17 km",
                        source = "NASA/JPL: Ingenuity mission (2024)",
                        bipFound = "I can fly too, but I'm not as famous as the helicopter." },
                }
            },

            // ======================================================== EUROPA
            new WorldDef
            {
                id = "europa", seed = 37, accent = Gfx.Hex("#7fd6ff"),
                name = "Europa", site = "Jupiter's icy moon",
                intro = "Europa — Jupiter's icy moon! Careful: radiation is very strong here. You can wear the shield vest at the base: it protects you, but it's heavy.",
                gravity = 1.31f, gravityTxt = "1.3 m/s²",
                o2Drain = 0.75f, heater = 0.16f, radRate = 1.0f, hazard = Hazard.Radiation,   // balance 14 Nov: radiation is the pressure (no vest: limit in ~100 s)
                // No air (like the Moon): black sky right up to the Sun, no glow around it (Galileo/Juno imagery).
                skyTop = new Color(0.002f, 0.002f, 0.003f), skyHorizon = new Color(0.004f, 0.004f, 0.006f), skyBottom = new Color(0.002f, 0.002f, 0.003f),
                skyGlow = new Color(0.8f, 0.8f, 0.85f), glowStrength = 0f, skyExp = 0.5f,
                sunColor = Gfx.Hex("#f2f4ff"), sunIntensity = 1.25f, sunElev = 30f, sunAz = 40f,
                ambSky = Gfx.Hex("#3a3226"), ambEquator = Gfx.Hex("#262a33"), ambGround = Gfx.Hex("#1a1c22"),
                fog = false, stars = true,
                // Europa: no air, so the full star field; the Milky Way core rides above the spawn view
                starMap = 1.2f, zenithRA = 250f, zenithDec = -10f, skySpin = 0f,
                ground = Gfx.Hex("#e6dfd2"), groundDark = Gfx.Hex("#8a5a3c"), groundLight = Gfx.Hex("#f6f4ee"), rock = Gfx.Hex("#d9e2ea"), groundSmooth = 0.35f,
                temp = "Ice is as hard as rock",
                day = "3.5 Earth days",
                trip = "≈ 5.5 years (Europa Clipper: 2024 → 2030)",
                radio = "33–54 minutes",
                distance = "588–968 million km",
                radioMin = 33, radioMax = 54, starDose = 60f,
                lesson = "Lesson: the shield vest cuts radiation, but it's heavy and uses oxygen faster.",
                goals = new[] { "vault_vest", "low_dose", "fast" }, tool = "armor",
                shelterFact = "Real: Jupiter's radiation is so strong that Europa Clipper keeps its electronics inside a thick metal vault, like this base.",
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", steps = new[] { "Same push", "Weaker pull", "Higher jump" }, auto = true, label = "Jump!",
                        title = "Gravity on Europa",
                        text = "Europa has only 13% of Earth's gravity. Here you jump 7.5 times higher and stay in the air for a long time.",
                        data = "1.3 m/s²  ·  Earth: 9.8 m/s²",
                        source = "NASA Jupiter Satellite Fact Sheet",
                        bipFound = "Floating is fun, but radiation keeps adding up — save time!" },
                    new DiscoveryDef { kind = "antenna", steps = new[] { "Radio sent", "Light-speed trip", "Wait for reply" }, pos = new Vector2(-36, 42), label = "Antenna",
                        title = "Radio from Jupiter",
                        text = "A radio message from Europa takes 33 to 54 minutes to reach Earth. NASA's Europa Clipper will arrive at Jupiter in 2030 and fly past Europa about 50 times.",
                        data = "33–54 minutes",
                        source = "NASA Europa Clipper; NASA Jupiter Fact Sheet",
                        bipFound = "While we wait for a reply, I'll sing a song. Beep-beep-beep..." },
                    new DiscoveryDef { kind = "ocean", mod = "quiet", steps = new[] { "Ice shell", "Salty ocean", "2× Earth's water" }, pos = new Vector2(46, 30), label = "Ice borehole",
                        title = "An ocean under the ice",
                        text = "Under Europa's ice shell there is a huge salty ocean. It may hold twice as much water as all of Earth's oceans! The Juno spacecraft measured the ice to be about 29 km thick in one region.",
                        data = "Ice ≈ 29 km  ·  Ocean 60–150 km deep",
                        source = "NASA Europa Facts; Juno MWR (Levin et al., 2026)",
                        bipFound = "Could there be life in that ocean? That's exactly what scientists want to find out!" },
                    new DiscoveryDef { kind = "cracks", steps = new[] { "Ice cracks", "Salts rise", "Brown lines" }, pos = new Vector2(-50, -28), label = "Cracks",
                        title = "Reddish-brown cracks",
                        text = "Europa's surface is covered in cracks 1–2 km wide and thousands of km long. The brown color may come from salts rising from the ocean. The surface is only 40–90 million years old — very young for a moon!",
                        data = "Cracks 1–2 km wide",
                        source = "NASA Europa Facts",
                        bipFound = "These cracks might be doors between the ocean and the surface." },
                    new DiscoveryDef { kind = "oxygen", steps = new[] { "Radiation hits", "Water splits", "Oxygen made" }, pos = new Vector2(18, -56), label = "Sparkling ice",
                        title = "Radiation makes oxygen",
                        text = "Jupiter's radiation constantly hits Europa's ice and splits water molecules. This makes about 1,000 tons of oxygen every day — enough for a million people to breathe for a day! Some may reach the ocean.",
                        data = "12 kg/s  ·  ≈1,000 tons/day",
                        source = "NASA Juno: Oxygen on Europa (2024)",
                        bipFound = "But this oxygen is very thin — you still need your suit to breathe." },
                    new DiscoveryDef { kind = "vault", mod = "armor", steps = new[] { "Jupiter looks huge", "Strong radiation", "Vault protects" }, pos = new Vector2(64, -34), label = "Radiation vault",
                        title = "Giant Jupiter and strong radiation",
                        text = "Jupiter in the sky looks 24 times wider than the Moon looks from Earth. Its magnetic field is 20,000 times stronger than Earth's and creates very strong radiation. Europa Clipper hides its electronics in a 1 cm thick aluminum \"vault\".",
                        data = "Magnetic field: Earth × 20,000",
                        source = "NASA/JPL Europa Clipper: radiation vault",
                        bipFound = "The shield vest is the same idea: heavy, but it protects you." },
                }
            },

            // ======================================================== TITAN
            new WorldDef
            {
                id = "titan", seed = 53, accent = Gfx.Hex("#ffb347"),
                name = "Titan", site = "Saturn's largest moon",
                intro = "Titan — Saturn's largest moon! The air is thick and orange, and it is very cold: −179 °C. Heaters use a lot of power. Jump and hold Space — you'll glide!",
                gravity = 1.35f, gravityTxt = "1.35 m/s²",
                o2Drain = 0.85f, heater = 0.7f, radRate = 0.01f, hazard = Hazard.Cold,   // balance 14 Nov: the heater is the pressure
                skyTop = Gfx.Hex("#a8612a"), skyHorizon = Gfx.Hex("#d99a55"), skyBottom = Gfx.Hex("#8a5524"),
                skyGlow = Gfx.Hex("#ffe0a8"), glowStrength = 0.5f, skyExp = 0.8f,
                hazeColor = Gfx.Hex("#e8a866"), haze = 0.6f,   // thick photochemical haze: the horizon melts into orange
                sunColor = Gfx.Hex("#ffcf8a"), sunIntensity = 0.85f, sunElev = 40f, sunAz = 200f,
                ambSky = Gfx.Hex("#9a6a3c"), ambEquator = Gfx.Hex("#7a4e2a"), ambGround = Gfx.Hex("#3e2814"),
                fog = true, fogColor = Gfx.Hex("#c98a4a"), fogStart = 15f, fogEnd = 170f, stars = false,
                ground = Gfx.Hex("#8a6a48"), groundDark = Gfx.Hex("#4a3420"), groundLight = Gfx.Hex("#b89468"), rock = Gfx.Hex("#c9c2b4"), groundSmooth = 0.12f,
                temp = "−179 °C",
                day = "15 days 22 hours",
                trip = "≈ 6 years (Dragonfly: 2028 → 2034)",
                radio = "66–92 minutes",
                distance = "1.2–1.7 billion km",
                radioMin = 66, radioMax = 92, ambient = "wind", ambientVol = 0.35f, starDose = 0f,
                glide = true, noPrints = true, hazeLamp = true,
                tip = "It's very cold here: the heater drains power fast.",
                lesson = "Lesson: the cold drains power, but the thick air makes flying almost free.",
                goals = new[] { "glide3", "rain", "fast" },
                shelterFact = "Real: Titan is −179 °C. NASA's Dragonfly will stay warm with a nuclear power source and thick insulation.",
                disc = new[]
                {
                    new DiscoveryDef { kind = "fly", mod = "glide", steps = new[] { "Thick air", "Weak gravity", "Wings work!" }, auto = true, label = "Glide!",
                        title = "Flying is easy on Titan",
                        text = "Titan's gravity is 1/7 of Earth's and its air is 4 times denser. So flying needs very little energy. NASA's flying robot Dragonfly will arrive on Titan in 2034.",
                        data = "Air: 4 × denser  ·  Gravity: 1/7",
                        source = "NASA/JHU APL Dragonfly",
                        bipFound = "The wings don't use power — the thick air holds you up!" },
                    new DiscoveryDef { kind = "antenna", steps = new[] { "Radio sent", "Light-speed trip", "Wait for reply" }, pos = new Vector2(36, 40), label = "Antenna",
                        title = "Radio from Saturn",
                        text = "A radio message from Titan takes more than an hour — 66 to 92 minutes — to reach Earth. Send \"hello\" and the reply could take up to 3 hours!",
                        data = "66–92 minutes (one way)",
                        source = "NASA Saturn Fact Sheet (distance)",
                        bipFound = "Moon 1.3 s, Mars up to 22 min, Titan up to 1.5 hours. The farther you go, the longer you wait!" },
                    new DiscoveryDef { kind = "sea", steps = new[] { "Caspian Sea", "Kraken Mare", "Methane, not water" }, pos = new Vector2(-62, 6), label = "Methane sea",
                        title = "A methane sea bigger than the Caspian",
                        text = "Titan has lakes and seas, but not of water — they are full of liquid methane and ethane. The biggest, Kraken Mare, is about 400,000 km² — even bigger than the Caspian Sea! It is over 100 meters deep, maybe more than 300.",
                        data = "Kraken ≈ 400,000 km²  ·  Caspian ≈ 371,000 km²",
                        source = "Cassini radar (Hayes 2016; Poggiali 2020)",
                        bipFound = "Don't walk into the sea. But you can glide over it!" },
                    new DiscoveryDef { kind = "rain", steps = new[] { "Earth: 9 m/s", "Titan: 1.6 m/s", "6× slower" }, pos = new Vector2(40, -52), label = "Rain gauge",
                        title = "Slow methane rain",
                        text = "On Titan, raindrops are made of methane. They can be bigger than Earth's (about 1 cm) and fall very slowly: 1.6 meters per second. On Earth drops fall up to 9 meters per second.",
                        data = "1.6 m/s  ·  Earth: 9 m/s",
                        source = "R. Lorenz (1993); E. Turtle (JHU APL)",
                        bipFound = "If you raced a raindrop here, you'd win!" },
                    new DiscoveryDef { kind = "haze", steps = new[] { "Air 10× higher", "Nitrogen + methane", "Sunlight makes smog" }, pos = new Vector2(-22, -58), label = "Air probe",
                        title = "Orange haze",
                        text = "Titan's air reaches 10 times higher than Earth's (600 km) and is mostly nitrogen (95%) with some methane (5%). Sunlight breaks up methane and makes an orange haze. Surface pressure is 60% higher than Earth's — like being about 5 meters underwater.",
                        data = "95% nitrogen  ·  5% methane",
                        source = "NASA Titan Facts",
                        bipFound = "Saturn is right above us, but the haze hides it!" },
                    new DiscoveryDef { kind = "pebbles", powGain = 15f, mod = "insul", steps = new[] { "Huygens drops", "Landed in 2005", "Round ice pebbles" }, pos = new Vector2(64, -4), label = "Ice pebbles",
                        title = "Where Huygens landed",
                        text = "In 2005 the Huygens probe landed on Titan — the first landing in the outer solar system. Its pictures showed ice pebbles a few centimeters across. At −179 °C water ice is as hard as rock, and the ground is like wet sand.",
                        data = "Landing: 14 January 2005",
                        source = "ESA: Huygens lands on Titan (2005)",
                        bipFound = "Liquid smoothed these pebbles — Titan has rivers!" },
                }
            },
        };

        // ------------------------------------------------------------ map bodies
        public static readonly PlanetInfo[] Planets =
        {
            new PlanetInfo { id = "mercury", name = "Mercury", color = Gfx.Hex("#a39e98"), size = 0.55f, orbit = 9f, angle = 30f,
                blurb = "The smallest planet and the closest to the Sun. It has no air: days are very hot and nights very cold.",
                why = "It is very close to the Sun — landing needs lots of fuel and heat protection.",
                gravity = 3.7f, temp = "+167 °C", day = "176 Earth days", sunlight = "3 minutes", moons = "0", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "venus", name = "Venus", color = Gfx.Hex("#e8c88a"), size = 0.9f, orbit = 13f, angle = 140f,
                blurb = "The hottest planet: its thick carbon dioxide air traps heat. Its clouds are made of acid.",
                why = "The pressure is 92 times Earth's — like 900 meters under the sea. Robots that landed there lasted only an hour or two.",
                gravity = 8.9f, temp = "+464 °C", day = "117 Earth days", sunlight = "6 minutes", moons = "0", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "earth", name = "Earth", color = Gfx.Hex("#3d7bd9"), size = 1f, orbit = 18f, angle = 250f,
                blurb = "Our home! The only known planet with liquid water on the surface, air we can breathe, and life.",
                why = "Every trip starts here. The Moon is Earth's moon — tap it!",
                gravity = 9.8f, temp = "+15 °C", day = "24 hours", sunlight = "8 minutes 20 seconds", moons = "1", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "moon", name = "The Moon", color = Gfx.Hex("#b9bbc0"), size = 0.3f, orbit = 1.6f, angle = 0f, parent = "earth", worldId = "moon",
                blurb = "Earth's moon. No air, and gravity 6 times weaker. There is ice at its poles.",
                gravity = 1.6f, temp = "+127 / −173 °C", day = "29.5 Earth days", sunlight = "8 minutes 20 seconds", moons = "—", source = "NASA Moon Fact Sheet" },
            new PlanetInfo { id = "mars", name = "Mars", color = Gfx.Hex("#c8643c"), size = 0.7f, orbit = 24f, angle = 330f, worldId = "mars",
                blurb = "The red planet. Thin air, dust storms and traces of ancient lakes.",
                gravity = 3.7f, temp = "−65 °C", day = "≈ 24 h 40 min", sunlight = "13 minutes", moons = "2", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "jupiter", name = "Jupiter", color = Gfx.Hex("#d9b48a"), size = 2.6f, orbit = 34f, angle = 60f,
                blurb = "The biggest planet. The Great Red Spot is a storm bigger than Earth.",
                why = "It has no solid surface — it is a giant of gas and liquid. But we can land on its moon Europa!",
                gravity = 23.1f, temp = "−110 °C", day = "9 h 55 min", sunlight = "43 minutes", moons = "100+", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "europa", name = "Europa", color = Gfx.Hex("#e9e2d4"), size = 0.28f, orbit = 3.4f, angle = 200f, parent = "jupiter", worldId = "europa",
                blurb = "Jupiter's icy moon. A huge ocean hides under its ice.",
                gravity = 1.3f, temp = "Ice hard as rock", day = "3.5 Earth days", sunlight = "43 minutes", moons = "—", source = "NASA Jupiter Satellite Fact Sheet" },
            new PlanetInfo { id = "saturn", name = "Saturn", color = Gfx.Hex("#e3cf9a"), size = 2.2f, orbit = 45f, angle = 175f,
                blurb = "Its rings are billions of pieces of ice and rock. Saturn is so light it would float in a giant bathtub!",
                why = "It has no solid surface. But we can land on its moon Titan!",
                gravity = 9.0f, temp = "−140 °C", day = "10 h 40 min", sunlight = "1 h 20 min", moons = "290+", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "titan", name = "Titan", color = Gfx.Hex("#e0a050"), size = 0.36f, orbit = 3.6f, angle = 40f, parent = "saturn", worldId = "titan",
                blurb = "Saturn's largest moon. Thick orange air, methane lakes and rain.",
                gravity = 1.35f, temp = "−179 °C", day = "15 days 22 hours", sunlight = "1 h 20 min", moons = "—", source = "NASA Saturn Satellite Fact Sheet" },
            new PlanetInfo { id = "uranus", name = "Uranus", color = Gfx.Hex("#9fe3e6"), size = 1.5f, orbit = 55f, angle = 285f,
                blurb = "It spins on its side — like a rolling ball! Its blue-green color comes from methane gas.",
                why = "It is an ice giant: no solid surface, and very far away.",
                gravity = 8.7f, temp = "−195 °C", day = "17 hours", sunlight = "2 h 40 min", moons = "29", source = "NASA Planetary Fact Sheet" },
            new PlanetInfo { id = "neptune", name = "Neptune", color = Gfx.Hex("#4a6fe3"), size = 1.45f, orbit = 64f, angle = 110f,
                blurb = "The planet farthest from the Sun. The strongest winds in the solar system blow here.",
                why = "No solid surface, and very far away: sunlight takes 4 hours to get there.",
                gravity = 11.0f, temp = "−200 °C", day = "16 hours", sunlight = "4 h 10 min", moons = "16", source = "NASA Planetary Fact Sheet" },
        };

        // A world opens once the world before it (in Worlds order) has this many saved discoveries.
        public const int UnlockNeed = 4;

        public static int Index(string id) { for (int i = 0; i < Worlds.Length; i++) if (Worlds[i].id == id) return i; return -1; }

        public static WorldDef Previous(string id) { int i = Index(id); return i > 0 ? Worlds[i - 1] : null; }

        // Team decision (hackathon): every world open so judges can jump anywhere. Set to false for unlock gating (UnlockNeed finds on the previous world).
        public static bool UnlockAll = true;
        public static bool Unlocked(string id) { if (UnlockAll) return true; var p = Previous(id); return p == null || Save.FoundCount(p.id) >= UnlockNeed; }

        // every suit mod key in the game (Save.ResetAll, DevHooks "mod all")
        public static System.Collections.Generic.List<string> Mods
        {
            get { var l = new System.Collections.Generic.List<string>(); foreach (var w in Worlds) foreach (var d in w.disc) if (!string.IsNullOrEmpty(d.mod)) l.Add(d.mod); return l; }
        }

        public static int MaxDisc { get { int m = 0; foreach (var w in Worlds) m = Mathf.Max(m, w.disc.Length); return m; } }

        public static PlanetInfo Planet(string id)
        {
            foreach (var p in Planets) if (p.id == id) return p;
            return null;
        }

        // ------------------------------------------------------------ Bip lines
        public static readonly string BipO2Low = "Oxygen is getting low! Let's head back to base.";
        public static readonly string BipO2Critical = "Oxygen is very low! Hurry to the base!";
        public static readonly string BipPowerLow = "Power is low. Use the jetpack less.";
        public static readonly string BipRadHigh = "Your radiation dose is rising. Let's not waste time!";
        public static readonly string BipRefill = "You're at the base: oxygen and power refill, and there's no radiation.";
        public static readonly string BipVestHint = "Radiation is high — consider putting on the shield vest at the base!";
        public static readonly string BipVestOn = "Shield vest on: radiation will be about 3 times lower. But it's heavy — you'll run slower and jump lower.";
        public static readonly string BipVestOff = "Vest off: you're lighter, but less protected from radiation.";
        public static readonly string BipBoundary = "The signal is getting weak — don't go too far from the base!";
        public static readonly string BipLake = "Stop! The methane sea is −179 °C — you can't walk there. But you can glide over it!";
        public static readonly string BipLakeRescue = "You almost fell into the sea! I carried you back to the shore.";
        public static readonly string BipDustDevil = "A dust devil! The wind blew the dust off — power +15. In 2009 wind cleaned the Spirit rover's solar panels the same way.";
        public static readonly string BipPlume = "Look! A water vapor plume! Scientists think Europa might have plumes like this.";
        public static readonly string BipStormWarn = "An explosion on the Sun! Particles will arrive soon — run inside the habitat or into a cave!";
        public static readonly string AllClear = "All clear!";   // hazard banner for a few seconds after a storm ends
        public static readonly string BipStormEnd = "The storm is over. We can keep exploring!";
        public static readonly string BipDustWarn = "A dust storm is coming! Charge your power at the base before the Sun goes dim.";
        public static readonly string BipDustStorm = "A dust storm has started! The Sun gets dim — power will refill slowly at the base.";
        public static readonly string BipDustStormEnd = "Dust storm has passed. Solar power is back to normal!";
        public static readonly string BipRain = "Methane rain! Look at the drops — see how slowly they fall.";
        public static readonly string BipAllFound = "You found them all! Go back to the base and finish the mission.";
        public static readonly string BipNear = "We're close! Press the scan button.";
        public static readonly string BipHello = "Sending \"Hello!\" to Earth...";
        public static readonly string BipJetEmpty = "Out of power — the jetpack won't work!";
        public static readonly string BipDark = "It's dark here — I switched on your lamp.";
    }
}
