using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace AstroScout
{
    // Real space weather from NASA DONKI for the Moon's solar storm.
    // On start: strongest solar flare of the last 30 days (DONKI FLR). If that endpoint fails
    // (it returns 404 on api.nasa.gov since Nov 2026), the strongest flare named in DONKI CME
    // records ("source is an M3.5 class flare..."), else the fastest CME. If the network fails, the last saved result,
    // else one built-in real flare. The game never waits on the network: values are valid from frame one.
    public static class SpaceWeather
    {
        public enum Origin { BuiltIn, Saved, Live }

        const string Key = "7Njwz7HqdDLggmthbFPg7PqzwNC7DGjWpwP8fqcj"; // team key, also in README.md
        static string Api = "https://api.nasa.gov/DONKI/";
        const string CacheKey = "astroscout_spaceweather";
        const int TimeoutSec = 5;

        // ---- what the rest of the game reads
        public static bool IsFlare = true;          // false = the event is a CME
        public static string ClassType = "X9.0";    // flare class, e.g. "X1.2" / "M5.0" (flares only)
        public static float CmeSpeed;               // km/s (CMEs only)
        public static DateTime PeakUtc = new DateTime(2024, 10, 3, 12, 18, 0, DateTimeKind.Utc);
        public static float Strength = 0.98f;       // 0..1: C ~0.25, M ~0.55, X 0.8..1
        public static Origin From = Origin.BuiltIn;
        public static bool IsLive { get { return From == Origin.Live && !IsTest; } }
        public static bool IsTest;                  // true after the dev "flare" command: a made-up event, not real NASA data
        public static System.Action OnUpdated;

        // "X9.0 flare" / "CME 1200 km/s" (English short label; UI localises the rest)
        public static string Label { get { return IsFlare ? ClassType : "CME " + Mathf.RoundToInt(CmeSpeed) + " km/s"; } }

        // Gameplay scaling (Mission). M-class keeps the original 8x radiation; strong X ~10x.
        public static float StormRadMult { get { return Mathf.Lerp(5f, 10f, Strength); } }
        public static float StormWarnTime { get { return Mathf.Lerp(18f, 24f, Strength); } } // stronger storm, more warning

        static bool started;

        public static void Fetch(MonoBehaviour host)
        {
            if (started) return;
            started = true;
            bool useSaved = true;
#if UNITY_EDITOR
            // Offline test (editor only): put words in <project>/DevBridge/donki_test.txt before pressing Play.
            //   bad = unknown host, timeout = host that never answers (hits the 5 s timeout), nocache = ignore the saved result
            string test = System.IO.Path.Combine(Application.dataPath, "..", "DevBridge", "donki_test.txt");
            if (System.IO.File.Exists(test))
            {
                string t = System.IO.File.ReadAllText(test);
                if (t.Contains("bad")) Api = "https://donki.invalid/DONKI/";
                if (t.Contains("timeout")) Api = "https://10.255.255.1/DONKI/";
                if (t.Contains("http")) Api = "http://api.nasa.gov/DONKI/";   // blocked by Player Settings: must not throw
                if (t.Contains("nocache")) useSaved = false;
                Debug.Log("[SpaceWeather] offline test: " + t.Trim());
            }
#endif
            if (useSaved) LoadSaved();
            host.StartCoroutine(Run());
        }

        static IEnumerator Run()
        {
            string end = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string start = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string q = "?startDate=" + start + "&endDate=" + end + "&api_key=" + Key;

            string json = null;
            yield return Get(Api + "FLR" + q, r => json = r);
            if (json != null && TryFlares(json)) { Done(); yield break; }

            json = null;
            yield return Get(Api + "CME" + q, r => json = r);
            if (json != null && (TryCmeFlares(json) || TryCmes(json))) { Done(); yield break; }

            Debug.Log("[SpaceWeather] offline, using " + (From == Origin.Saved ? "saved" : "built-in") + " event: " + Label);
        }

        static IEnumerator Get(string url, System.Action<string> ok)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = TimeoutSec;
                UnityWebRequestAsyncOperation op = null;
                try { op = req.SendWebRequest(); }   // can throw at once (bad URL, http blocked by Player Settings)
                catch (Exception e) { Debug.Log("[SpaceWeather] skipped: " + e.Message); }
                if (op == null) yield break;
                yield return op;
                if (req.result == UnityWebRequest.Result.Success) ok(req.downloadHandler.text);
                else Debug.Log("[SpaceWeather] skipped: " + req.responseCode + " " + req.error + " (" + url.Substring(0, url.IndexOf('?')) + ")");
            }
        }

        static void Done()
        {
            From = Origin.Live;
            Save();
            Debug.Log("[SpaceWeather] live NASA DONKI: " + Label + " at " + PeakUtc.ToString("u", CultureInfo.InvariantCulture) + ", strength " + Strength.ToString("0.00", CultureInfo.InvariantCulture));
            if (OnUpdated != null) OnUpdated();
        }

        // ---------------------------------------------------------- parsing
        [Serializable] class Flr { public string classType, peakTime, beginTime; }
        [Serializable] class FlrList { public Flr[] items; }
        [Serializable] class CmeAnalysis { public float speed; public bool isMostAccurate; }
        [Serializable] class Link { public string activityID; }
        [Serializable] class Cme { public string startTime, note; public CmeAnalysis[] cmeAnalyses; public Link[] linkedEvents; }
        [Serializable] class CmeList { public Cme[] items; }

        static T Wrap<T>(string arrayJson) { return JsonUtility.FromJson<T>("{\"items\":" + arrayJson + "}"); }

        // strongest flare in the window (ties: most recent)
        static bool TryFlares(string json)
        {
            FlrList list;
            try { list = Wrap<FlrList>(json); } catch { return false; }
            if (list == null || list.items == null) return false;
            Flr best = null; float bestS = -1f; DateTime bestT = default(DateTime);
            foreach (var f in list.items)
            {
                if (f == null || string.IsNullOrEmpty(f.classType)) continue;
                float s = FlareStrength(f.classType);
                if (s < 0f) continue;
                DateTime t;
                if (!ParseTime(f.peakTime, out t) && !ParseTime(f.beginTime, out t)) continue;
                if (s > bestS || (Mathf.Approximately(s, bestS) && t > bestT)) { best = f; bestS = s; bestT = t; }
            }
            if (best == null) return false;
            IsFlare = true; ClassType = best.classType.Trim(); PeakUtc = bestT; Strength = bestS; CmeSpeed = 0f;
            return true;
        }

        // "M3.5 class flare" / "C1.3 flare" / "X1.0-class flare" in a CME note (not "LASCO C2/C3")
        static readonly Regex FlareInNote = new Regex(@"\b([CMX]\d+(?:\.\d+)?)[\s-]*(?:class\s+)?flare", RegexOptions.IgnoreCase);

        // strongest flare that DONKI links to a CME, class read from the CME's note (ties: most recent)
        static bool TryCmeFlares(string json)
        {
            CmeList list;
            try { list = Wrap<CmeList>(json); } catch { return false; }
            if (list == null || list.items == null) return false;
            string bestC = null; float bestS = -1f; DateTime bestT = default(DateTime);
            foreach (var c in list.items)
            {
                if (c == null || c.linkedEvents == null || string.IsNullOrEmpty(c.note)) continue;
                string flrId = null;
                foreach (var l in c.linkedEvents) if (l != null && l.activityID != null && l.activityID.Contains("-FLR-")) { flrId = l.activityID; break; }
                if (flrId == null) continue;
                var m = FlareInNote.Match(c.note);
                if (!m.Success) continue;
                string cls = m.Groups[1].Value.ToUpperInvariant();
                float s = FlareStrength(cls);
                DateTime t;   // flare start time from its id: "2026-11-05T18:21:00-FLR-001"
                if (s < 0f || !ParseTime(flrId.Substring(0, flrId.IndexOf("-FLR-")), out t)) continue;
                if (s > bestS || (Mathf.Approximately(s, bestS) && t > bestT)) { bestC = cls; bestS = s; bestT = t; }
            }
            if (bestC == null) return false;
            IsFlare = true; ClassType = bestC; PeakUtc = bestT; Strength = bestS; CmeSpeed = 0f;
            return true;
        }

        // fastest CME in the window (uses the most accurate analysis when marked)
        static bool TryCmes(string json)
        {
            CmeList list;
            try { list = Wrap<CmeList>(json); } catch { return false; }
            if (list == null || list.items == null) return false;
            float bestV = 0f; DateTime bestT = default(DateTime);
            foreach (var c in list.items)
            {
                if (c == null || c.cmeAnalyses == null || c.cmeAnalyses.Length == 0) continue;
                float v = 0f;
                foreach (var a in c.cmeAnalyses) if (a != null && a.isMostAccurate) v = a.speed;
                if (v <= 0f) foreach (var a in c.cmeAnalyses) if (a != null) v = Mathf.Max(v, a.speed);
                DateTime t;
                if (v <= 0f || !ParseTime(c.startTime, out t)) continue;
                if (v > bestV) { bestV = v; bestT = t; }
            }
            if (bestV <= 0f) return false;
            IsFlare = false; ClassType = ""; CmeSpeed = bestV; PeakUtc = bestT; Strength = CmeStrength(bestV);
            return true;
        }

        // C = weak, M = medium, X = strong; the number nudges within the band. -1 if unreadable.
        public static float FlareStrength(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return -1f;
            cls = cls.Trim().ToUpperInvariant();
            float lo, hi;
            switch (cls[0])
            {
                case 'A': lo = 0.05f; hi = 0.1f; break;
                case 'B': lo = 0.1f; hi = 0.2f; break;
                case 'C': lo = 0.2f; hi = 0.4f; break;
                case 'M': lo = 0.45f; hi = 0.7f; break;
                case 'X': lo = 0.8f; hi = 1f; break;
                default: return -1f;
            }
            float n;
            if (cls.Length < 2 || !float.TryParse(cls.Substring(1), NumberStyles.Float, CultureInfo.InvariantCulture, out n)) n = 1f;
            return Mathf.Lerp(lo, hi, Mathf.Clamp01((n - 1f) / 9f));
        }

        // slow (~300 km/s) is weak, 2000+ km/s is extreme
        public static float CmeStrength(float kms) { return Mathf.Lerp(0.2f, 1f, Mathf.Clamp01((kms - 300f) / 1700f)); }

        static bool ParseTime(string s, out DateTime t)
        {
            t = default(DateTime);
            if (string.IsNullOrEmpty(s)) return false;
            return DateTime.TryParse(s.Replace("Z", ""), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out t);
        }

        // ---------------------------------------------------------- saved last result
        static void Save()
        {
            string v = (IsFlare ? "F|" : "C|") + ClassType + "|" + CmeSpeed.ToString(CultureInfo.InvariantCulture) + "|" +
                       PeakUtc.ToString("o", CultureInfo.InvariantCulture) + "|" + Strength.ToString(CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(CacheKey, v); PlayerPrefs.Save();
        }

        static void LoadSaved()
        {
            var p = PlayerPrefs.GetString(CacheKey, "").Split('|');
            if (p.Length != 5) return;
            float v, s; DateTime t;
            if (!float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return;
            if (!float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out s)) return;
            if (!DateTime.TryParse(p[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out t)) return;
            IsFlare = p[0] == "F"; ClassType = p[1]; CmeSpeed = v; PeakUtc = t.ToUniversalTime(); Strength = Mathf.Clamp01(s);
            From = Origin.Saved;
        }
    }
}
