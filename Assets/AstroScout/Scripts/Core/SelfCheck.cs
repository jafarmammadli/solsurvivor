#if UNITY_EDITOR
using UnityEngine;

namespace AstroScout
{
    // Editor-only rule check: AstroScout.SelfCheck.Run() (menu: Astro Scout > Self Check). Throws on the first broken rule.
    public static class SelfCheck
    {
        [UnityEditor.MenuItem("Astro Scout/Self Check")]
        public static void Run()
        {
            // stars: standing at the base with old finds earns nothing
            Check(!Any(Mission.Stars(0, 6, 0, 0f, 0, 40f)), "no finds, no stars");
            Check(!Any(Mission.Stars(2, 6, 0, 0f, 0, 40f)), "under half, no stars");
            var s = Mission.Stars(3, 6, 0, 10f, 0, 40f); Check(!s[0] && s[1] && s[2], "half found, clean run");
            s = Mission.Stars(6, 6, 1, 50f, 0, 40f); Check(s[0] && !s[1] && !s[2], "rescue and high dose");
            s = Mission.Stars(6, 6, 0, 99f, 1, 0f); Check(!s[2], "power rule: ran out once");
            s = Mission.Stars(6, 6, 0, 99f, 0, 0f); Check(s[2], "power rule: never ran out");

            // data: every world can be played and saved
            foreach (var w in Data.Worlds)
            {
                Check(w.disc.Length > 0 && w.disc.Length < 31, w.id + ": discovery count fits the save bitmask");
                int auto = 0; foreach (var d in w.disc) if (d.auto) auto++;
                Check(auto <= 1, w.id + ": at most one hidden discovery");
                Check(Data.Get(w.id) == w, w.id + ": unique id");
                Check(!string.IsNullOrEmpty(w.lesson), w.id + ": has a lesson");
                Check(Data.Planet(w.id) != null && Data.Planet(w.id).worldId == w.id, w.id + ": reachable from the map");
                // Scan-to-Survive: every mod has its texts; a world's tool is a mod of its own discoveries
                bool toolOk = w.tool == null;
                foreach (var d in w.disc)
                {
                    if (string.IsNullOrEmpty(d.mod)) continue;
                    Check(Loc.T("mod_" + d.mod) != "mod_" + d.mod && Loc.T("modgot_" + d.mod) != "modgot_" + d.mod, w.id + "/" + d.kind + ": mod has Loc texts");
                    if (d.mod == w.tool) toolOk = true;
                }
                Check(toolOk, w.id + ": tool is unlocked by one of its discoveries");
                foreach (var d in w.disc)
                {
                    var q = Quiz.For(w.id, d.kind);
                    Check(q != null && q.answers.Length >= 2 && q.answers.Length <= 3 && q.right >= 0 && q.right < q.answers.Length && !string.IsNullOrEmpty(q.why),
                        w.id + "/" + d.kind + ": has a valid quiz question");
                }
            }
            Check(Data.Previous(Data.Worlds[0].id) == null, "first world is always open");
            // space weather: flare classes order C < M < X, unreadable ones are rejected
            Check(SpaceWeather.FlareStrength("C1.0") < SpaceWeather.FlareStrength("M1.0") && SpaceWeather.FlareStrength("M9.9") < SpaceWeather.FlareStrength("X1.0"), "flare classes are ordered");
            Check(SpaceWeather.FlareStrength("X9.0") <= 1f && SpaceWeather.FlareStrength("Q2") < 0f && SpaceWeather.FlareStrength("") < 0f, "flare class parsing");
            Check(Mathf.Abs(Mathf.Lerp(5f, 10f, SpaceWeather.FlareStrength("M5.0")) - 8f) < 0.6f, "M-class storm stays near the balanced 8x");
            System.DateTime pt;
            Check(!SpaceWeather.ParseTime("0023-12-24T20:16Z", out pt) && SpaceWeather.ParseTime("2023-12-24T20:16Z", out pt) && pt.Year == 2023, "DONKI typo years are dropped");
            Check(Data.Mods.Count == new System.Collections.Generic.HashSet<string>(Data.Mods).Count, "suit mod keys are unique");
            // real-timing replay: in time order, never closer than one storm cycle
            var plan = SpaceWeather.Replay(90f);
            Check(plan.Count > 0 && Mathf.Approximately(plan[0].Key, 90f), "replay starts at the first storm time");
            for (int i = 1; i < plan.Count; i++)
                Check(plan[i].Key - plan[i - 1].Key >= SpaceWeather.MinStormGap - 0.01f && plan[i].Value.t >= plan[i - 1].Value.t, "replay storms are ordered and spaced");
            Check(SpaceWeather.MinStormGap > 24f + 22f + Mission.ClearTime, "replay gap fits a whole storm");
            Debug.Log("[AstroScout] self check passed");
        }

        static bool Any(bool[] b) { foreach (var x in b) if (x) return true; return false; }

        static void Check(bool ok, string what) { if (!ok) throw new System.Exception("[AstroScout] self check failed: " + what); }
    }
}
#endif
