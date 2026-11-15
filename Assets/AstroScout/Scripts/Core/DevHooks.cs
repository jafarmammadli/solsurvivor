#if UNITY_EDITOR
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AstroScout
{
    // Editor-only test hooks: reads <project>/DevBridge/game.txt and drives the game (teleport, scan, screenshot...).
    public class DevHooks : MonoBehaviour
    {
        string dir, cmdPath;
        float next;

        void Start()
        {
            dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "DevBridge"));
            cmdPath = Path.Combine(dir, "game.txt");
            Directory.CreateDirectory(Path.Combine(dir, "shots"));
            Debug.Log("[AstroScout] DevHooks ready");
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.2f;
            if (!File.Exists(cmdPath)) return;
            string[] lines;
            try { lines = File.ReadAllLines(cmdPath); File.Delete(cmdPath); } catch { return; }
            StartCoroutine(RunAll(lines));
        }

        IEnumerator RunAll(string[] lines)
        {
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var a = line.Split(' ');
                float wait = 0f;
                try { wait = Run(a); }
                catch (System.Exception e) { Debug.LogError("[AstroScout] dev command failed: " + line + " -> " + e.Message); }
                if (a[0] == "wait") wait = F(a, 1, 1f);
                if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
                if (a[0] == "shot") yield return Shot(a.Length > 1 ? a[1] : "shot");
            }
        }

        static float F(string[] a, int i, float d) { float v; return a.Length > i && float.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : d; }

        float Run(string[] a)
        {
            var g = Game.I;
            switch (a[0])
            {
                case "title": g.GoTitle(); break;
                case "map": g.GoMap(); break;
                case "select": g.map.Select(a[1]); break;
                case "launch": g.Launch(a[1]); break;
                case "world": g.EnterWorld(a[1]); break;
                case "tp":
                    {
                        float x = F(a, 1, 0), z = F(a, 2, 0);
                        g.astro.Place(g.world.Ground(x, z), g.astro.yaw); g.bip.Snap(g.astro.transform.position + Vector3.up * 2f);
                        g.rig.Snap(g.astro, g.rig.yaw);
                        break;
                    }
                case "tpd":
                    {
                        var p = g.world.pois[(int)F(a, 1, 1)];
                        Vector3 at = p.pos + new Vector3(0, 0, -3.2f);
                        g.astro.Place(g.world.Ground(at.x, at.z), 0f); g.bip.Snap(g.astro.transform.position + Vector3.up * 2f);
                        g.rig.Snap(g.astro, 0f);
                        break;
                    }
                case "cam": g.rig.yaw = F(a, 1, g.rig.yaw); g.rig.pitch = F(a, 2, g.rig.pitch); g.rig.dist = F(a, 3, g.rig.dist); break;
                case "move": GameInput.DevStick = new Vector2(F(a, 1, 0), F(a, 2, 1)); GameInput.DevStickUntil = Time.unscaledTime + F(a, 3, 1); GameInput.DevRun = a.Length > 4 && a[4] == "run"; break;   // move x y secs [run]
                case "jump": GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + F(a, 1, 0.1f); break;
                case "scan": GameInput.DevScanTap = true; break;
                case "card": g.OpenCard(g.world.pois[(int)F(a, 1, 1)]); break;
                case "close": if (g.card.IsOpen) g.card.Close(); else g.ClosePause(); break;
                case "storm":
                    g.mission.GetType().GetField("hazardTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g.mission, 0.1f);
                    break;
                case "flare": // flare X5.0 -> test storm strength offline
                    SpaceWeather.IsFlare = true; SpaceWeather.ClassType = a[1]; SpaceWeather.Strength = Mathf.Max(0f, SpaceWeather.FlareStrength(a[1]));
                    // Never show a forced class as live data: the HUD would claim "Real flare ... LIVE NASA DATA".
                    // X9.0 is the built-in real event (3 Oct 2024), so captures of it stay truthful.
                    if (a[1] == "X9.0") { SpaceWeather.IsTest = false; SpaceWeather.PeakUtc = new System.DateTime(2024, 10, 3, 12, 18, 0, System.DateTimeKind.Utc); SpaceWeather.From = SpaceWeather.Origin.BuiltIn; }
                    else { SpaceWeather.IsTest = true; SpaceWeather.PeakUtc = System.DateTime.UtcNow; SpaceWeather.From = SpaceWeather.Origin.Saved; }
                    if (SpaceWeather.OnUpdated != null) SpaceWeather.OnUpdated();
                    break;
                case "click": // click Play / click Option 1 : presses the n-th visible UI button with that name, like a player would
                    {
                        int n = (int)F(a, 2, 0), seen = 0;
                        foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.InstanceID))
                        {
                            if (b.name != a[1] || !b.isActiveAndEnabled || !b.interactable) continue;
                            if (seen++ < n) continue;
                            b.onClick.Invoke(); return 0f;
                        }
                        Debug.LogWarning("[AstroScout] no visible button: " + a[1] + " #" + n);
                        break;
                    }
                case "selfcheck": SelfCheck.Run(); break;
                case "hud": g.hud.Show(a.Length < 2 || a[1] != "off"); break;        // hud off|on: clean clips, the camera keeps following the player
                case "photo": g.SetPhoto(a.Length < 2 || a[1] != "off"); break;     // photo on|off: free camera, HUD hidden (Seymur's screenshots)
                case "fly": g.PhotoPlace(new Vector3(F(a, 1, 0), F(a, 2, 5), F(a, 3, 0)), F(a, 4, 0), F(a, 5, 10)); break;   // fly x y z yaw pitch (photo mode)
#if ENABLE_INPUT_SYSTEM
                case "key": StartCoroutine(Key(a[1], F(a, 2, 0.2f))); break;      // key W 1.5 : a real keyboard event through the Input System
                case "tap": StartCoroutine(Tap(F(a, 1, 0.5f), F(a, 2, 0.5f))); break; // tap 0.5 0.5 : a real touch at screen fraction x,y
#endif
                case "bot": StopCoroutine("Bot"); StartCoroutine("Bot", a.Length > 1 ? a[1] : "careful"); break;
                case "offline": // pretend the network failed: saved data, HUD shows the "saved data" tag
                    SpaceWeather.From = SpaceWeather.Origin.Saved;
                    if (SpaceWeather.OnUpdated != null) SpaceWeather.OnUpdated();
                    break;
                case "realsun": Save.RealStorms = a.Length < 2 || a[1] != "off"; break;   // realsun on|off: real flare timing for Moon storms
                case "arrive": // arrive M5.0 : pretend NASA logged this flare 1 h ago (tests the "arriving now" path)
                    {
                        var e = new SpaceWeather.Ev { flare = true, cls = a.Length > 1 ? a[1] : "M5.0", t = System.DateTime.UtcNow.AddHours(-1) };
                        e.s = Mathf.Max(0f, SpaceWeather.FlareStrength(e.cls));
                        SpaceWeather.Events.Add(e); SpaceWeather.Version++;
                        break;
                    }
                case "cme": // cme 1240 : a made-up CME (labelled TEST, never "real") so the Forecaster panel shows offline; then "world moon"
                    {
                        var e = new SpaceWeather.Ev { flare = false, cls = "", speed = F(a, 1, 1240f), t = System.DateTime.UtcNow.AddHours(-2) };
                        e.s = Mathf.Clamp01(SpaceWeather.CmeStrength(e.speed));
                        SpaceWeather.Cmes.Add(e);
                        SpaceWeather.IsFlare = false; SpaceWeather.ClassType = ""; SpaceWeather.CmeSpeed = e.speed; SpaceWeather.PeakUtc = e.t; SpaceWeather.Strength = e.s;
                        SpaceWeather.IsTest = true;
                        if (SpaceWeather.OnUpdated != null) SpaceWeather.OnUpdated();
                        break;
                    }
                case "forecast": // forecast right|early|late : answer the Forecaster panel (truth, x0.5, x2)
                    if (g.forecastOpen) g.CloseForecast(g.mission.fcTrueH * (a.Length > 1 && a[1] == "late" ? 2f : a.Length > 1 && a[1] == "early" ? 0.5f : 1f));
                    break;
                case "replay": // log the replay plan for the current event list
                    foreach (var kv in SpaceWeather.Replay(0f))
                        Debug.Log("[AstroScout] replay +" + kv.Key.ToString("F0") + "s " + kv.Value.Label + " " + kv.Value.t.ToString("u") + " s=" + kv.Value.s.ToString("F2"));
                    break;
                case "weather":
                    Debug.Log("[AstroScout] weather label=" + SpaceWeather.Label + " class=" + SpaceWeather.ClassType + " peak=" + SpaceWeather.PeakUtc.ToString("u") +
                              " strength=" + SpaceWeather.Strength.ToString("F2") + " from=" + SpaceWeather.From + " live=" + SpaceWeather.IsLive + " test=" + SpaceWeather.IsTest +
                              " radMult=" + SpaceWeather.StormRadMult.ToString("F1") + " warn=" + SpaceWeather.StormWarnTime.ToString("F1") +
                              " events=" + SpaceWeather.Events.Count + " cmes=" + SpaceWeather.Cmes.Count + " realSun=" + Save.RealStorms + " now=" + SpaceWeather.ArrivingNow);
                    break;
                case "set":
                    if (a[1] == "o2") g.mission.o2 = F(a, 2, 100);
                    if (a[1] == "power") g.mission.power = F(a, 2, 100);
                    if (a[1] == "dose") g.mission.dose = F(a, 2, 0);
                    break;
                case "pause": g.OpenPause(); break;
                case "resume": g.ClosePause(); break;
                case "summary": g.FinishMission(); break;
                case "journal": g.screens.ShowJournal(); break;
                case "touch": GameInput.TouchMode = a.Length > 1 && a[1] == "on"; break;
                case "vest": g.mission.ToggleVest(); break;
                case "timescale": Time.timeScale = F(a, 1, 1); break;
                case "reset": Save.ResetAll(); break;
                case "say": g.hud.Say(string.Join(" ", a, 1, a.Length - 1), true); break;
                case "log":
                    {
                        var p = g.astro != null ? g.astro.transform.position : Vector3.zero;
                        Debug.Log("[AstroScout] mode=" + g.mode + " pos=" + p + " o2=" + g.mission.o2.ToString("F1") + " power=" + g.mission.power.ToString("F1") + " dose=" + g.mission.dose.ToString("F1") +
                                  " found=" + (g.world != null ? g.world.FoundCount() : 0) + " rescues=" + g.mission.rescues + " t=" + g.mission.elapsed.ToString("F0") + " touch=" + GameInput.TouchMode + " vest=" + (g.astro != null && g.astro.vest) + " paused=" + g.paused + " photo=" + g.photoMode + " fps=" + (1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)).ToString("F0") + " screen=" + Screen.width + "x" + Screen.height +
                                  " score=" + g.mission.score + " combo=" + g.mission.combo + " perfects=" + g.mission.perfects + " goals=" + string.Join(",", System.Array.ConvertAll(g.mission.goalDone, x => x ? "1" : "0")) + " saved=" + g.mission.doseSaved.ToString("F1") +
                                  " mods=" + string.Join(",", Data.Mods.FindAll(Save.HasMod).ToArray()) + " tool=" + g.mission.Tool + " toolOn=" + g.mission.toolOn + " atIce=" + g.mission.AtIce + " bestFlare=" + Save.BestFlare);
                        break;
                    }
                case "mod": // mod all | mod none | mod shield : unlock / clear Scan-to-Survive suit mods without scanning
                    foreach (var k in Data.Mods) if (a.Length < 2 || a[1] == "all" || a[1] == "none" || a[1] == k) Save.SetMod(k, a.Length < 2 || a[1] != "none");
                    break;
                case "wait": break;
                case "shot": break;
                default: Debug.LogWarning("[AstroScout] unknown dev command: " + a[0]); break;
            }
            return 0f;
        }

        // ---------------------------------------------------------------- balance bot
        // "bot careful": nearest-first tour, shelters from storms, vest on radiation worlds, goes home when O2 gets tight.
        // "bot reckless": runs and jets nonstop, ignores O2, storms and vest. Logs mission time (cards pause it).
        float botMinO2;

        void Steer(Vector3 to, bool run)
        {
            var g = Game.I;
            Vector3 d = to - g.astro.transform.position; d.y = 0f;
            Vector3 f = g.rig.Forward; f.y = 0f; f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            d.Normalize();
            GameInput.DevStick = new Vector2(Vector3.Dot(d, r), Vector3.Dot(d, f));
            GameInput.DevStickUntil = Time.unscaledTime + 0.15f; GameInput.DevRun = run;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        void BotLog(string what)
        {
            var m = Game.I.mission;
            Debug.Log("[Bot] t=" + m.elapsed.ToString("F0") + " " + what + " o2=" + m.o2.ToString("F0") + " pow=" + m.power.ToString("F0") +
                      " dose=" + m.dose.ToString("F0") + " found=" + Game.I.world.FoundCount() + " rescues=" + m.rescues + " minO2=" + botMinO2.ToString("F0"));
        }

        // walks to a spot; jumps when stuck. false if the mission ended or it took too long
        IEnumerator Go(Vector3 to, bool run, float within, System.Func<bool> stop)
        {
            var g = Game.I; float stuckT = 0f; Vector3 last = g.astro.transform.position; float t0 = Time.time;
            while (g.mode == Mode.World && Flat(g.astro.transform.position, to) > within)
            {
                if (g.card.IsOpen) { g.card.Close(); yield return null; continue; }
                if (stop != null && stop()) yield break;
                Steer(to, run);
                botMinO2 = Mathf.Min(botMinO2, g.mission.o2);
                stuckT += Time.deltaTime;
                if (stuckT > 1.5f)
                {
                    if (Flat(g.astro.transform.position, last) < 1.5f) { GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + 0.5f; }
                    stuckT = 0f; last = g.astro.transform.position;
                }
                if (Time.time - t0 > 90f) { BotLog("gave up walking to " + to); yield break; }
                yield return null;
            }
        }

        int botRun;   // each bot run gets an id; helpers from an older run stop by themselves

        IEnumerator JetPulse(int id)   // reckless: hold jump (jetpack / glide) about a third of the time
        {
            while (id == botRun && Game.I.mode == Mode.World)
            {
                GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + 1.2f;
                yield return new WaitForSecondsRealtime(3.5f);
            }
        }

        IEnumerator Bot(string style)
        {
            var g = Game.I; var m = g.mission; var w = g.world;
            bool careful = style != "reckless";
            botMinO2 = 100f; int lastRescues = 0;
            if (g.forecastOpen) g.CloseForecast(m.fcTrueH);   // the bot forecasts right
            BotLog("start " + style + " on " + w.def.id);
            int id = ++botRun;
            if (!careful) StartCoroutine(JetPulse(id));
            if (careful && w.def.hazard == Hazard.Radiation) { yield return Go(g.world.Ground(w.vestPos.x, w.vestPos.y), false, 1.5f, null); m.ToggleVest(); }
            // the jump / glide discovery
            GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + (w.def.glide ? 3f : 0.6f);
            Steer(g.astro.transform.position + g.rig.Forward * 10f, true);
            yield return new WaitForSecondsRealtime(w.def.glide ? 4f : 3f);
            while (g.mode == Mode.World && m.elapsed < 600f && id == botRun && m == g.mission)
            {
                if (g.card.IsOpen) { g.card.Close(); yield return null; continue; }
                if (m.rescues != lastRescues) { lastRescues = m.rescues; BotLog("RESCUED"); }
                Vector3 p = g.astro.transform.position;
                Vector3 home = w.Ground(w.padCenter.x, w.padCenter.y);
                if (careful)
                {
                    if ((m.hazardPhase == 1 || m.hazardPhase == 2) && w.def.hazard == Hazard.SolarStorm)
                    {
                        BotLog("storm warning, to shelter");
                        yield return Go(w.NearestShelter(p), true, 2f, null);
                        if (!m.sheltered) yield return Go(w.HabInside, false, 1.5f, null);   // through the airlock
                        BotLog("sheltered=" + m.sheltered);
                        while (g.mode == Mode.World && m.hazardPhase != 0) { if (g.card.IsOpen) g.card.Close(); yield return null; }
                        BotLog("storm over");
                        continue;
                    }
                    float trip = Flat(p, home) / 7f * m.o2Back * 1.4f + 12f;   // O2 to run home, plus a margin
                    bool lowPow = m.power < 12f && !w.def.glide;
                    if (m.o2 < trip || (w.def.glide && m.power < 8f) || lowPow)
                    {
                        BotLog("going home to refill");
                        yield return Go(home, true, 2f, null);
                        while (g.mode == Mode.World && (m.o2 < 98f || m.power < 90f)) { if (g.card.IsOpen) g.card.Close(); yield return null; }
                        BotLog("refilled");
                        continue;
                    }
                }
                Poi next = null; float best = float.MaxValue;
                foreach (var poi in w.pois) { if (poi.found || poi.def.auto) continue; float d = Flat(p, poi.pos); if (d < best) { best = d; next = poi; } }
                if (next == null && !careful) next = w.pois[Random.Range(1, w.pois.Count)];   // reckless keeps roaming
                if (next == null) break;
                yield return Go(next.pos, true, 3f, careful ? (System.Func<bool>)(() => (m.hazardPhase == 1 || m.hazardPhase == 2) && w.def.hazard == Hazard.SolarStorm) : null);
                if (g.mode != Mode.World) break;
                if (careful && (m.hazardPhase == 1 || m.hazardPhase == 2) && w.def.hazard == Hazard.SolarStorm) continue;
                GameInput.DevStickUntil = 0f; yield return new WaitForSecondsRealtime(0.3f);   // let go of the stick, like a player
                if (m.candidate == next)
                {
                    GameInput.DevScanTap = true; yield return null;
                    while (m.scanning) yield return null;
                }
                else if (!careful) { GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + 0.8f; } // jet around
                else { yield return Go(next.pos, false, 1.5f, null); GameInput.DevStickUntil = 0f; yield return new WaitForSecondsRealtime(0.3f); GameInput.DevScanTap = true; yield return null; while (m.scanning) yield return null; }
            }
            if (g.mode == Mode.World)
            {
                BotLog("all found, going home");
                yield return Go(w.Ground(w.padCenter.x, w.padCenter.y), true, 2f, null);
                BotLog("FINISH");
                if (g.mode == Mode.World) g.FinishMission();
            }
            else BotLog("MISSION OVER (" + g.mode + ")");
        }

#if ENABLE_INPUT_SYSTEM
        IEnumerator Key(string name, float secs)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            var k = (UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), name, true);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(k));
            yield return new WaitForSecondsRealtime(secs);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
        }

        IEnumerator Tap(float x, float y)
        {
            bool added = UnityEngine.InputSystem.Touchscreen.current == null;
            var ts = added ? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Touchscreen>() : UnityEngine.InputSystem.Touchscreen.current;
            var pos = new Vector2(x * Screen.width, y * Screen.height);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(ts, new UnityEngine.InputSystem.LowLevel.TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = pos });
            yield return new WaitForSecondsRealtime(0.15f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(ts, new UnityEngine.InputSystem.LowLevel.TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = pos });
            yield return new WaitForSecondsRealtime(0.15f);
            if (added) UnityEngine.InputSystem.InputSystem.RemoveDevice(ts);
        }
#endif

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(dir, "shots", name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            Debug.Log("[AstroScout] shot " + name);
        }
    }
}
#endif
