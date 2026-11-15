using UnityEngine;

namespace AstroScout
{
    // Progress is stored with PlayerPrefs (works on desktop, mobile and WebGL).
    public static class Save
    {
        const string P = "astroscout_";

        public static int Suit
        {
            get { return PlayerPrefs.GetInt(P + "suit", 0); }
            set { PlayerPrefs.SetInt(P + "suit", value); PlayerPrefs.Save(); }
        }

        public static bool Sound
        {
            get { return PlayerPrefs.GetInt(P + "sound", 1) == 1; }
            set { PlayerPrefs.SetInt(P + "sound", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Moon solar storms follow real NASA flare timing (live if one is arriving now, else a replay of the last 30 days)
        public static bool RealStorms
        {
            get { return PlayerPrefs.GetInt(P + "realstorms", 0) == 1; }
            set { PlayerPrefs.SetInt(P + "realstorms", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool TutorialSeen
        {
            get { return PlayerPrefs.GetInt(P + "tutorial", 0) == 1; }
            set { PlayerPrefs.SetInt(P + "tutorial", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static int FoundMask(string world) { return PlayerPrefs.GetInt(P + "found_" + world, 0); }

        public static bool IsFound(string world, int i) { return (FoundMask(world) & (1 << i)) != 0; }

        public static void SetFound(string world, int i)
        {
            PlayerPrefs.SetInt(P + "found_" + world, FoundMask(world) | (1 << i));
            PlayerPrefs.Save();
        }

        public static int FoundCount(string world)
        {
            int m = FoundMask(world), n = 0;
            while (m != 0) { n += m & 1; m >>= 1; }
            return n;
        }

        public static int Stars(string world) { return PlayerPrefs.GetInt(P + "stars_" + world, 0); }

        public static void SetStars(string world, int s)
        {
            if (s > Stars(world)) { PlayerPrefs.SetInt(P + "stars_" + world, s); PlayerPrefs.Save(); }
        }

        public static int Best(string world) { return PlayerPrefs.GetInt(P + "best_" + world, 0); }

        public static void SetBest(string world, int v)
        {
            if (v > Best(world)) { PlayerPrefs.SetInt(P + "best_" + world, v); PlayerPrefs.Save(); }
        }

        // Scan-to-Survive suit mods: unlocked by scanning a discovery, kept for every later visit
        public static bool HasMod(string k) { return !string.IsNullOrEmpty(k) && PlayerPrefs.GetInt(P + "mod_" + k, 0) == 1; }

        public static void SetMod(string k, bool on = true)
        {
            if (on) PlayerPrefs.SetInt(P + "mod_" + k, 1); else PlayerPrefs.DeleteKey(P + "mod_" + k);
            PlayerPrefs.Save();
        }

        // strongest real solar event ridden out in shelter: "X9.0|3 Oct 2024|0.98" (empty = none yet)
        public static string BestFlare { get { return PlayerPrefs.GetString(P + "bestflare", ""); } }

        public static void SetBestFlare(string label, System.DateTime t, float strength)
        {
            if (SpaceWeather.IsTest) return;   // a made-up dev flare is never a record
            var old = BestFlare.Split('|');
            float s;
            if (old.Length == 3 && float.TryParse(old[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s) && s >= strength) return;
            PlayerPrefs.SetString(P + "bestflare", label + "|" + t.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) + "|" +
                strength.ToString(System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        // "X9.0 (3 Oct 2024)" or null
        public static string BestFlareText { get { var p = BestFlare.Split('|'); return p.Length == 3 ? p[0] + " (" + p[1] + ")" : null; } }

        // NGSS learning evidence for teachers: one JSON line per visit in <persistentDataPath>/ngss_telemetry/<date>.jsonl
        public static void LogNgss(string json)
        {
            try
            {
                string dir = System.IO.Path.Combine(Application.persistentDataPath, "ngss_telemetry");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dir, System.DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl"), json + "\n");
            }
            catch (System.Exception e) { Debug.Log("[Save] NGSS log skipped: " + e.Message); }   // read-only disk / WebGL: the game goes on
        }

        public static void ResetAll()
        {
            foreach (var w in Data.Worlds)
            {
                PlayerPrefs.DeleteKey(P + "found_" + w.id);
                PlayerPrefs.DeleteKey(P + "stars_" + w.id);
                PlayerPrefs.DeleteKey(P + "best_" + w.id);
            }
            foreach (var k in Data.Mods) PlayerPrefs.DeleteKey(P + "mod_" + k);
            PlayerPrefs.DeleteKey(P + "bestflare");
            PlayerPrefs.DeleteKey(P + "tutorial");
            PlayerPrefs.Save();
        }
    }
}
