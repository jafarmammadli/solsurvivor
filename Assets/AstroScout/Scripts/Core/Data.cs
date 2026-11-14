using UnityEngine;

namespace AstroScout
{
    public enum Hazard { SolarStorm, DustStorm, Radiation, Cold }

    public class DiscoveryDef
    {
        public string kind;        // what it is (also selects the 3D model and the animation)
        public Vector2 pos;        // x,z in the world (ignored for auto discoveries)
        public bool auto;          // found by doing something (jump / glide), not by scanning
        public L label;            // short name for the compass
        public L title, text, data, source;
        public L bipFound;         // what Bip says right after the card closes
    }

    public class WorldDef
    {
        public string id;
        public L name, site, intro;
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
        public Color ground, groundDark, groundLight, rock;
        public float groundSmooth;
        // facts
        public L temp, day, trip, radio, distance;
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
        public L tip, lesson;                       // extra Bip line at start, lesson in the report
    }

    public class PlanetInfo
    {
        public string id; public L name, blurb, why;
        public float gravity; public L temp, day, sunlight; public string moons;
        public string worldId;      // set when you can land
        public Color color; public float size, orbit, angle;
        public string parent;       // for moons
        public L source;
    }

    public static class Data
    {
        static L l(string az, string en) { return new L(az, en); }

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
                name = l("Ay", "The Moon"), site = l("Cənub qütbü", "South pole"),
                intro = l("Ayın cənub qütbünə xoş gəldin! Burada Günəş həmişə üfüqə yaxındır, ona görə kölgələr çox uzundur. Gəl 6 kəşf tapaq! Oksigen və enerjiyə diqqət et — bazada doldururuq.",
                          "Welcome to the Moon's south pole! The Sun always stays low here, so shadows are very long. Let's find 6 discoveries! Watch your oxygen and power — we refill at the base."),
                gravity = 1.62f, gravityTxt = "1,6 m/s²",
                o2Drain = 1.1f, heater = 0.12f, radRate = 0.12f, hazard = Hazard.SolarStorm,
                // No air: black sky even in daylight, no glow around the Sun (NASA LRO/Apollo imagery).
                skyTop = new Color(0.002f, 0.002f, 0.003f), skyHorizon = new Color(0.004f, 0.004f, 0.005f), skyBottom = new Color(0.002f, 0.002f, 0.003f),
                skyGlow = new Color(0.9f, 0.88f, 0.8f), glowStrength = 0f, skyExp = 0.5f,
                // South pole: the Sun never rises more than ~1.5° + distance from the pole (Artemis sites 84-89°S -> <= ~7°).
                sunColor = Gfx.Hex("#fffaf2"), sunIntensity = 2.1f, sunElev = 7f, sunAz = 160f, sunDeg = 0.53f,   // az 160: clear of the big hill at (100,-80), which hid the 7° Sun from the base
                // No sky light: shadows are lit only by sunlit regolith around them (ground bounce), plus faint earthshine.
                ambSky = new Color(0.05f, 0.055f, 0.07f), ambEquator = new Color(0.08f, 0.08f, 0.085f), ambGround = new Color(0.07f, 0.068f, 0.065f),
                fog = false, stars = true,
                ground = Gfx.Hex("#8b8d93"), groundDark = Gfx.Hex("#4d4f56"), groundLight = Gfx.Hex("#b9bbc0"), rock = Gfx.Hex("#77797f"), groundSmooth = 0.05f,
                temp = l("Gündüz +127 °C, gecə −173 °C", "Day +127 °C, night −173 °C"),
                day = l("29,5 Yer günü", "29.5 Earth days"),
                trip = l("≈ 3 gün", "≈ 3 days"),
                radio = l("1,3 saniyə", "1.3 seconds"),
                distance = l("384 400 km", "384,400 km"),
                travelSize = 40f, starDose = 40f,
                lesson = l("Dərs: fırtınada sığınacaq radiasiyanı sıfıra endirir, amma kəşf üçün vaxt itirirsən.", "Lesson: shelter stops radiation during a storm, but you lose exploring time."),
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", auto = true, label = l("Tullan!", "Jump!"),
                        title = l("Ayda cazibə zəifdir", "Low gravity on the Moon"),
                        text = l("Ayın cazibəsi Yerdəkindən 6 dəfə zəifdir. Eyni təkanla 6 dəfə hündür tullanırsan və yerə yavaş-yavaş enirsən.",
                                 "The Moon's gravity is 6 times weaker than Earth's. The same push sends you 6 times higher, and you float down slowly."),
                        data = l("1,6 m/s²  ·  Yer: 9,8 m/s²", "1.6 m/s²  ·  Earth: 9.8 m/s²"),
                        source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet"),
                        bipFound = l("Super tullanma! İndi jetpakı da yoxla: havada boşluğu saxla. Amma o, enerji yeyir!", "Super jump! Now try the jetpack: hold Space in the air. But it eats power!") },
                    new DiscoveryDef { kind = "antenna", pos = new Vector2(30, 50), label = l("Antena", "Antenna"),
                        title = l("Yerə radio mesajı", "A radio message to Earth"),
                        text = l("Radio dalğası işıq sürəti ilə gedir. Aydan Yerə mesaj cəmi 1,3 saniyəyə çatır — ona görə Yerdəkilərlə demək olar ki, canlı danışmaq olur.",
                                 "Radio waves travel at the speed of light. A message from the Moon reaches Earth in just 1.3 seconds — so you can almost chat live with people on Earth."),
                        data = l("384 400 km  →  1,3 san", "384,400 km  →  1.3 s"),
                        source = l("NASA (Ay–Yer məsafəsi)", "NASA (Earth–Moon distance)"),
                        bipFound = l("Marsda isə cavab 44 dəqiqəyə qədər gecikə bilər. Görəcəksən!", "On Mars a reply can take up to 44 minutes. You'll see!") },
                    new DiscoveryDef { kind = "ice", pos = new Vector2(-62, 28), label = l("Kölgəli krater", "Shadowed crater"),
                        title = l("Əbədi kölgədə buz", "Ice in eternal shadow"),
                        text = l("Ayın oxu çox az əyildiyi üçün qütbdəki bəzi kraterlərin dibinə Günəş heç vaxt düşmür. Orada −157 °C-dən isti olmur və su buzu qalır. Buzdan su, nəfəs üçün oksigen və raket yanacağı almaq olar.",
                                 "The Moon's axis is barely tilted, so sunlight never reaches the floors of some polar craters. It never gets warmer than −157 °C there, so water ice survives. Ice can become water, oxygen to breathe and rocket fuel."),
                        data = l("−157 °C-dən soyuq", "colder than −157 °C"),
                        source = l("NASA/JPL, 2018", "NASA/JPL, 2018"),
                        bipFound = l("Qaranlıqda fənər enerji yeyir. Çox qalmayaq!", "The helmet lamp uses power in the dark. Let's not stay too long!") },
                    new DiscoveryDef { kind = "pit", pos = new Vector2(60, -26), label = l("Mağara", "Cave"),
                        title = l("Ay mağarası — təbii sığınacaq", "A Moon pit — a natural shelter"),
                        text = l("Ayda gündüz +127 °C, gecə −173 °C olur. Amma bəzi çuxurların kölgəli dibində temperatur həmişə +17 °C-yə yaxındır. Qaya həm də radiasiyadan qoruyur — gələcəkdə astronavtlar belə yerlərdə yaşaya bilər.",
                                 "Moon days reach +127 °C and nights −173 °C. But the shaded floors of some pits stay near +17 °C all the time. The rock also blocks radiation — future astronauts might live in places like this."),
                        data = l("+17 °C  ·  200-dən çox çuxur", "+17 °C  ·  more than 200 pits"),
                        source = l("NASA LRO, 2022", "NASA LRO, 2022"),
                        bipFound = l("Yadda saxla: Günəş fırtınası olsa, bu mağaraya və ya bazaya qaç!", "Remember: if a solar storm comes, run to this cave or to the base!") },
                    new DiscoveryDef { kind = "dust", pos = new Vector2(-28, -58), label = l("Toz nümunəsi", "Dust sample"),
                        title = l("Ay tozu şüşə kimi itidir", "Moon dust is sharp as glass"),
                        text = l("Ayda külək və su yoxdur, ona görə toz dənələri heç vaxt hamarlanmır — kiçik şüşə qırıntıları kimi iti qalır. Bu toz Apollon astronavtlarının çəkmələrini aşındırıb, qurğulara yapışırdı.",
                                 "There is no wind or water on the Moon, so dust grains never get smoothed — they stay sharp like tiny bits of glass. This dust wore down Apollo astronauts' boots and clung to their gear."),
                        data = l("Külək: yox  ·  Su: yox", "Wind: none  ·  Water: none"),
                        source = l("NASA Science", "NASA Science"),
                        bipFound = l("Bazaya girəndə tozu çırpmağı unutma!", "Don't forget to dust off before entering the base!") },
                    new DiscoveryDef { kind = "crater", pos = new Vector2(78, 46), label = l("Təzə krater", "Fresh crater"),
                        title = l("Niyə bu qədər krater var?", "Why so many craters?"),
                        text = l("Yerdə kiçik kosmik daşlar havada yanıb \"axan ulduz\" olur. Ayın havası yoxdur, ona görə hər daş birbaşa səthə dəyib krater açır. Külək olmadığı üçün izlər milyon illərlə qalır — sənin ayaq izlərin də!",
                                 "On Earth, small space rocks burn up in the air as shooting stars. The Moon has no air, so every rock hits the ground and makes a crater. With no wind, marks last for millions of years — your footprints too!"),
                        data = l("Hava təzyiqi: 0 bar", "Air pressure: 0 bar"),
                        source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet"),
                        bipFound = l("Arxana bax — ayaq izlərin orada qalıb!", "Look behind you — your footprints are still there!") },
                }
            },

            // ======================================================== MARS
            new WorldDef
            {
                id = "mars", seed = 23, accent = Gfx.Hex("#ff7a45"),
                name = l("Mars", "Mars"), site = l("Yezero krateri", "Jezero crater"),
                intro = l("Mars, Yezero krateri! Milyardlarla il əvvəl burada göl olub. Hava çox seyrəkdir və əsasən karbon qazıdır. Gəl qədim izləri axtaraq!",
                          "Mars, Jezero crater! A lake was here billions of years ago. The air is very thin and mostly carbon dioxide. Let's look for ancient clues!"),
                gravity = 3.71f, gravityTxt = "3,7 m/s²",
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
                temp = l("Orta −65 °C", "Average −65 °C"),
                day = l("≈ 24 saat 40 dəqiqə", "≈ 24 hours 40 minutes"),
                trip = l("≈ 7 ay (Perseverance: 203 gün)", "≈ 7 months (Perseverance: 203 days)"),
                radio = l("3–22 dəqiqə", "3–22 minutes"),
                distance = l("55–401 milyon km", "55–401 million km"),
                radioMin = 3, radioMax = 22, ambient = "wind", ambientVol = 0.25f, travelSize = 60f, starDose = 25f,
                lesson = l("Dərs: toz fırtınası günəş enerjisini azaldır — enerjini planlaşdır.", "Lesson: dust storms cut solar power — plan your energy."),
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", auto = true, label = l("Tullan!", "Jump!"),
                        title = l("Marsda cazibə", "Gravity on Mars"),
                        text = l("Marsın cazibəsi Yerdəkinin təxminən 38%-i qədərdir. Burada Yerdəkindən 2,6 dəfə hündür tullanırsan. Ayda isə 6 dəfə hündür idi!",
                                 "Mars has about 38% of Earth's gravity. Here you jump 2.6 times higher than on Earth. On the Moon it was 6 times higher!"),
                        data = l("3,7 m/s²  ·  Yer: 9,8 m/s²", "3.7 m/s²  ·  Earth: 9.8 m/s²"),
                        source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet"),
                        bipFound = l("Marsda jetpak Aydakından çox enerji yeyir — cazibə daha güclüdür.", "On Mars the jetpack uses more power than on the Moon — gravity is stronger.") },
                    new DiscoveryDef { kind = "antenna", pos = new Vector2(34, -46), label = l("Antena", "Antenna"),
                        title = l("Marsla danışmaq çətindir", "Talking to Mars is slow"),
                        text = l("Mars Yerdən çox uzaqdır: radio mesajı 3 dəqiqədən 22 dəqiqəyə qədər gedir. \"Salam\" desən, cavabı 44 dəqiqəyə qədər gözləyə bilərsən! Ona görə roverlər və astronavtlar bir çox qərarı özləri verməlidir.",
                                 "Mars is very far from Earth: a radio message takes 3 to 22 minutes. Say \"hello\" and you may wait up to 44 minutes for the reply! That's why rovers and astronauts must make many decisions on their own."),
                        data = l("3–22 dəqiqə (bir tərəfə)", "3–22 minutes (one way)"),
                        source = l("NASA Mars Fact Sheet (məsafə)", "NASA Mars Fact Sheet (distance)"),
                        bipFound = l("Yaxşı ki, mən öz başıma düşünə bilirəm! Bip-bip!", "Good thing I can think for myself! Beep-beep!") },
                    new DiscoveryDef { kind = "rust", pos = new Vector2(-50, -36), label = l("Qırmızı qaya", "Red rock"),
                        title = l("Mars niyə qırmızıdır?", "Why is Mars red?"),
                        text = l("Mars qayalarında, torpağında və tozunda dəmir var. Bu dəmir paslanıb — eynən köhnə velosipeddəki pas kimi. Pas tozu bütün planeti qırmızı göstərir.",
                                 "Mars rocks, soil and dust contain iron. That iron has rusted — just like rust on an old bicycle. The rusty dust makes the whole planet look red."),
                        data = l("Dəmir + oksigen → pas", "Iron + oxygen → rust"),
                        source = l("NASA Mars Facts", "NASA Mars Facts"),
                        bipFound = l("Skafandrın da qırmızı tozla örtüldü!", "Your suit is covered in red dust now!") },
                    new DiscoveryDef { kind = "delta", pos = new Vector2(-62, 52), label = l("Qədim delta", "Ancient delta"),
                        title = l("Bu kraterdə göl olub", "A lake once filled this crater"),
                        text = l("Milyardlarla il əvvəl bu kraterə çay axırdı və burada 35 km enində göl vardı. Çayın gətirdiyi qum və palçıq lay-lay delta yaradıb. Perseverance roveri bu laylarda qədim həyat izi axtarır.",
                                 "Billions of years ago a river flowed into this crater and filled a lake 35 km wide. Sand and mud from the river built a layered delta. The Perseverance rover searches these layers for signs of ancient life."),
                        data = l("Göl: 35 km enində", "Lake: 35 km wide"),
                        source = l("NASA/JPL Perseverance", "NASA/JPL Perseverance"),
                        bipFound = l("Hər lay bir səhifədir — Marsın tarix kitabı!", "Each layer is a page — the history book of Mars!") },
                    new DiscoveryDef { kind = "moxie", pos = new Vector2(10, 16), label = l("Oksigen maşını", "Oxygen machine"),
                        title = l("Mars havasından oksigen", "Oxygen from Martian air"),
                        text = l("Mars havası əsasən karbon qazıdır (CO₂). Perseverance-dakı MOXIE cihazı bu qazı parçalayıb təmiz oksigen düzəltdi — cəmi 122 qram, kiçik bir itin 10 saatlıq nəfəsi qədər. Gələcəkdə astronavtlar havanı və raket yanacağını belə ala bilər.",
                                 "Martian air is mostly carbon dioxide (CO₂). The MOXIE device on Perseverance split it to make pure oxygen — 122 grams in total, about what a small dog breathes in 10 hours. Future astronauts could make air and rocket fuel this way."),
                        data = l("122 q oksigen  ·  16 dəfə işləyib", "122 g of oxygen  ·  16 runs"),
                        source = l("NASA, 2023", "NASA, 2023"),
                        bipFound = l("Oksigeni Yerdən daşımaq çətindir — onu yerində düzəltmək ağıllıdır!", "Carrying oxygen from Earth is hard — making it on the spot is smart!") },
                    new DiscoveryDef { kind = "heli", pos = new Vector2(56, 40), label = l("Helikopter", "Helicopter"),
                        title = l("Başqa planetdə ilk uçuş", "First flight on another planet"),
                        text = l("Ingenuity adlı kiçik helikopter Marsda 72 dəfə uçdu: 128 dəqiqədən çox, 17 km yol, 24 metrə qədər hündürlük. Marsın havası Yerdəkindən təxminən 100 dəfə seyrəkdir, ona görə uçmaq çox çətin idi.",
                                 "A small helicopter called Ingenuity flew 72 times on Mars: more than 128 minutes, 17 km, up to 24 meters high. Mars air is about 100 times thinner than Earth's, so flying was very hard."),
                        data = l("72 uçuş  ·  17 km", "72 flights  ·  17 km"),
                        source = l("NASA Ingenuity", "NASA Ingenuity"),
                        bipFound = l("Mən də uça bilirəm, amma helikopter qədər məşhur deyiləm.", "I can fly too, but I'm not as famous as the helicopter.") },
                }
            },

            // ======================================================== EUROPA
            new WorldDef
            {
                id = "europa", seed = 37, accent = Gfx.Hex("#7fd6ff"),
                name = l("Avropa", "Europa"), site = l("Yupiterin buz peyki", "Jupiter's icy moon"),
                intro = l("Avropa — Yupiterin buz peyki! Diqqət: radiasiya burada çox güclüdür. Bazada qalxan jiletini taxa bilərsən: qoruyur, amma ağırdır.",
                          "Europa — Jupiter's icy moon! Careful: radiation is very strong here. You can wear the shield vest at the base: it protects you, but it's heavy."),
                gravity = 1.31f, gravityTxt = "1,3 m/s²",
                o2Drain = 1f, heater = 0.16f, radRate = 0.75f, hazard = Hazard.Radiation,
                skyTop = new Color(0.006f, 0.006f, 0.012f), skyHorizon = new Color(0.03f, 0.028f, 0.035f), skyBottom = new Color(0.01f, 0.01f, 0.015f),
                skyGlow = new Color(0.8f, 0.8f, 0.85f), glowStrength = 0.15f, skyExp = 0.5f,
                sunColor = Gfx.Hex("#f2f4ff"), sunIntensity = 1.25f, sunElev = 30f, sunAz = 40f,
                ambSky = Gfx.Hex("#3a3226"), ambEquator = Gfx.Hex("#262a33"), ambGround = Gfx.Hex("#1a1c22"),
                fog = false, stars = true,
                ground = Gfx.Hex("#e6dfd2"), groundDark = Gfx.Hex("#8a5a3c"), groundLight = Gfx.Hex("#f6f4ee"), rock = Gfx.Hex("#d9e2ea"), groundSmooth = 0.35f,
                temp = l("Buz daş kimi bərkdir", "Ice is as hard as rock"),
                day = l("3,5 Yer günü", "3.5 Earth days"),
                trip = l("≈ 5,5 il (Europa Clipper: 2024 → 2030)", "≈ 5.5 years (Europa Clipper: 2024 → 2030)"),
                radio = l("33–54 dəqiqə", "33–54 minutes"),
                distance = l("588–968 milyon km", "588–968 million km"),
                radioMin = 33, radioMax = 54, starDose = 60f,
                lesson = l("Dərs: qalxan jileti radiasiyanı azaldır, amma ağırdır və oksigeni tez xərcləyir.", "Lesson: the shield vest cuts radiation, but it's heavy and uses oxygen faster."),
                disc = new[]
                {
                    new DiscoveryDef { kind = "gravity", auto = true, label = l("Tullan!", "Jump!"),
                        title = l("Avropada cazibə", "Gravity on Europa"),
                        text = l("Avropanın cazibəsi Yerdəkinin cəmi 13%-i qədərdir. Burada 7,5 dəfə hündür tullanırsan və havada çox uzun qalırsan.",
                                 "Europa has only 13% of Earth's gravity. Here you jump 7.5 times higher and stay in the air for a long time."),
                        data = l("1,3 m/s²  ·  Yer: 9,8 m/s²", "1.3 m/s²  ·  Earth: 9.8 m/s²"),
                        source = l("NASA (Avropanın kütləsi və ölçüsü)", "NASA (Europa's mass and size)"),
                        bipFound = l("Havada uzun qalmaq gözəldir, amma radiasiya da işləyir — vaxta qənaət et!", "Floating is fun, but radiation keeps adding up — save time!") },
                    new DiscoveryDef { kind = "antenna", pos = new Vector2(-36, 42), label = l("Antena", "Antenna"),
                        title = l("Yupiterdən radio", "Radio from Jupiter"),
                        text = l("Avropadan Yerə radio mesajı 33–54 dəqiqəyə çatır. NASA-nın Europa Clipper gəmisi 2030-cu ildə Yupiterə çatacaq və Avropanın yanından təxminən 50 dəfə uçacaq.",
                                 "A radio message from Europa takes 33 to 54 minutes to reach Earth. NASA's Europa Clipper will arrive at Jupiter in 2030 and fly past Europa about 50 times."),
                        data = l("33–54 dəqiqə", "33–54 minutes"),
                        source = l("NASA Europa Clipper; NASA Fact Sheet", "NASA Europa Clipper; NASA Fact Sheet"),
                        bipFound = l("Cavab gələnə qədər mən bir mahnı oxuyaram. Bip-bip-bip...", "While we wait for a reply, I'll sing a song. Beep-beep-beep...") },
                    new DiscoveryDef { kind = "ocean", pos = new Vector2(46, 30), label = l("Buz quyusu", "Ice borehole"),
                        title = l("Buzun altında okean", "An ocean under the ice"),
                        text = l("Avropanın buz qabığının altında nəhəng duzlu okean var. Orada Yerdəki bütün okeanlardan 2 dəfə çox su ola bilər! Juno kosmik gəmisi bir bölgədə buzun qalınlığını təxminən 29 km ölçüb.",
                                 "Under Europa's ice shell there is a huge salty ocean. It may hold twice as much water as all of Earth's oceans! The Juno spacecraft measured the ice to be about 29 km thick in one region."),
                        data = l("Buz ≈ 29 km  ·  Okean 60–150 km dərin", "Ice ≈ 29 km  ·  Ocean 60–150 km deep"),
                        source = l("NASA Europa Facts; NASA Juno, 2026", "NASA Europa Facts; NASA Juno, 2026"),
                        bipFound = l("Okeanda həyat ola bilərmi? Alimlər məhz bunu öyrənmək istəyir!", "Could there be life in that ocean? That's exactly what scientists want to find out!") },
                    new DiscoveryDef { kind = "cracks", pos = new Vector2(-50, -28), label = l("Çatlar", "Cracks"),
                        title = l("Qırmızı-qəhvəyi çatlar", "Reddish-brown cracks"),
                        text = l("Avropanın səthi çat-çatdır. Çatlar 1–2 km enində, minlərlə km uzunluğundadır. Qəhvəyi rəng okeandan qalxan duzlardan ola bilər. Səth cəmi 40–90 milyon yaşındadır — peyk üçün çox gəncdir!",
                                 "Europa's surface is covered in cracks 1–2 km wide and thousands of km long. The brown color may come from salts rising from the ocean. The surface is only 40–90 million years old — very young for a moon!"),
                        data = l("Çatlar 1–2 km enində", "Cracks 1–2 km wide"),
                        source = l("NASA Europa Facts", "NASA Europa Facts"),
                        bipFound = l("Bu çatlar okeanla səth arasında qapı ola bilər.", "These cracks might be doors between the ocean and the surface.") },
                    new DiscoveryDef { kind = "oxygen", pos = new Vector2(18, -56), label = l("Parıldayan buz", "Sparkling ice"),
                        title = l("Radiasiya oksigen düzəldir", "Radiation makes oxygen"),
                        text = l("Yupiterin radiasiyası Avropanın buzunu daim bombalayır və su molekullarını parçalayır. Belə hər gün təxminən 1000 ton oksigen yaranır — bir milyon insanın gündəlik nəfəsi qədər! Bir hissəsi okeana çata bilər.",
                                 "Jupiter's radiation constantly hits Europa's ice and splits water molecules. This makes about 1,000 tons of oxygen every day — enough for a million people to breathe for a day! Some may reach the ocean."),
                        data = l("12 kq/san  ·  ≈1000 ton/gün", "12 kg/s  ·  ≈1,000 tons/day"),
                        source = l("NASA Juno, 2024", "NASA Juno, 2024"),
                        bipFound = l("Amma bu oksigen çox seyrəkdir — nəfəs almaq üçün kostyum hələ də lazımdır.", "But this oxygen is very thin — you still need your suit to breathe.") },
                    new DiscoveryDef { kind = "vault", pos = new Vector2(64, -34), label = l("Radiasiya seyfi", "Radiation vault"),
                        title = l("Nəhəng Yupiter və güclü radiasiya", "Giant Jupiter and strong radiation"),
                        text = l("Göydəki Yupiter Yerdən gördüyümüz Aydan 24 dəfə enli görünür. Onun maqnit sahəsi Yerinkindən 20 000 dəfə güclüdür və çox güclü radiasiya yaradır. Europa Clipper elektronikasını 1 sm qalınlığında alüminium \"seyf\"də gizlədir.",
                                 "Jupiter in the sky looks 24 times wider than the Moon looks from Earth. Its magnetic field is 20,000 times stronger than Earth's and creates very strong radiation. Europa Clipper hides its electronics in a 1 cm thick aluminum \"vault\"."),
                        data = l("Maqnit sahəsi: Yer × 20 000", "Magnetic field: Earth × 20,000"),
                        source = l("NASA/JPL Europa Clipper", "NASA/JPL Europa Clipper"),
                        bipFound = l("Qalxan jileti də eyni fikirdir: ağır, amma qoruyur.", "The shield vest is the same idea: heavy, but it protects you.") },
                }
            },

            // ======================================================== TITAN
            new WorldDef
            {
                id = "titan", seed = 53, accent = Gfx.Hex("#ffb347"),
                name = l("Titan", "Titan"), site = l("Saturnun ən böyük peyki", "Saturn's largest moon"),
                intro = l("Titan — Saturnun ən böyük peyki! Hava sıx və narıncıdır, çox soyuqdur: −179 °C. Qızdırıcılar çox enerji yeyir. Tullan və boşluğu saxla — süzüləcəksən!",
                          "Titan — Saturn's largest moon! The air is thick and orange, and it is very cold: −179 °C. Heaters use a lot of power. Jump and hold Space — you'll glide!"),
                gravity = 1.35f, gravityTxt = "1,35 m/s²",
                o2Drain = 0.85f, heater = 0.42f, radRate = 0.01f, hazard = Hazard.Cold,
                skyTop = Gfx.Hex("#a8612a"), skyHorizon = Gfx.Hex("#d99a55"), skyBottom = Gfx.Hex("#8a5524"),
                skyGlow = Gfx.Hex("#ffe0a8"), glowStrength = 0.5f, skyExp = 0.8f,
                sunColor = Gfx.Hex("#ffcf8a"), sunIntensity = 0.85f, sunElev = 40f, sunAz = 200f,
                ambSky = Gfx.Hex("#9a6a3c"), ambEquator = Gfx.Hex("#7a4e2a"), ambGround = Gfx.Hex("#3e2814"),
                fog = true, fogColor = Gfx.Hex("#c98a4a"), fogStart = 15f, fogEnd = 170f, stars = false,
                ground = Gfx.Hex("#8a6a48"), groundDark = Gfx.Hex("#4a3420"), groundLight = Gfx.Hex("#b89468"), rock = Gfx.Hex("#c9c2b4"), groundSmooth = 0.12f,
                temp = l("−179 °C", "−179 °C"),
                day = l("15 gün 22 saat", "15 days 22 hours"),
                trip = l("≈ 6 il (Dragonfly: 2028 → 2034)", "≈ 6 years (Dragonfly: 2028 → 2034)"),
                radio = l("66–92 dəqiqə", "66–92 minutes"),
                distance = l("1,2–1,7 milyard km", "1.2–1.7 billion km"),
                radioMin = 66, radioMax = 92, ambient = "wind", ambientVol = 0.35f, starDose = 0f,
                glide = true, noPrints = true, hazeLamp = true,
                tip = l("Burada çox soyuqdur: qızdırıcı enerjini tez yeyir.", "It's very cold here: the heater drains power fast."),
                lesson = l("Dərs: soyuq enerjini yeyir, amma sıx hava uçmağı pulsuz edir.", "Lesson: the cold drains power, but the thick air makes flying almost free."),
                disc = new[]
                {
                    new DiscoveryDef { kind = "fly", auto = true, label = l("Süzül!", "Glide!"),
                        title = l("Titanda uçmaq asandır", "Flying is easy on Titan"),
                        text = l("Titanın cazibəsi Yerdəkinin 1/7-i qədərdir, havası isə 4 dəfə sıxdır. Ona görə uçmaq üçün çox az enerji lazımdır. NASA-nın Dragonfly adlı uçan robotu 2034-cü ildə Titana çatacaq.",
                                 "Titan's gravity is 1/7 of Earth's and its air is 4 times denser. So flying needs very little energy. NASA's flying robot Dragonfly will arrive on Titan in 2034."),
                        data = l("Hava: Yer × 4 sıx  ·  Cazibə: 1/7", "Air: 4 × denser  ·  Gravity: 1/7"),
                        source = l("NASA Dragonfly", "NASA Dragonfly"),
                        bipFound = l("Qanadlar enerji yemir — sıx hava səni özü saxlayır!", "The wings don't use power — the thick air holds you up!") },
                    new DiscoveryDef { kind = "antenna", pos = new Vector2(36, 40), label = l("Antena", "Antenna"),
                        title = l("Saturndan radio", "Radio from Saturn"),
                        text = l("Titandan Yerə radio mesajı 1 saatdan çox — 66–92 dəqiqə gedir. \"Salam\" göndərsən, cavab 3 saata qədər gələ bilər!",
                                 "A radio message from Titan takes more than an hour — 66 to 92 minutes — to reach Earth. Send \"hello\" and the reply could take up to 3 hours!"),
                        data = l("66–92 dəqiqə (bir tərəfə)", "66–92 minutes (one way)"),
                        source = l("NASA Saturn Fact Sheet (məsafə)", "NASA Saturn Fact Sheet (distance)"),
                        bipFound = l("Ay 1,3 saniyə, Mars 22 dəqiqəyə qədər, Titan 1,5 saata qədər. Uzaqlaşdıqca gözləmək artır!", "Moon 1.3 s, Mars up to 22 min, Titan up to 1.5 hours. The farther you go, the longer you wait!") },
                    new DiscoveryDef { kind = "sea", pos = new Vector2(-62, 6), label = l("Metan dənizi", "Methane sea"),
                        title = l("Xəzərdən böyük metan dənizi", "A methane sea bigger than the Caspian"),
                        text = l("Titanda göl və dənizlər var, amma su ilə deyil — maye metan və etanla dolu. Ən böyüyü, Kraken dənizi, təxminən 500 000 km²-dir — Xəzər dənizindən də böyük! Dərinliyi 100 metrdən çox, bəlkə 300 metrdən də çoxdur.",
                                 "Titan has lakes and seas, but not of water — they are full of liquid methane and ethane. The biggest, Kraken Mare, is about 500,000 km² — even bigger than the Caspian Sea! It is over 100 meters deep, maybe more than 300."),
                        data = l("Kraken ≈ 500 000 km²  ·  Xəzər ≈ 371 000 km²", "Kraken ≈ 500,000 km²  ·  Caspian ≈ 371,000 km²"),
                        source = l("Cassini radar (Hayes 2016; Poggiali 2020)", "Cassini radar (Hayes 2016; Poggiali 2020)"),
                        bipFound = l("Dənizə girmə — orada ayaq basmaq olmaz. Amma üstündən süzülə bilərsən!", "Don't walk into the sea. But you can glide over it!") },
                    new DiscoveryDef { kind = "rain", pos = new Vector2(40, -52), label = l("Yağış ölçən", "Rain gauge"),
                        title = l("Yavaş metan yağışı", "Slow methane rain"),
                        text = l("Titanda yağış damcıları metandandır. Onlar Yerdəkilərdən iri ola bilər (təxminən 1 sm) və çox yavaş düşür: saniyədə 1,6 metr. Yerdə damcı saniyədə 9 metrə qədər sürətlə düşür.",
                                 "On Titan, raindrops are made of methane. They can be bigger than Earth's (about 1 cm) and fall very slowly: 1.6 meters per second. On Earth drops fall up to 9 meters per second."),
                        data = l("1,6 m/s  ·  Yer: 9 m/s", "1.6 m/s  ·  Earth: 9 m/s"),
                        source = l("E. Turtle (JHU APL), Astronomy", "E. Turtle (JHU APL), Astronomy"),
                        bipFound = l("Damcı ilə yarışsan, sən qalib gələrsən!", "If you raced a raindrop here, you'd win!") },
                    new DiscoveryDef { kind = "haze", pos = new Vector2(-22, -58), label = l("Hava zondu", "Air probe"),
                        title = l("Narıncı duman", "Orange haze"),
                        text = l("Titanın havası Yerdəkindən 10 dəfə hündürdür (600 km) və əsasən azotdur (95%), bir az da metan (5%). Günəş işığı metanı parçalayır və narıncı duman yaranır. Səthdə təzyiq Yerdəkindən 60% çoxdur — elə suyun 15 metr dərinliyindəki kimi.",
                                 "Titan's air reaches 10 times higher than Earth's (600 km) and is mostly nitrogen (95%) with some methane (5%). Sunlight breaks up methane and makes an orange haze. Surface pressure is 60% higher than Earth's — like being 15 meters underwater."),
                        data = l("95% azot  ·  5% metan", "95% nitrogen  ·  5% methane"),
                        source = l("NASA Titan Facts", "NASA Titan Facts"),
                        bipFound = l("Saturn başımızın üstündədir, amma duman onu gizlədir!", "Saturn is right above us, but the haze hides it!") },
                    new DiscoveryDef { kind = "pebbles", pos = new Vector2(64, -4), label = l("Buz daşları", "Ice pebbles"),
                        title = l("Huygens-in enişi", "Where Huygens landed"),
                        text = l("2005-ci ildə Huygens zondu Titana endi — bu, xarici Günəş sistemində ilk eniş idi. Şəkillərdə bir neçə santimetrlik buz daşları göründü. −179 °C-də su buzu daş kimi bərk olur, torpaq isə yaş qum kimidir.",
                                 "In 2005 the Huygens probe landed on Titan — the first landing in the outer solar system. Its pictures showed ice pebbles a few centimeters across. At −179 °C water ice is as hard as rock, and the ground is like wet sand."),
                        data = l("Eniş: 14 yanvar 2005", "Landing: 14 January 2005"),
                        source = l("ESA Huygens", "ESA Huygens"),
                        bipFound = l("Bu daşları maye yuyub hamarlayıb — Titanda çaylar var!", "Liquid smoothed these pebbles — Titan has rivers!") },
                }
            },
        };

        // ------------------------------------------------------------ map bodies
        public static readonly PlanetInfo[] Planets =
        {
            new PlanetInfo { id = "mercury", name = l("Merkuri", "Mercury"), color = Gfx.Hex("#a39e98"), size = 0.55f, orbit = 9f, angle = 30f,
                blurb = l("Günəşə ən yaxın və ən kiçik planet. Havası yoxdur: gündüz çox isti, gecə çox soyuq olur.", "The smallest planet and the closest to the Sun. It has no air: days are very hot and nights very cold."),
                why = l("Günəşə çox yaxındır — enmək üçün çoxlu yanacaq və istidən qoruyucu lazımdır.", "It is very close to the Sun — landing needs lots of fuel and heat protection."),
                gravity = 3.7f, temp = l("+167 °C", "+167 °C"), day = l("176 Yer günü", "176 Earth days"), sunlight = l("3 dəqiqə", "3 minutes"), moons = "0", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "venus", name = l("Venera", "Venus"), color = Gfx.Hex("#e8c88a"), size = 0.9f, orbit = 13f, angle = 140f,
                blurb = l("Ən isti planet: qalın karbon qazı havası istini saxlayır. Buludları turşudandır.", "The hottest planet: its thick carbon dioxide air traps heat. Its clouds are made of acid."),
                why = l("Təzyiq Yerdəkindən 92 dəfə çoxdur — dənizin 900 metr dərinliyi kimi. Ora enən robotlar bir-iki saatdan çox dözməyib.", "The pressure is 92 times Earth's — like 900 meters under the sea. Robots that landed there lasted only an hour or two."),
                gravity = 8.9f, temp = l("+464 °C", "+464 °C"), day = l("117 Yer günü", "117 Earth days"), sunlight = l("6 dəqiqə", "6 minutes"), moons = "0", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "earth", name = l("Yer", "Earth"), color = Gfx.Hex("#3d7bd9"), size = 1f, orbit = 18f, angle = 250f,
                blurb = l("Bizim evimiz! Maye su, nəfəs aldığımız hava və həyat olan yeganə məlum planet.", "Our home! The only known planet with liquid water on the surface, air we can breathe, and life."),
                why = l("Səyahət buradan başlayır. Ay Yerin peykidir — ona toxun!", "Every trip starts here. The Moon is Earth's moon — tap it!"),
                gravity = 9.8f, temp = l("+15 °C", "+15 °C"), day = l("24 saat", "24 hours"), sunlight = l("8 dəqiqə 20 saniyə", "8 minutes 20 seconds"), moons = "1", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "moon", name = l("Ay", "The Moon"), color = Gfx.Hex("#b9bbc0"), size = 0.3f, orbit = 1.6f, angle = 0f, parent = "earth", worldId = "moon",
                blurb = l("Yerin peyki. Havası yoxdur, cazibəsi 6 dəfə zəifdir. Qütblərində buz var.", "Earth's moon. No air, and gravity 6 times weaker. There is ice at its poles."),
                gravity = 1.6f, temp = l("+127 / −173 °C", "+127 / −173 °C"), day = l("29,5 Yer günü", "29.5 Earth days"), sunlight = l("8 dəqiqə 20 saniyə", "8 minutes 20 seconds"), moons = "—", source = l("NASA", "NASA") },
            new PlanetInfo { id = "mars", name = l("Mars", "Mars"), color = Gfx.Hex("#c8643c"), size = 0.7f, orbit = 24f, angle = 330f, worldId = "mars",
                blurb = l("Qırmızı planet. Seyrək hava, toz fırtınaları və qədim göl izləri.", "The red planet. Thin air, dust storms and traces of ancient lakes."),
                gravity = 3.7f, temp = l("−65 °C", "−65 °C"), day = l("≈ 24 saat 40 dəq", "≈ 24 h 40 min"), sunlight = l("13 dəqiqə", "13 minutes"), moons = "2", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "jupiter", name = l("Yupiter", "Jupiter"), color = Gfx.Hex("#d9b48a"), size = 2.6f, orbit = 34f, angle = 60f,
                blurb = l("Ən böyük planet. Böyük Qırmızı Ləkə Yerdən böyük fırtınadır.", "The biggest planet. The Great Red Spot is a storm bigger than Earth."),
                why = l("Bərk səthi yoxdur — qaz və maye nəhəngdir. Amma peyki Avropaya enə bilərik!", "It has no solid surface — it is a giant of gas and liquid. But we can land on its moon Europa!"),
                gravity = 23.1f, temp = l("−110 °C", "−110 °C"), day = l("9 saat 55 dəq", "9 h 55 min"), sunlight = l("43 dəqiqə", "43 minutes"), moons = "100+", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "europa", name = l("Avropa", "Europa"), color = Gfx.Hex("#e9e2d4"), size = 0.28f, orbit = 3.4f, angle = 200f, parent = "jupiter", worldId = "europa",
                blurb = l("Yupiterin buz peyki. Buzun altında nəhəng okean var.", "Jupiter's icy moon. A huge ocean hides under its ice."),
                gravity = 1.3f, temp = l("Buz daş kimi bərk", "Ice hard as rock"), day = l("3,5 Yer günü", "3.5 Earth days"), sunlight = l("43 dəqiqə", "43 minutes"), moons = "—", source = l("NASA", "NASA") },
            new PlanetInfo { id = "saturn", name = l("Saturn", "Saturn"), color = Gfx.Hex("#e3cf9a"), size = 2.2f, orbit = 45f, angle = 175f,
                blurb = l("Halqaları milyardlarla buz və daş parçasındandır. Saturn elə yüngüldür ki, nəhəng vannada üzərdi!", "Its rings are billions of pieces of ice and rock. Saturn is so light it would float in a giant bathtub!"),
                why = l("Bərk səthi yoxdur. Amma peyki Titana enə bilərik!", "It has no solid surface. But we can land on its moon Titan!"),
                gravity = 9.0f, temp = l("−140 °C", "−140 °C"), day = l("10 saat 40 dəq", "10 h 40 min"), sunlight = l("1 saat 20 dəq", "1 h 20 min"), moons = "290+", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "titan", name = l("Titan", "Titan"), color = Gfx.Hex("#e0a050"), size = 0.36f, orbit = 3.6f, angle = 40f, parent = "saturn", worldId = "titan",
                blurb = l("Saturnun ən böyük peyki. Qalın narıncı hava, metan gölləri və yağışları.", "Saturn's largest moon. Thick orange air, methane lakes and rain."),
                gravity = 1.35f, temp = l("−179 °C", "−179 °C"), day = l("15 gün 22 saat", "15 days 22 hours"), sunlight = l("1 saat 20 dəq", "1 h 20 min"), moons = "—", source = l("NASA", "NASA") },
            new PlanetInfo { id = "uranus", name = l("Uran", "Uranus"), color = Gfx.Hex("#9fe3e6"), size = 1.5f, orbit = 55f, angle = 285f,
                blurb = l("Yan üstə fırlanır — sanki yuvarlanan top! Mavi-yaşıl rəngi metan qazındandır.", "It spins on its side — like a rolling ball! Its blue-green color comes from methane gas."),
                why = l("Buz nəhəngidir: bərk səthi yoxdur və çox uzaqdır.", "It is an ice giant: no solid surface, and very far away."),
                gravity = 8.7f, temp = l("−195 °C", "−195 °C"), day = l("17 saat", "17 hours"), sunlight = l("2 saat 40 dəq", "2 h 40 min"), moons = "28", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
            new PlanetInfo { id = "neptune", name = l("Neptun", "Neptune"), color = Gfx.Hex("#4a6fe3"), size = 1.45f, orbit = 64f, angle = 110f,
                blurb = l("Günəşdən ən uzaq planet. Burada Günəş sistemindəki ən güclü küləklər əsir.", "The planet farthest from the Sun. The strongest winds in the solar system blow here."),
                why = l("Bərk səthi yoxdur və çox uzaqdır: Günəş işığı ora 4 saata çatır.", "No solid surface, and very far away: sunlight takes 4 hours to get there."),
                gravity = 11.0f, temp = l("−200 °C", "−200 °C"), day = l("16 saat", "16 hours"), sunlight = l("4 saat 10 dəq", "4 h 10 min"), moons = "16", source = l("NASA Planetary Fact Sheet", "NASA Planetary Fact Sheet") },
        };

        // A world opens once the world before it (in Worlds order) has this many saved discoveries.
        public const int UnlockNeed = 4;

        public static int Index(string id) { for (int i = 0; i < Worlds.Length; i++) if (Worlds[i].id == id) return i; return -1; }

        public static WorldDef Previous(string id) { int i = Index(id); return i > 0 ? Worlds[i - 1] : null; }

        // Team decision (hackathon): every world open so judges can jump anywhere. Set to false for unlock gating (UnlockNeed finds on the previous world).
        public static bool UnlockAll = true;
        public static bool Unlocked(string id) { if (UnlockAll) return true; var p = Previous(id); return p == null || Save.FoundCount(p.id) >= UnlockNeed; }

        public static int MaxDisc { get { int m = 0; foreach (var w in Worlds) m = Mathf.Max(m, w.disc.Length); return m; } }

        public static PlanetInfo Planet(string id)
        {
            foreach (var p in Planets) if (p.id == id) return p;
            return null;
        }

        // ------------------------------------------------------------ Bip lines
        public static readonly L BipO2Low = l("Oksigen azalır! Gəl bazaya qayıdaq.", "Oxygen is getting low! Let's head back to base.");
        public static readonly L BipO2Critical = l("Oksigen çox azdır! Tez bazaya!", "Oxygen is very low! Hurry to the base!");
        public static readonly L BipPowerLow = l("Enerji azdır. Jetpakdan az istifadə et.", "Power is low. Use the jetpack less.");
        public static readonly L BipRadHigh = l("Radiasiya dozası artır. Vaxtı boşa keçirməyək!", "Your radiation dose is rising. Let's not waste time!");
        public static readonly L BipRefill = l("Bazadasan: oksigen və enerji dolur, radiasiya da yoxdur.", "You're at the base: oxygen and power refill, and there's no radiation.");
        public static readonly L BipVestHint = l("Radiasiya güclüdür — bazada qalxan jiletini taxmağı düşün!", "Radiation is high — consider putting on the shield vest at the base!");
        public static readonly L BipVestOn = l("Qalxan jileti taxıldı: radiasiya 2 dəfədən çox az olacaq. Amma ağırdır — yavaş qaçacaqsan, alçaq tullanacaqsan.", "Shield vest on: radiation will be more than 2 times lower. But it's heavy — you'll run slower and jump lower.");
        public static readonly L BipVestOff = l("Jileti çıxardın: yüngülsən, amma radiasiyadan az qorunursan.", "Vest off: you're lighter, but less protected from radiation.");
        public static readonly L BipBoundary = l("Siqnal zəifləyir — bazadan çox uzaqlaşma!", "The signal is getting weak — don't go too far from the base!");
        public static readonly L BipLake = l("Dayan! Metan dənizi −179 °C-dir, orada ayaq basmaq olmaz. Amma üstündən süzülə bilərsən!", "Stop! The methane sea is −179 °C — you can't walk there. But you can glide over it!");
        public static readonly L BipLakeRescue = l("Az qala dənizə düşürdün! Səni sahilə qaytardım.", "You almost fell into the sea! I carried you back to the shore.");
        public static readonly L BipDustDevil = l("Toz burulğanı! Külək tozu silib apardı — enerji +15. 2009-da külək Spirit roverinin panellərini də belə təmizləmişdi.", "A dust devil! The wind blew the dust off — power +15. In 2009 wind cleaned the Spirit rover's solar panels the same way.");
        public static readonly L BipPlume = l("Bax! Su buxarı fontanı! Alimlər düşünür ki, Avropada belə fontanlar ola bilər.", "Look! A water vapor plume! Scientists think Europa might have plumes like this.");
        public static readonly L BipStormWarn = l("Günəşdə partlayış oldu! Hissəciklər tezliklə çatacaq — bazaya və ya mağaraya qaç!", "An explosion on the Sun! Particles will arrive soon — run to the base or a cave!");
        public static readonly L BipStormEnd = l("Fırtına keçdi. Davam edə bilərik!", "The storm is over. We can keep exploring!");
        public static readonly L BipDustWarn = l("Toz fırtınası gəlir! Günəş zəifləməmiş enerjini bazada doldur.", "A dust storm is coming! Charge your power at the base before the Sun goes dim.");
        public static readonly L BipDustStorm = l("Toz fırtınası başladı! Günəş zəifləyir — bazada enerji yavaş dolacaq.", "A dust storm has started! The Sun gets dim — power will refill slowly at the base.");
        public static readonly L BipDustStormEnd = l("Toz fırtınası keçdi. Günəş enerjisi normallaşır!", "Dust storm has passed. Solar power is back to normal!");
        public static readonly L BipRain = l("Metan yağışı! Damcılara bax — necə yavaş düşürlər.", "Methane rain! Look at the drops — see how slowly they fall.");
        public static readonly L BipAllFound = l("Hamısını tapdın! Bazaya qayıt və missiyanı bitir.", "You found them all! Go back to the base and finish the mission.");
        public static readonly L BipNear = l("Yaxındayıq! Skan düyməsini bas.", "We're close! Press the scan button.");
        public static readonly L BipHello = l("Yerə \"Salam!\" göndərirəm...", "Sending \"Hello!\" to Earth...");
        public static readonly L BipJetEmpty = l("Enerji bitdi — jetpak işləmir!", "Out of power — the jetpack won't work!");
        public static readonly L BipDark = l("Burada qaranlıqdır — fənəri yandırdım.", "It's dark here — I switched on your lamp.");
    }
}
