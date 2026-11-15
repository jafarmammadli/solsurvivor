using System;
using System.Collections;
using System.Collections.Generic;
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
    // else built-in real flares (Oct 2024). The game never waits on the network: values are valid from frame one.
    // Every event in the window is kept (Events): with the "Real Sun" option (Save.RealStorms) Mission uses one that
    // is arriving right now, else replays them all with their real gaps (1 day = 20 s).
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
        public static bool ArrivingNow;             // the storm on screen is a real event from the last few hours (real-timing mode)
        public static System.Action OnUpdated;
        public static int Version;                  // +1 whenever the event list changes (Mission re-plans real-timing storms)

        // ---- every event in the window, oldest first (real-timing storms replay these)
        public struct Ev
        {
            public bool flare; public string cls; public float speed; public DateTime t; public float s;
            public string Label { get { return flare ? cls : "CME " + Mathf.RoundToInt(speed) + " km/s"; } }
        }
        public static List<Ev> Events = BuiltIn();
        public static Ev Strongest = Events[1];   // X9.0, matches the defaults above

        // real flares of 1-9 Oct 2024 (NOAA/SWPC), used until a fetch or a saved result replaces them
        static List<Ev> BuiltIn()
        {
            return new List<Ev> {
                BuiltInFlare("X7.1", new DateTime(2024, 10, 1, 22, 20, 0, DateTimeKind.Utc)),
                BuiltInFlare("X9.0", new DateTime(2024, 10, 3, 12, 18, 0, DateTimeKind.Utc)),
                BuiltInFlare("X1.8", new DateTime(2024, 10, 9, 1, 56, 0, DateTimeKind.Utc)),
            };
        }
        static Ev BuiltInFlare(string cls, DateTime t) { return new Ev { flare = true, cls = cls, t = t, s = FlareStrength(cls) }; }

        // the storm on screen now shows this event (strength, label, HUD line)
        public static void Use(Ev e, bool now = false)
        {
            if (IsTest) return;   // keep a dev "flare" until the next mission
            IsFlare = e.flare; ClassType = e.flare ? e.cls : ""; CmeSpeed = e.speed; PeakUtc = e.t; Strength = e.s; ArrivingNow = now;
            if (OnUpdated != null) OnUpdated();
        }

        // "X9.0 flare" / "CME 1200 km/s" (English short label; UI localises the rest)
        public static string Label { get { return IsFlare ? ClassType : "CME " + Mathf.RoundToInt(CmeSpeed) + " km/s"; } }

        // Gameplay scaling (Mission). M-class keeps the original 8x radiation; strong X ~10x.
        public static float StormRadMult { get { return Mathf.Lerp(5f, 10f, Strength); } }
        public static float StormWarnTime { get { return Mathf.Lerp(18f, 24f, Strength); } } // stronger storm, more warning

        // ---------------------------------------------------------- real timing
        // Solar particles from a big flare reach the Moon in ~20 min to a few hours and can last about a day,
        // so an M/X-strength event that reached us in the last LiveHours is a storm that is "arriving now".
        public const double LiveHours = 6;
        public const float ReplaySecPerDay = 20f;   // replay: one real day of the Sun = 20 s of mission
        public const float MinStormGap = 75f;       // replay: storms never overlap (warning + 22 s storm + all clear < 75 s)

        // Sun to Earth / Moon, km. A CME cloud needs distance / speed to get here.
        public const double SunDistKm = 1.5e8;
        public static double TransitHours(float speed) { return SunDistKm / Math.Max(speed, 1f) / 3600.0; }

        // Forecaster: every CME of the window with its speed (live or saved; the built-in events are flares only, so none offline at first)
        public static List<Ev> Cmes = new List<Ev>();

        // the fastest CME, false if there is none
        public static bool ForecastCme(out Ev e)
        {
            e = default(Ev); bool found = false;
            foreach (var x in Cmes) if (x.speed > 0f && (!found || x.speed > e.speed)) { e = x; found = true; }
            return found;
        }

        public static bool TryArriving(out Ev e)
        {
            e = default(Ev); bool found = false;
            var now = DateTime.UtcNow;
            foreach (var x in Events)
            {
                // flares: particles arrive within hours. CMEs: the cloud crosses ~150 million km at its own speed (1-3 days)
                double h = (now - x.t).TotalHours - (x.flare ? 0 : TransitHours(x.speed));
                if (x.s < 0.45f || h < 0 || h > LiveHours) continue;   // M class and stronger only
                if (!found || x.s > e.s) { e = x; found = true; }
            }
            return found;
        }

        // Mission seconds (from firstAt) for each real event, keeping the real gaps: 1 day = ReplaySecPerDay.
        // Uses M/X events; if there are fewer than two, every event.
        public static List<KeyValuePair<float, Ev>> Replay(float firstAt)
        {
            var pick = new List<Ev>();
            foreach (var x in Events) if (x.s >= 0.45f) pick.Add(x);
            if (pick.Count < 2) pick = new List<Ev>(Events);
            pick.Sort((a, b) => a.t.CompareTo(b.t));
            var outList = new List<KeyValuePair<float, Ev>>();
            float last = float.NegativeInfinity;
            foreach (var x in pick)
            {
                float at = firstAt + (float)(x.t - pick[0].t).TotalDays * ReplaySecPerDay;
                if (at < last + MinStormGap)
                {
                    // two flares close together: one storm, the stronger of them
                    if (outList.Count > 0 && (x.t - outList[outList.Count - 1].Value.t).TotalDays * ReplaySecPerDay < MinStormGap)
                    {
                        if (x.s > outList[outList.Count - 1].Value.s) outList[outList.Count - 1] = new KeyValuePair<float, Ev>(outList[outList.Count - 1].Key, x);
                        continue;
                    }
                    at = last + MinStormGap;
                }
                outList.Add(new KeyValuePair<float, Ev>(at, x)); last = at;
            }
            return outList;
        }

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
            bool flares = json != null && TryFlares(json);

            // CMEs are always fetched: the Forecaster needs their speeds even when the storm uses a flare
            json = null;
            yield return Get(Api + "CME" + q, r => json = r);
            var cmes = json != null ? CmeEvents(json) : null;
            if (cmes != null && cmes.Count > 0) Cmes = cmes;
            if (flares) { Done(); yield break; }
            if (json != null && (TryCmeFlares(json) || Keep(cmes ?? new List<Ev>()))) { Done(); yield break; }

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
            Events = found; Strongest = Pick(found); Version++;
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

        static List<Ev> found;

        // strongest event (ties: most recent); also loads it into the fields the game reads
        static Ev Pick(List<Ev> list)
        {
            Ev best = list[0];
            foreach (var e in list) if (e.s > best.s || (Mathf.Approximately(e.s, best.s) && e.t > best.t)) best = e;
            IsFlare = best.flare; ClassType = best.flare ? best.cls : ""; CmeSpeed = best.speed; PeakUtc = best.t; Strength = best.s;
            return best;
        }

        static bool Keep(List<Ev> list)
        {
            if (list.Count == 0) return false;
            list.Sort((a, b) => a.t.CompareTo(b.t));
            found = list; return true;
        }

        // every flare in the window
        static bool TryFlares(string json)
        {
            FlrList list;
            try { list = Wrap<FlrList>(json); } catch { return false; }
            if (list == null || list.items == null) return false;
            var evs = new List<Ev>();
            foreach (var f in list.items)
            {
                if (f == null || string.IsNullOrEmpty(f.classType)) continue;
                float s = FlareStrength(f.classType);
                if (s < 0f) continue;
                DateTime t;
                if (!ParseTime(f.peakTime, out t) && !ParseTime(f.beginTime, out t)) continue;
                evs.Add(new Ev { flare = true, cls = f.classType.Trim(), t = t, s = s });
            }
            return Keep(evs);
        }

        // "M3.5 class flare" / "C1.3 flare" / "X1.0-class flare" in a CME note (not "LASCO C2/C3")
        static readonly Regex FlareInNote = new Regex(@"\b([CMX]\d+(?:\.\d+)?)[\s-]*(?:class\s+)?flare", RegexOptions.IgnoreCase);

        // flares that DONKI links to a CME, class read from the CME's note
        static bool TryCmeFlares(string json)
        {
            CmeList list;
            try { list = Wrap<CmeList>(json); } catch { return false; }
            if (list == null || list.items == null) return false;
            var evs = new List<Ev>(); var seen = new HashSet<string>();
            foreach (var c in list.items)
            {
                if (c == null || c.linkedEvents == null || string.IsNullOrEmpty(c.note)) continue;
                string flrId = null;
                foreach (var l in c.linkedEvents) if (l != null && l.activityID != null && l.activityID.Contains("-FLR-")) { flrId = l.activityID; break; }
                if (flrId == null || !seen.Add(flrId)) continue;   // several CMEs can link the same flare
                var m = FlareInNote.Match(c.note);
                if (!m.Success) continue;
                string cls = m.Groups[1].Value.ToUpperInvariant();
                float s = FlareStrength(cls);
                DateTime t;   // flare start time from its id: "2026-11-05T18:21:00-FLR-001"
                if (s < 0f || !ParseTime(flrId.Substring(0, flrId.IndexOf("-FLR-")), out t)) continue;
                evs.Add(new Ev { flare = true, cls = cls, t = t, s = s });
            }
            return Keep(evs);
        }

        // every CME with a speed (uses the most accurate analysis when marked), oldest first; null if unreadable
        static List<Ev> CmeEvents(string json)
        {
            CmeList list;
            try { list = Wrap<CmeList>(json); } catch { return null; }
            if (list == null || list.items == null) return null;
            var evs = new List<Ev>();
            foreach (var c in list.items)
            {
                if (c == null || c.cmeAnalyses == null || c.cmeAnalyses.Length == 0) continue;
                float v = 0f;
                foreach (var a in c.cmeAnalyses) if (a != null && a.isMostAccurate) v = a.speed;
                if (v <= 0f) foreach (var a in c.cmeAnalyses) if (a != null) v = Mathf.Max(v, a.speed);
                DateTime t;
                if (v <= 0f || !ParseTime(c.startTime, out t)) continue;
                evs.Add(new Ev { flare = false, cls = "", speed = v, t = t, s = CmeStrength(v) });
            }
            evs.Sort((a, b) => a.t.CompareTo(b.t));
            return evs;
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

        // DONKI has typo years ("0023-12-24T20:16Z" in Dec 2023 records): an event from year 23 would sort first and push
        // every Real Sun replay storm thousands of years away, so anything before 2000 or in the future is dropped.
        public static bool ParseTime(string s, out DateTime t)
        {
            t = default(DateTime);
            if (string.IsNullOrEmpty(s)) return false;
            if (!DateTime.TryParse(s.Replace("Z", ""), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out t)) return false;
            return t.Year >= 2000 && t <= DateTime.UtcNow.AddDays(2);
        }

        // ---------------------------------------------------------- saved last result
        // one event per line: F|X1.2|0|2026-11-05T18:21:00Z|0.82
        static string Enc(Ev e)
        {
            return (e.flare ? "F|" : "C|") + e.cls + "|" + e.speed.ToString(CultureInfo.InvariantCulture) + "|" +
                   e.t.ToString("o", CultureInfo.InvariantCulture) + "|" + e.s.ToString(CultureInfo.InvariantCulture);
        }

        static bool Dec(string line, out Ev e)
        {
            e = default(Ev);
            var p = line.Split('|');
            if (p.Length != 5) return false;
            float v, s; DateTime t;
            if (!float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return false;
            if (!float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out s)) return false;
            if (!DateTime.TryParse(p[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out t)) return false;
            e = new Ev { flare = p[0] == "F", cls = p[1], speed = v, t = t.ToUniversalTime(), s = Mathf.Clamp01(s) };
            return true;
        }

        static void Save()
        {
            PlayerPrefs.SetString(CacheKey, Enc(Strongest));   // older builds read this key
            var sb = new System.Text.StringBuilder();
            foreach (var e in Events) sb.Append(Enc(e)).Append('\n');
            PlayerPrefs.SetString(CacheKey + "_all", sb.ToString());
            sb.Length = 0;
            foreach (var e in Cmes) sb.Append(Enc(e)).Append('\n');
            PlayerPrefs.SetString(CacheKey + "_cme", sb.ToString());
            PlayerPrefs.Save();
        }

        static void LoadSaved()
        {
            var list = new List<Ev>(); Ev e;
            var cmes = new List<Ev>();
            foreach (var line in PlayerPrefs.GetString(CacheKey + "_cme", "").Split('\n')) if (Dec(line, out e) && !e.flare) cmes.Add(e);
            if (cmes.Count > 0) Cmes = cmes;
            foreach (var line in PlayerPrefs.GetString(CacheKey + "_all", "").Split('\n')) if (Dec(line, out e)) list.Add(e);
            if (Cmes.Count == 0) Cmes = list.FindAll(y => !y.flare);   // older saves: CMEs were in the main list
            if (list.Count == 0 && Dec(PlayerPrefs.GetString(CacheKey, ""), out e)) list.Add(e);   // saved by an older build
            if (list.Count == 0) return;
            list.Sort((a, b) => a.t.CompareTo(b.t));
            Events = list; Strongest = Pick(list); Version++;
            From = Origin.Saved;
        }
    }
}
