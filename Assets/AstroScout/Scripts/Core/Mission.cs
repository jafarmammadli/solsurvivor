using UnityEngine;

namespace AstroScout
{
    // One visit to a world: oxygen, power, radiation dose, hazards, scanning and discoveries.
    public class Mission
    {
        public WorldScene w; public Astronaut a; public Robot bip; public HUD hud;
        public float o2 = 100f, power = 100f, dose = 0f;
        public int rescues, newFinds, powerOuts;
        public const int MaxRescues = 3;
        public bool locked, scanning, inBase, atVest, sheltered, over;
        public Poi candidate; public float scanProgress; Poi scanPoi;
        public float elapsed, o2Back;
        // score: points per find (x combo for quick finds in a row), bonuses for perfect scans, storms, goals
        public int score, combo = 1, perfects, stormsSurvived;
        public float doseSaved;                     // dose the base / cave kept off you this run
        public bool[] goalDone = new bool[3];
        public const float ComboWindow = 25f, PerfectA = 0.55f, PerfectB = 0.78f, RefillO2 = 22f, RefillPow = 16f;
        float lastFindAt = -999f, stormTime, stormShelter, glideRun; bool perfectTried;   // o2Back: oxygen % per second while running home (HUD uses it for the return warning)

        // hazards
        public int hazardPhase; float hazardTimer; float beepTimer; public bool stormActive, dustActive;   // hazardPhase: 0 calm, 1 warning, 2 active, 3 all clear
        public const float VestRad = 0.3f, ClearTime = 2.5f;   // vest lets 30% of the radiation through; all-clear lasts 2.5 s
        // real-timing solar storms (Save.RealStorms): a storm arriving now, else a replay of the real flare timeline
        bool realMode, liveNow; int planVersion = -1, planIdx;
        System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, SpaceWeather.Ev>> plan;
        SpaceWeather.Ev liveEv; bool saidReal;
        float rainTimer; float fogNow;
        float lakeCd, boundaryCd, devilCd;
        bool saidO2Low, saidO2Crit, saidPowLow, saidRad, saidDark, saidCold, saidPlume, saidAll, saidRain, tipCompass, saidJetEmpty, saidVestHint;

        // Scan-to-Survive: suit mods unlocked by discoveries (Data: DiscoveryDef.mod, WorldDef.tool; Save.HasMod)
        public bool toolOn;
        public int iceExtracts;
        public float shieldSec, armorSec, moxieO2, stormSecTotal, stormShelterTotal;   // for the NGSS log
        public const float IceCooldown = 20f;
        float iceCd; string modSay;
        Poi cracks;
        public string Tool { get { return w.def.tool != null && Save.HasMod(w.def.tool) ? w.def.tool : null; } }
        public bool AtIce { get { var p = a.transform.position; return w.psr != null && Save.HasMod("ice") && w.InDark(p) && !w.InPit(p); } }
        // the action melts ice only when it would help; otherwise it falls through to the suit mod (so the shield still toggles in the crater)
        public bool IceNow { get { return AtIce && iceCd <= 0f && o2 < 95f; } }

        // Forecaster (Moon): you predict when a real DONKI CME reaches you; the storm then comes at the real time.
        // Guess too late and the warning shrinks to FcLateWarn; guess too early and you shelter for nothing.
        public bool forecastNeeded; public SpaceWeather.Ev fcEv; public float fcTrueH, fcGuessH = -1f;
        float fcGuessAt, fcWarn; bool fcSet, fcPending;
        public const float FcLateWarn = 6f, FcTolerance = 0.25f;
        // ponytail: linear hours -> mission seconds, clamped so every CME lands in a 1-2.5 min visit; tune here
        static float FcSec(float h) { return Mathf.Clamp(45f + h * 1.2f, 60f, 150f); }
        public bool FcGood { get { return Mathf.Abs(fcGuessH - fcTrueH) <= fcTrueH * FcTolerance; } }
        // seconds until YOUR forecast says the storm hits (NaN when no forecast is running)
        public float ForecastEta { get { return fcPending && hazardPhase == 0 ? fcGuessAt - elapsed : float.NaN; } }

        public float[] ForecastOptions()
        {
            var o = new[] { fcTrueH, fcTrueH * 0.5f, fcTrueH * 2f };
            for (int i = o.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); float t = o[i]; o[i] = o[j]; o[j] = t; }
            return o;
        }

        public void SetForecast(float h)
        {
            fcGuessH = h; fcSet = true; fcPending = true;
            SpaceWeather.Use(fcEv);   // this CME sets the storm's strength and the HUD line
            fcWarn = h > fcTrueH * (1f + FcTolerance) ? FcLateWarn : SpaceWeather.StormWarnTime;
            hazardTimer = Mathf.Max(5f, FcSec(fcTrueH) - fcWarn);   // the storm hits at the real time either way
            fcGuessAt = elapsed + FcSec(h);
            hud.Say(Loc.T("fc_set"));
        }

        void ForecastReveal()
        {
            fcPending = false;
            string speed = Mathf.RoundToInt(fcEv.speed).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            hud.Say(Loc.F(FcGood ? "fc_good" : "fc_off", Mathf.RoundToInt(fcGuessH), Loc.Num(fcTrueH, 1), speed), true);
            if (FcGood) Award(300, "pts_forecast");
        }

        public System.Action<Poi> OnDiscover;
        public System.Action OnDoseFull, OnRescueLimit;

        public void Begin()
        {
            o2 = 100f; power = 100f; dose = 0f; rescues = 0; newFinds = 0; powerOuts = 0; elapsed = 0f;
            score = 0; combo = 1; perfects = 0; stormsSurvived = 0; doseSaved = 0f; goalDone = new bool[3]; lastFindAt = -999f; glideRun = 0f;
            locked = false; scanning = false; over = false; stormActive = false; dustActive = false; hazardPhase = 0;
            toolOn = false; iceExtracts = 0; shieldSec = armorSec = moxieO2 = stormSecTotal = stormShelterTotal = 0f; iceCd = 0f; modSay = null;
            cracks = w.pois.Find(q => q.def.kind == "cracks");
            // first hazard comes at a random time so it isn't the same every visit.
            // Moon's storm stays late (>= 90 s) so the first world still feels like a tutorial.
            hazardTimer = w.def.hazard == Hazard.SolarStorm ? Random.Range(90f, 110f) : w.def.hazard == Hazard.DustStorm ? Random.Range(80f, 115f) : 9999f;
            saidReal = false;
            forecastNeeded = fcSet = fcPending = false; fcGuessH = -1f;
            if (w.def.hazard == Hazard.SolarStorm) PlanStorms(true);
            if (w.def.hazard == Hazard.SolarStorm && !Save.RealStorms && SpaceWeather.ForecastCme(out fcEv))
            {
                forecastNeeded = true;   // Game shows the forecast panel; SetForecast starts the clock
                fcTrueH = (float)SpaceWeather.TransitHours(fcEv.speed);
            }
            rainTimer = Random.Range(35f, 55f);
            fogNow = w.def.fogEnd;
            a.gravity = w.def.gravity; a.titanWings = w.def.glide; a.canJet = !w.def.glide;
            a.OnJump = () => { Sfx.Jump(); };
            a.OnLand = impact => OnLand(impact);
            a.OnStep = p =>
            {
                if (w.def.noPrints) return;
                var n = w.land.Normal(p.x, p.z);
                w.prints.Add(new Vector3(p.x, w.land.Height(p.x, p.z), p.z), a.yaw, n);
                if (a.gravity > 2.5f) Sfx.Step();
            };
            hud.Say(w.def.intro);
            if (!string.IsNullOrEmpty(w.def.tip)) hud.Say(w.def.tip);
            foreach (var poi in w.pois) if (poi.def.auto) { hud.Say(Loc.F("tip_auto", (string)poi.def.label)); break; }
            w.streaks.Set(false);
        }

        void OnLand(float impact)
        {
            Sfx.Land(impact / 4f);
            if (over) return;
            foreach (var g in w.pois)
            {
                if (g.found || !g.def.auto) continue;
                if (g.def.kind == "gravity" && a.airTime > 0.8f) Discover(g);
                else if (g.def.kind == "fly" && a.glideTime > 1.4f) Discover(g);
            }
        }

        public void Discover(Poi p)
        {
            if (p.found) return;
            p.found = true;
            p.firstTime = !Save.IsFound(w.def.id, p.index);
            if (p.firstTime) newFinds++;
            Save.SetFound(w.def.id, p.index);
            combo = elapsed - lastFindAt < ComboWindow ? Mathf.Min(4, combo + 1) : 1;
            lastFindAt = elapsed;
            int pts = (100 + (p.firstTime ? 50 : 0)) * combo;
            score += pts;
            hud.Points(pts, combo > 1 ? Loc.F("pts_combo", combo) : Loc.T("pts_find"));
            if (p.def.kind == "vault" && a.vest) Goal("vault_vest");
            w.SetFoundLook(p);
            // the chime is played by Game.DiscoveryRoutine (pitched up per find); playing it here too made it sound twice
            o2 = Mathf.Min(100f, o2 + p.def.o2Gain); power = Mathf.Min(100f, power + p.def.powGain);
            if (!string.IsNullOrEmpty(p.def.mod)) { Save.SetMod(p.def.mod); modSay = Loc.T("modgot_" + p.def.mod); }
            if (OnDiscover != null) OnDiscover(p);
        }

        public void Award(int pts, string key)
        {
            score += pts;
            hud.Points(pts, Loc.T(key));
        }

        // A bonus goal of this world (WorldDef.goals) is done: points, a tick in the HUD.
        public void Goal(string key)
        {
            if (w.def.goals == null) return;
            int i = System.Array.IndexOf(w.def.goals, key);
            if (i < 0 || goalDone[i]) return;
            goalDone[i] = true;
            Award(250, "pts_goal");
            hud.GoalTick(i);
            Sfx.Perfect();
        }

        // Goals that can only be judged at the end, plus the "came back with air" bonus.
        public void Finish(bool failed)
        {
            LogNgss(failed);
            if (failed) return;
            int found = w.FoundCount(), total = w.pois.Count;
            if (elapsed < 180f && found * 2 >= total) Goal("fast");
            if (found >= total && rescues == 0) Goal("all_no_rescue");
            if (w.def.starDose > 0f && dose < w.def.starDose && found * 2 >= total) Goal("low_dose");
            if (o2 > 30f) Award(200, "pts_o2");
        }

        // One line of learning evidence per visit (Save.LogNgss): the survival decisions behind three NGSS ideas.
        [System.Serializable] class NgssRecord
        {
            public string utc, world, outcome, mods; public float gravity, seconds; public int found, total, rescues, stormsSurvived, iceExtracts;
            public float stormSec, stormShelterSec, doseSaved, dose, shieldSec, armorSec, moxieO2;
            public float forecastH = -1f, trueH = -1f;   // Forecaster: the child's CME arrival guess vs distance / speed
            public string[] standards = { "MS-PS4-2: shielding against solar radiation (pit / shield / vault)", "MS-ETS1-1: trading power for oxygen or protection", "MS-ESS1-2: moving under each world's real gravity" };
        }

        void LogNgss(bool failed)
        {
            var mods = new System.Collections.Generic.List<string>();
            foreach (var d in w.def.disc) if (!string.IsNullOrEmpty(d.mod) && Save.HasMod(d.mod)) mods.Add(d.mod);
            Save.LogNgss(JsonUtility.ToJson(new NgssRecord {
                utc = System.DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture), world = w.def.id, outcome = failed ? "failed" : "finished",
                mods = string.Join(",", mods.ToArray()), gravity = w.def.gravity, seconds = elapsed, found = w.FoundCount(), total = w.pois.Count, rescues = rescues,
                stormsSurvived = stormsSurvived, iceExtracts = iceExtracts, stormSec = stormSecTotal, stormShelterSec = stormShelterTotal, doseSaved = doseSaved, dose = dose,
                shieldSec = shieldSec, armorSec = armorSec, moxieO2 = moxieO2,
                forecastH = fcSet ? fcGuessH : -1f, trueH = fcSet ? fcTrueH : -1f }));
        }

        // Shelter panel numbers
        public float O2Refill { get { return o2 < 99.5f ? RefillO2 : 0f; } }
        public float PowRefill { get { return power < 99.5f ? RefillPow * (dustActive ? 0.4f : 1f) : 0f; } }
        // seconds until the next storm hits (warning included), or -1 when none is coming
        public float HazardEta
        {
            get
            {
                if (w.def.hazard != Hazard.SolarStorm && w.def.hazard != Hazard.DustStorm) return -1f;
                if (hazardPhase == 0 && fcPending) return Mathf.Max(0f, fcGuessAt - elapsed);   // your forecast, not the truth
                if (hazardPhase == 0) return hazardTimer + (w.def.hazard == Hazard.SolarStorm ? SpaceWeather.StormWarnTime : 15f);
                return hazardPhase == 1 ? hazardTimer : -1f;
            }
        }
        public bool PerfectZone { get { return scanning && !perfectTried && scanProgress >= PerfectA && scanProgress <= PerfectB; } }

        public void AfterCard(Poi p)
        {
            if (modSay != null) { hud.Say(modSay, true); modSay = null; Sfx.Perfect(); }
            hud.Say(p.def.bipFound);
            if (!saidAll && w.FoundCount() >= w.pois.Count) { saidAll = true; hud.Say(Data.BipAllFound); }
        }

        // E / F / the tool button away from the base: crack oxygen out of polar ice, else switch the suit mod
        public void Action()
        {
            if (over || locked) return;
            if (IceNow || (AtIce && Tool == null))
            {
                if (iceCd > 0f) { hud.Say(Loc.F("ice_wait", Mathf.CeilToInt(iceCd)), true); return; }
                if (o2 >= 95f) { hud.Say(Loc.T("ice_full"), true); return; }
                if (power < 8f) { hud.Say(Data.BipPowerLow, true); return; }
                iceCd = IceCooldown; iceExtracts++;
                o2 = Mathf.Min(100f, o2 + 15f); power -= 8f;
                hud.Say(Loc.T("ice_done"), true); Sfx.Refill();
                return;
            }
            if (Tool == null) return;
            toolOn = !toolOn;
            hud.Say(Loc.T("mod_" + Tool) + ": " + Loc.T(toolOn ? "tool_on" : "tool_off"), true);
        }

        // where the storm compass points: the cave only once the LRO pit discovery has pinned it
        public Vector3 NearestShelter(Vector3 p)
        {
            return w.pit == null || Save.HasMod("pin") ? w.NearestShelter(p) : w.Ground(w.padCenter.x, w.padCenter.y);
        }

        public void ToggleVest()
        {
            a.vest = !a.vest;
            hud.Say(a.vest ? Data.BipVestOn : Data.BipVestOff, true);
        }

        public void Tick(float dt)
        {
            if (over) return;
            elapsed += dt;
            Vector3 p = a.transform.position;
            bool low = p.y < w.land.Height(p.x, p.z) + 3f;   // hovering above the base or cave doesn't count
            inBase = low && w.InBase(p); sheltered = low && w.Sheltered(p); atVest = w.AtVest(p);

            // ---- oxygen & power
            float o2k = w.def.o2Drain * (a.vest ? 1.15f : 1f) * (power <= 0f ? 1.4f : 1f);
            float o2Use = (0.30f + a.speed01 * 0.45f + (a.jetting ? 0.2f : 0f) + (a.gliding ? 0.1f : 0f)) * o2k;
            o2Back = 0.75f * o2k;
            float jet = a.jetting ? 6f * (a.gravity + 4.5f) / 6.1f * (Save.HasMod("rotor") ? 0.7f : 1f) : 0f;
            string tool = toolOn ? Tool : null;
            bool inPit = w.InPit(p);
            iceCd -= dt;
            if (inBase)
            {
                if (o2 < 99f || power < 99f) { if (Mathf.Repeat(elapsed, 3f) < dt) Sfx.Refill(); }
                o2 = Mathf.Min(100f, o2 + RefillO2 * dt);
                power = Mathf.Min(100f, power + RefillPow * dt * (dustActive ? 0.4f : 1f));
                if (power > 30f) saidPowLow = false;
                if (o2 > 50f) { saidO2Low = false; saidO2Crit = false; }
            }
            else
            {
                o2 -= o2Use * dt;
                // the shaded pit floor stays near +17 C (LRO): heater and lamp barely work there
                float heat = (w.def.heater * (Save.HasMod("insul") ? 0.6f : 1f) + (w.InDark(p) ? 0.35f : 0f)) * (inPit ? 0.2f : 1f);
                float toolPow = tool == "shield" ? 0.5f : tool == "moxie" ? 0.6f : tool == "armor" ? 0.4f : 0f;
                power -= (heat + jet + toolPow) * dt;
                if (tool == "moxie" && power > 0f) { float g = 0.5f * (dustActive ? 0.4f : 1f) * dt; o2 += g; moxieO2 += g; }
            }
            if (power <= 0f && toolOn) { toolOn = false; tool = null; hud.Say(Loc.T("tool_nopower"), true); }
            a.speedMul = tool == "armor" ? 0.85f : 1f;
            a.glideSink = Save.HasMod("glide") ? -0.6f : -1f;
            bool wasOut = power <= 0f;
            o2 = Mathf.Clamp(o2, 0f, 100f); power = Mathf.Clamp(power, 0f, 100f);
            if (power <= 0f && !wasOut) powerOuts++;
            if (power <= 0f && a.jetting && !saidJetEmpty) { saidJetEmpty = true; hud.Say(Data.BipJetEmpty, true); }
            if (power > 10f) saidJetEmpty = false;

            // ---- radiation
            // the storm multiplier ramps back down during the all-clear phase instead of snapping off
            float storm = stormActive ? SpaceWeather.StormRadMult : hazardPhase == 3 && w.def.hazard == Hazard.SolarStorm ? Mathf.Lerp(1f, SpaceWeather.StormRadMult, hazardTimer / ClearTime) : 1f;
            float rate = w.def.radRate * (a.vest ? VestRad : 1f) * storm;
            if (tool == "shield" || tool == "armor") rate *= 0.5f;
            if (cracks != null && Save.HasMod("quiet") && (cracks.pos - p).sqrMagnitude < 64f) rate *= 0.3f;   // radiation-quiet crevice
            if (tool == "shield" && !inBase) shieldSec += dt;
            if (tool == "armor" && !inBase) armorSec += dt;
            if (!sheltered) dose += rate * dt;
            else doseSaved += rate * dt;
            if (stormActive) { stormTime += dt; stormSecTotal += dt; if (sheltered) { stormShelter += dt; stormShelterTotal += dt; } }

            // Titan: one long glide is a goal
            glideRun = a.gliding ? glideRun + dt : 0f;
            if (glideRun > 3f) Goal("glide3");

            // ---- lamp in the dark
            bool dark = w.InDark(p);
            a.SetLamp((dark || w.def.hazeLamp) && power > 0f);
            if (dark && !saidDark) { saidDark = true; hud.Say(Data.BipDark); }

            // ---- warnings
            if (o2 < 30f && !saidO2Low) { saidO2Low = true; hud.Say(Data.BipO2Low, true); Sfx.Warn(); }
            if (o2 < 15f && !saidO2Crit) { saidO2Crit = true; hud.Say(Data.BipO2Critical, true); Sfx.Warn(); }
            if (power < 20f && !saidPowLow) { saidPowLow = true; hud.Say(Data.BipPowerLow); }
            if (dose > 60f && !saidRad) { saidRad = true; hud.Say(Data.BipRadHigh, true); Sfx.Warn(); }
            if (!saidVestHint && w.def.hazard == Hazard.Radiation && dose > 20f && !a.vest) { saidVestHint = true; hud.Say(Data.BipVestHint, true); }
            if (!tipCompass && elapsed > 14f) { tipCompass = true; hud.Say(Loc.T("tip_compass")); }

            boundaryCd -= dt; lakeCd -= dt; devilCd -= dt;
            if (new Vector2(p.x, p.z).magnitude > 120f && boundaryCd <= 0f) { boundaryCd = 12f; hud.Say(Data.BipBoundary, true); }

            // ---- Titan sea: you can't walk into liquid methane
            if (w.lake != null && w.land.InLake(p.x, p.z))
            {
                if (a.grounded || p.y < w.land.seaLevel + 0.4f)
                {
                    Vector2 q = new Vector2(p.x, p.z), dir = (q - w.lake.c).normalized;
                    for (int i = 0; i < 160 && w.land.InLake(q.x, q.y); i++) q += dir;
                    q += dir * 1.5f;
                    a.Place(w.Ground(q.x, q.y), a.yaw);
                    if (lakeCd <= 0f) { lakeCd = 6f; hud.Say(a.airTime > 0.5f ? Data.BipLakeRescue : Data.BipLake, true); }
                }
            }

            // ---- Mars dust devils clean the solar panels
            var dd = w.DevilAt(p);
            if (dd != null)
            {
                dd.cooldown = 25f; power = Mathf.Min(100f, power + 15f);
                Goal("devil");
                hud.Say(devilCd <= 0f ? (string)Data.BipDustDevil : Loc.T("power_bonus"), true);
                devilCd = 120f;
            }

            // ---- Europa plumes
            if (!saidPlume && w.AnyPlumeErupting(p, 140f)) { saidPlume = true; hud.Say(Data.BipPlume); }

            Hazards(dt);
            a.dusty = dustActive;

            // ---- scanning
            candidate = locked ? null : w.ScanCandidate(p);
            if (!scanning && candidate != null && GameInput.ScanDown) StartScan(candidate);
            else if (!scanning && !locked && candidate == null && GameInput.ScanDown)
            {
                // E / X also works the base buttons, so keyboard and gamepad players can use them
                if (atVest) ToggleVest();
                else if (inBase && w.FoundCount() > 0) Game.I.FinishMission();
                else if (!inBase) Action();
            }
            else if (scanning && GameInput.ScanDown && scanProgress > 0.05f)
            {
                // timing scan: a press inside the green zone finishes it now with a bonus; one try per scan
                if (PerfectZone) { perfects++; Award(150, "pts_perfect"); Sfx.Perfect(); CompleteScan(); }
                else perfectTried = true;
            }
            if (scanning && (GameInput.Move.sqrMagnitude > 0.25f || GameInput.JumpDown)) CancelScan();
            if (scanning)
            {
                scanProgress += dt / 1.5f;
                if (scanProgress >= 1f) CompleteScan();
            }

            // ---- robot mood
            int mood = 0;
            if (o2 < 30f || power < 20f || dose > 60f || hazardPhase == 1) mood = 1;
            if (o2 < 15f || dose > 85f || (stormActive && !sheltered)) mood = 2;
            bip.SetMood(mood);
            a.SetChest(o2 < 15f ? UI.Red : o2 < 30f ? UI.Orange : UI.Green);

            // ---- limits
            if (o2 <= 0f) Rescue();
            if (dose >= 100f && !over) { over = true; if (OnDoseFull != null) OnDoseFull(); }
        }

        void StartScan(Poi p)
        {
            scanning = true; locked = true; a.frozen = true; scanProgress = 0f; scanPoi = p; perfectTried = false;
            bip.scanning = true; bip.scanTarget = p.pos + Vector3.up * 0.6f;
            Sfx.Scan();
            if (p.def.kind == "antenna") { hud.Say(Data.BipHello, true); Sfx.Radio(); }
        }

        void CompleteScan()
        {
            scanning = false; locked = false; a.frozen = false; bip.scanning = false;
            var poi = scanPoi; scanPoi = null;
            power = Mathf.Max(0f, power - 3f);   // paid on success, so a scan cancelled by moving costs nothing
            Discover(poi);
        }

        void CancelScan()
        {
            scanning = false; locked = false; a.frozen = false; bip.scanning = false; scanPoi = null;
        }

        public void Rescue()
        {
            if (scanning) CancelScan();
            rescues++;
            if (rescues >= MaxRescues) { over = true; if (OnRescueLimit != null) OnRescueLimit(); return; }
            Game.I.FadeRescue();
            o2 = 70f; power = Mathf.Max(power, 35f);
            saidO2Low = saidO2Crit = false;
        }

        // Stars for one run. Stars 2 and 3 need at least half the discoveries, so standing at the base earns nothing.
        public static bool[] Stars(int found, int total, int rescues, float dose, int powerOuts, float starDose)
        {
            bool half = found > 0 && found * 2 >= total;
            bool safe = starDose > 0f ? dose < starDose : powerOuts == 0;
            return new[] { found >= total, half && rescues == 0, half && safe };
        }

        // Picks which real events the Moon's storms use and when. Called at Begin and again while calm
        // if the option is toggled or the NASA fetch lands mid-mission.
        void PlanStorms(bool begin)
        {
            realMode = Save.RealStorms; planVersion = SpaceWeather.Version; plan = null; planIdx = 0; liveNow = false;
            if (!realMode) { SpaceWeather.Use(fcSet ? fcEv : SpaceWeather.Strongest); return; }
            if (SpaceWeather.TryArriving(out liveEv))
            {
                // the particles are reaching the Moon right now: storm a bit sooner, after the first tips
                liveNow = true;
                hazardTimer = begin ? Random.Range(60f, 75f) : Mathf.Min(hazardTimer, Mathf.Max(60f - elapsed, 5f));
                return;
            }
            plan = SpaceWeather.Replay(elapsed + hazardTimer);
        }

        // seconds until the next storm warning
        float NextStormIn()
        {
            if (realMode && !liveNow && plan != null && planIdx < plan.Count) return Mathf.Max(5f, plan[planIdx].Key - elapsed);
            return Random.Range(140f, 170f);
        }

        void StartStormEvent()
        {
            if (!realMode) return;
            if (liveNow) SpaceWeather.Use(liveEv, true);
            else if (plan != null && planIdx < plan.Count) SpaceWeather.Use(plan[planIdx++].Value);
            else SpaceWeather.Use(SpaceWeather.Strongest);   // replay finished: back to the strongest event
            if (!saidReal) { saidReal = true; hud.Say(Loc.F(liveNow ? "storm_live" : "storm_replay", Mathf.RoundToInt(SpaceWeather.ReplaySecPerDay))); }
        }

        static Color AllClearCol { get { return Theme.Good; } }

        void Hazards(float dt)
        {
            switch (w.def.hazard)
            {
                case Hazard.SolarStorm:
                    if (hazardPhase == 0 && (realMode != Save.RealStorms || planVersion != SpaceWeather.Version)) PlanStorms(false);
                    hazardTimer -= dt;
                    if (hazardPhase == 0 && hazardTimer <= 0f) { StartStormEvent(); hazardPhase = 1; hazardTimer = fcPending ? fcWarn : SpaceWeather.StormWarnTime; beepTimer = 4f; if (!sheltered) hud.Say(Data.BipStormWarn, true); Sfx.Warn(); }   // already safe: no "run to the base!" under a "You are sheltered" banner
                    else if (hazardPhase == 1)
                    {
                        hud.SetBanner(Loc.F("storm_in", Mathf.CeilToInt(hazardTimer)), Theme.Warn);
                        beepTimer -= dt; if (beepTimer <= 0f) { beepTimer = 4f; Sfx.Warn(); }
                        if (hazardTimer <= 0f) { hazardPhase = 2; hazardTimer = 22f; stormActive = true; w.streaks.Set(true); stormTime = 0f; stormShelter = 0f; }
                    }
                    else if (hazardPhase == 2)
                    {
                        hud.SetBanner(sheltered ? Loc.T("sheltered") : Loc.T("storm_now"), sheltered ? Theme.Good : Theme.Danger);
                        if (hazardTimer <= 0f)
                        {
                            hazardPhase = 3; hazardTimer = ClearTime; stormActive = false; w.streaks.Set(false);
                            if (stormTime > 1f && stormShelter >= stormTime * 0.6f) { stormsSurvived++; Award(300, "pts_storm"); Goal("storm_shelter"); if (SpaceWeather.IsFlare) Save.SetBestFlare(SpaceWeather.Label, SpaceWeather.PeakUtc, SpaceWeather.Strength); }
                            hud.SetBanner(Data.AllClear, AllClearCol);
                            if (fcPending) ForecastReveal(); else hud.Say(Data.BipStormEnd);   // the forecast check is the storm's last word
                        }
                    }
                    else if (hazardPhase == 3 && hazardTimer <= 0f) { hazardPhase = 0; hazardTimer = NextStormIn(); hud.SetBanner(null, Color.clear); }
                    break;
                case Hazard.DustStorm:
                    hazardTimer -= dt;
                    if (hazardPhase == 0 && hazardTimer <= 0f) { hazardPhase = 1; hazardTimer = 15f; beepTimer = 0f; hud.Say(Data.BipDustWarn, true); }
                    else if (hazardPhase == 1 && hazardTimer > 0f)
                    {
                        hud.SetBanner(Loc.F("dust_in", Mathf.CeilToInt(hazardTimer)), Theme.Warn);
                        beepTimer -= dt; if (beepTimer <= 0f) { beepTimer = 4f; Sfx.Warn(); }
                    }
                    else if (hazardPhase == 1) { hazardPhase = 2; hazardTimer = 35f; dustActive = true; hud.Say(Data.BipDustStorm, true); hud.SetBanner(null, Color.clear); }
                    else if (hazardPhase == 2 && hazardTimer <= 0f) { hazardPhase = 3; hazardTimer = ClearTime; dustActive = false; hud.Say(Data.BipDustStormEnd); hud.SetBanner(Data.AllClear, AllClearCol); }
                    else if (hazardPhase == 3 && hazardTimer <= 0f) { hazardPhase = 0; hazardTimer = Random.Range(150f, 180f); hud.SetBanner(null, Color.clear); }
                    float targetFog = dustActive ? 55f : w.def.fogEnd;
                    fogNow = Mathf.MoveTowards(fogNow, targetFog, dt * 40f);
                    w.SetFog(fogNow);
                    Game.I.sun.intensity = Mathf.MoveTowards(Game.I.sun.intensity, w.def.sunIntensity * (dustActive ? 0.45f : 1f), dt * 0.5f);
                    break;
                case Hazard.Cold:
                    if (w.rain != null)
                    {
                        rainTimer -= dt;
                        if (!w.rain.raining && rainTimer <= 0f)
                        {
                            w.rain.root.position = a.transform.position + a.transform.forward * 6f;
                            w.rain.root.position = w.Ground(w.rain.root.position.x, w.rain.root.position.z);
                            w.rain.SetRain(true); rainTimer = 28f;
                            if (!saidRain) { saidRain = true; hud.Say(Data.BipRain); }
                            if (!saidCold) { saidCold = true; bip.Talk(); }
                            Goal("rain");
                        }
                        else if (w.rain.raining && rainTimer <= 0f) { w.rain.SetRain(false); rainTimer = Random.Range(45f, 70f); }
                    }
                    break;
            }
        }
    }
}
