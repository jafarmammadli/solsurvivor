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

        public static void ResetAll()
        {
            foreach (var w in Data.Worlds)
            {
                PlayerPrefs.DeleteKey(P + "found_" + w.id);
                PlayerPrefs.DeleteKey(P + "stars_" + w.id);
                PlayerPrefs.DeleteKey(P + "best_" + w.id);
            }
            PlayerPrefs.DeleteKey(P + "tutorial");
            PlayerPrefs.Save();
        }
    }
}
