using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AstroScout
{
    // Two-language text. Azerbaijani first, English second.
    public struct L
    {
        public string az, en;
        public L(string az, string en) { this.az = az; this.en = en; }
        public override string ToString() { return Loc.IsAz ? az : en; }
        public static implicit operator string(L l) { return l.ToString(); }
    }

    public static class Loc
    {
        public static string Lang = "az";
        public static bool IsAz { get { return Lang == "az"; } }

        public static string T(string key)
        {
            string[] v;
            if (S.TryGetValue(key, out v)) return IsAz ? v[0] : v[1];
            return key;
        }

        public static string F(string key, params object[] args) { return string.Format(CultureInfo.InvariantCulture, T(key), args); }

        public static string Num(float x, int decimals = 0)
        {
            string s = x.ToString("F" + decimals, CultureInfo.InvariantCulture);
            return IsAz ? s.Replace('.', ',') : s;
        }

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            // title / menus
            { "subtitle", new[] { "Kiçik astronavtın kəşfləri", "A junior astronaut's discoveries" } },
            { "play", new[] { "Oyna", "Play" } },
            { "journal", new[] { "Kəşf kitabçası", "Discovery book" } },
            { "suit", new[] { "Skafandr rəngi", "Suit color" } },
            { "lang", new[] { "English", "Azərbaycanca" } },
            { "sound_on", new[] { "Səs: açıq", "Sound: on" } },
            { "sound_off", new[] { "Səs: bağlı", "Sound: off" } },
            { "resume", new[] { "Davam et", "Resume" } },
            { "to_map", new[] { "Xəritəyə qayıt", "Back to map" } },
            { "to_title", new[] { "Baş menyu", "Main menu" } },
            { "paused", new[] { "Pauza", "Paused" } },
            { "continue", new[] { "Davam et", "Continue" } },
            { "replay", new[] { "Yenidən göstər", "Replay" } },
            { "close", new[] { "Bağla", "Close" } },
            { "skip", new[] { "Keç", "Skip" } },
            { "back", new[] { "Geri", "Back" } },
            { "credits_ai", new[] { "Kod və mətnlər AI (Claude) köməyi ilə yazılıb. Faktlar NASA, ESA və elmi məqalələrdəndir.", "Code and text written with AI help (Claude). Facts come from NASA, ESA and science papers." } },

            // map
            { "map_title", new[] { "Günəş sistemi", "Solar System" } },
            { "map_hint", new[] { "Planetə və ya peykə toxun", "Tap a planet or a moon" } },
            { "map_scale", new[] { "Ölçülər və məsafələr miqyasda deyil", "Sizes and distances are not to scale" } },
            { "launch", new[] { "Uç!", "Launch!" } },
            { "can_walk", new[] { "Burada gəzmək olar", "You can explore here" } },
            { "cant_walk", new[] { "Burada enmək olmur", "You can't land here" } },
            { "f_gravity", new[] { "Cazibə", "Gravity" } },
            { "f_temp", new[] { "Orta temperatur", "Average temperature" } },
            { "f_day", new[] { "Bir gün", "One day" } },
            { "f_sunlight", new[] { "Günəş işığı çatır", "Sunlight arrives in" } },
            { "f_moons", new[] { "Peyklər", "Moons" } },
            { "f_found", new[] { "Kəşflər", "Discoveries" } },
            { "earth_g", new[] { "Yer × {0}", "Earth × {0}" } },

            // travel
            { "t_distance", new[] { "Məsafə", "Distance" } },
            { "t_trip", new[] { "Real səyahət", "Real trip" } },
            { "t_radio", new[] { "Radio siqnalı", "Radio signal" } },
            { "landing", new[] { "Eniş...", "Landing..." } },

            // HUD
            { "o2", new[] { "Oksigen", "Oxygen" } },
            { "power", new[] { "Enerji", "Power" } },
            { "rad", new[] { "Radiasiya", "Radiation" } },
            { "scan", new[] { "SKAN", "SCAN" } },
            { "found", new[] { "Kəşflər", "Discoveries" } },
            { "vest_on", new[] { "Qalxan: TAXILIB", "Shield vest: ON" } },
            { "vest_off", new[] { "Qalxan: YOX", "Shield vest: OFF" } },
            { "base", new[] { "Baza", "Base" } },
            { "end_mission", new[] { "Missiyanı bitir", "Finish mission" } },
            { "keys", new[] { "WASD — yeri · Boşluq — tullan (saxla: jetpak) · Shift — qaç · E — skan · Siçan — kamera", "WASD — move · Space — jump (hold: jetpack) · Shift — run · E — scan · Mouse — camera" } },
            { "keys_titan", new[] { "Boşluq saxla — süzül (qanadlar)", "Hold Space — glide (wings)" } },
            { "scanning", new[] { "Skan edilir...", "Scanning..." } },
            { "storm_in", new[] { "Günəş fırtınası {0} san sonra! Bazaya və ya mağaraya qaç!", "Solar storm in {0} s! Get to the base or a cave!" } },
            { "storm_now", new[] { "FIRTINA! Sığınacağa gir!", "STORM! Take shelter!" } },
            { "dust_in", new[] { "Toz fırtınası yaxınlaşır", "Dust storm coming" } },
            { "sheltered", new[] { "Sığınacaqdasan", "You are sheltered" } },
            { "refill", new[] { "Doldurulur...", "Refilling..." } },

            // summary
            { "sum_title", new[] { "Missiya hesabatı", "Mission report" } },
            { "sum_all", new[] { "Bütün kəşflər tapıldı!", "All discoveries found!" } },
            { "star1", new[] { "6 kəşfin hamısını tap", "Find all 6 discoveries" } },
            { "star2", new[] { "Xilasediciyə ehtiyac olmasın", "No rescues needed" } },
            { "star3", new[] { "Radiasiya dozası 60%-dən az", "Radiation dose under 60%" } },
            { "sum_dose", new[] { "Sənin dozan: {0}%", "Your dose: {0}%" } },
            { "sum_rescues", new[] { "Xilasetmə: {0}", "Rescues: {0}" } },
            { "again", new[] { "Yenidən oyna", "Play again" } },
            { "rescued", new[] { "Bip səni bazaya qaytardı!", "Bip carried you back to base!" } },
            { "dose_full", new[] { "Radiasiya limiti doldu. Bu missiya bitdi — kəşflərin saxlanıldı.", "Radiation limit reached. This mission is over — your discoveries are saved." } },
            { "rotate", new[] { "Telefonu yan çevir", "Turn your phone sideways" } },
            { "new", new[] { "YENİ!", "NEW!" } },
            { "locked_card", new[] { "Hələ tapılmayıb", "Not found yet" } },
            { "source", new[] { "Mənbə", "Source" } },
            { "real_data", new[] { "Real rəqəm", "Real number" } },
        };
    }
}
