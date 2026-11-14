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
            { "map_hint", new[] { "Planetə və ya peykə toxun  ·  ←/→ seç, Enter — uç", "Tap a planet or a moon  ·  ←/→ to pick, Enter to launch" } },
            { "locked", new[] { "Hələ bağlıdır", "Locked for now" } },
            { "unlock_hint", new[] { "Açmaq üçün: {0} üzərində {1} kəşf tap.", "To unlock: find {1} discoveries on {0}." } },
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
            { "keys", new[] { "WASD — yeri · Boşluq — tullan (saxla: jetpak) · Shift — qaç · E — skan · Q/R və ya siçanı sürüşdür — kamera · Esc — menyu", "WASD — move · Space — jump (hold: jetpack) · Shift — run · E — scan · Q/R or drag the mouse — camera · Esc — menu" } },
            { "keys_titan", new[] { "Boşluq saxla — süzül (qanadlar)", "Hold Space — glide (wings)" } },
            { "scanning", new[] { "Skan edilir...", "Scanning..." } },
            { "storm_in", new[] { "Günəş fırtınası {0} san sonra! Bazaya və ya mağaraya qaç!", "Solar storm in {0} s! Get to the base or a cave!" } },
            { "storm_now", new[] { "FIRTINA! Sığınacağa gir!", "STORM! Take shelter!" } },
            { "dust_in", new[] { "Toz fırtınası {0} san sonra! Enerjini bazada doldur!", "Dust storm in {0} s! Charge up at the base!" } },
            { "shelter", new[] { "Sığınacaq", "Shelter" } },
            { "return_base", new[] { "Bazaya qayıt!", "Return to base!" } },
            { "bip_return", new[] { "Oksigen geri qayıtmağa çatmaya bilər! Kompasdakı evə doğru get.", "You may not have enough oxygen to get back! Follow the house on the compass." } },
            { "tut_move", new[] { "Gəz: WASD və ya sol çubuq. Shift ilə qaç.", "Walk with WASD or the left stick. Hold Shift to run." } },
            { "tut_move_touch", new[] { "Gəzmək üçün sol tərəfdə barmağını sürüşdür.", "Drag on the left side of the screen to walk." } },
            { "tut_jump", new[] { "Tullan: Boşluq. Havada saxla — jetpak!", "Press Space to jump. Hold it in the air for the jetpack!" } },
            { "tut_jump_touch", new[] { "Tullanmaq üçün sağdakı düyməyə bas. Saxla — jetpak!", "Tap the jump button on the right. Hold it for the jetpack!" } },
            { "tut_scan", new[] { "Kompasdakı ağ nöqtəyə get və parlayan yerdə E bas — skan et!", "Follow the white dot on the compass. At the glowing spot, press E to scan!" } },
            { "tut_scan_touch", new[] { "Kompasdakı ağ nöqtəyə get və parlayan yerdə SKAN düyməsinə bas!", "Follow the white dot on the compass. At the glowing spot, tap SCAN!" } },
            { "tut_base", new[] { "Əla! İndi bazaya qayıt — kompasdakı evə bax. Orada oksigen və enerji dolur.", "Great! Now go back to base: follow the house on the compass. Oxygen and power refill there." } },
            { "tut_done", new[] { "Hamısını öyrəndin! İndi qalan kəşfləri tap.", "You know it all! Now find the other discoveries." } },
            { "sheltered", new[] { "Sığınacaqdasan", "You are sheltered" } },
            { "refill", new[] { "Doldurulur...", "Refilling..." } },

            // summary
            { "sum_title", new[] { "Missiya hesabatı", "Mission report" } },
            { "sum_all", new[] { "Bütün kəşflər tapıldı!", "All discoveries found!" } },
            { "star1", new[] { "{0} kəşfin hamısını tap", "Find all {0} discoveries" } },
            { "star2", new[] { "Yarısını xilasetməsiz tap", "Find half with no rescues" } },
            { "star3", new[] { "Yarısını tap, doza {0}%-dən az", "Find half, dose under {0}%" } },
            { "star3_power", new[] { "Yarısını tap, enerji heç bitməsin", "Find half, never run out of power" } },
            { "sum_dose", new[] { "Sənin dozan: {0}%", "Your dose: {0}%" } },
            { "sum_rescues", new[] { "Xilasetmə: {0}", "Rescues: {0}" } },
            { "again", new[] { "Yenidən oyna", "Play again" } },
            { "rescued", new[] { "Bip səni bazaya qaytardı!", "Bip carried you back to base!" } },
            { "dose_full", new[] { "Radiasiya limiti doldu. Bu missiya bitdi — kəşflərin saxlanıldı.", "Radiation limit reached. This mission is over — your discoveries are saved." } },
            { "rescue_limit", new[] { "Bip səni 3 dəfə xilas etdi — bu missiya bitdi. Kəşflərin saxlanıldı.", "Bip rescued you 3 times — this mission is over. Your discoveries are saved." } },
            { "tip_compass", new[] { "Yuxarıdakı kompasa bax: ağ nöqtə ən yaxın kəşfdir.", "Look at the compass at the top: the white dot is the nearest discovery." } },
            { "tip_auto", new[] { "Bir kəşf də gizlidir — onu skan etmək olmur. İpucu: {0}", "One discovery is hidden — you can't scan it. Hint: {0}" } },
            { "power_bonus", new[] { "Enerji +15!", "Power +15!" } },
            { "quiz_title", new[] { "Yoxla özünü!", "Quick check!" } },
            { "quiz_q", new[] { "Bu kəşfin real rəqəmi hansıdır?\n«{0}»", "Which real number goes with this discovery?\n“{0}”" } },
            { "quiz_right", new[] { "Düzdür! Əla yaddaş!", "Correct! Great memory!" } },
            { "quiz_wrong", new[] { "Az qala! Düzgün cavab yaşıldır.", "Almost! The right answer is green." } },
            { "rotate", new[] { "Telefonu yan çevir", "Turn your phone sideways" } },
            { "new", new[] { "YENİ!", "NEW!" } },
            { "locked_card", new[] { "Hələ tapılmayıb", "Not found yet" } },
            { "source", new[] { "Mənbə", "Source" } },
            { "real_data", new[] { "Real rəqəm", "Real number" } },
        };
    }
}
