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
                case "move": GameInput.DevStick = new Vector2(F(a, 1, 0), F(a, 2, 1)); GameInput.DevStickUntil = Time.unscaledTime + F(a, 3, 1); break;
                case "jump": GameInput.DevJumpTap = true; GameInput.DevJumpUntil = Time.unscaledTime + F(a, 1, 0.1f); break;
                case "scan": GameInput.DevScanTap = true; break;
                case "card": g.OpenCard(g.world.pois[(int)F(a, 1, 1)]); break;
                case "close": if (g.card.IsOpen) g.card.Close(); else g.ClosePause(); break;
                case "storm":
                    g.mission.GetType().GetField("hazardTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g.mission, 0.1f);
                    break;
                case "flare": // flare X5.0 -> test storm strength offline
                    SpaceWeather.IsFlare = true; SpaceWeather.ClassType = a[1]; SpaceWeather.Strength = Mathf.Max(0f, SpaceWeather.FlareStrength(a[1]));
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
                case "weather":
                    Debug.Log("[AstroScout] weather label=" + SpaceWeather.Label + " class=" + SpaceWeather.ClassType + " peak=" + SpaceWeather.PeakUtc.ToString("u") +
                              " strength=" + SpaceWeather.Strength.ToString("F2") + " from=" + SpaceWeather.From + " live=" + SpaceWeather.IsLive +
                              " radMult=" + SpaceWeather.StormRadMult.ToString("F1") + " warn=" + SpaceWeather.StormWarnTime.ToString("F1"));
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
                                  " found=" + (g.world != null ? g.world.FoundCount() : 0) + " fps=" + (1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)).ToString("F0") + " screen=" + Screen.width + "x" + Screen.height);
                        break;
                    }
                case "wait": break;
                case "shot": break;
                default: Debug.LogWarning("[AstroScout] unknown dev command: " + a[0]); break;
            }
            return 0f;
        }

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
