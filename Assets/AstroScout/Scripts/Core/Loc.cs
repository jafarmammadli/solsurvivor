using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AstroScout
{
    public static class Loc
    {
        public static string T(string key)
        {
            string v;
            return S.TryGetValue(key, out v) ? v : key;
        }

        public static string F(string key, params object[] args) { return string.Format(CultureInfo.InvariantCulture, T(key), args); }

        public static string Num(float x, int decimals = 0)
        {
            return x.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        static readonly Dictionary<string, string> S = new Dictionary<string, string>
        {
            // title / menus
            { "subtitle", "A junior astronaut's discoveries" },
            { "play", "Play" },
            { "journal", "Discovery book" },
            { "suit", "Suit color" },
            { "sound_on", "Sound: on" },
            { "sound_off", "Sound: off" },
            { "resume", "Resume" },
            { "to_map", "Back to map" },
            { "to_title", "Main menu" },
            { "paused", "Paused" },
            { "continue", "Continue" },
            { "replay", "Replay" },
            { "close", "Close" },
            { "skip", "Skip" },
            { "back", "Back" },
            { "credits_ai", "Code and text written with AI help (Claude). Facts come from NASA, ESA and science papers." },

            // map
            { "map_title", "Solar System" },
            { "map_hint", "Tap a planet or a moon  ·  ←/→ to pick, Enter to launch" },
            { "locked", "Locked for now" },
            { "unlock_hint", "To unlock: find {1} discoveries on {0}." },
            { "map_scale", "Sizes and distances are not to scale" },
            { "launch", "Launch!" },
            { "can_walk", "You can explore here" },
            { "cant_walk", "You can't land here" },
            { "f_gravity", "Gravity" },
            { "f_temp", "Average temperature" },
            { "f_day", "One day" },
            { "f_sunlight", "Sunlight arrives in" },
            { "f_moons", "Moons" },
            { "f_found", "Discoveries" },
            { "earth_g", "Earth × {0}" },

            // travel
            { "t_distance", "Distance" },
            { "t_trip", "Real trip" },
            { "t_radio", "Radio signal" },
            { "landing", "Landing..." },

            // HUD
            { "o2", "Oxygen" },
            { "power", "Power" },
            { "rad", "Radiation" },
            { "scan", "SCAN" },
            { "found", "Discoveries" },
            { "vest_on", "Shield vest: ON" },
            { "vest_off", "Shield vest: OFF" },
            { "base", "Base" },
            { "end_mission", "Finish mission" },
            { "keys", "WASD — move · Space — jump (hold: jetpack) · Shift — run · E — scan · Q/R or drag the mouse — camera · Esc — menu" },
            { "keys_titan", "Hold Space — glide (wings)" },
            { "scanning", "Scanning..." },
            { "storm_in", "Solar storm in {0} s! Get to the base or a cave!" },
            { "storm_now", "STORM! Take shelter!" },
            { "dust_in", "Dust storm in {0} s! Charge up at the base!" },
            { "flare_real", "Real flare: {0} on {1} (NASA DONKI)" },
            { "cme_real", "Real Sun eruption: {0} on {1} (NASA DONKI)" },
            { "tag_live", "LIVE NASA DATA" },
            { "tag_saved", "saved data" },
            { "flare_classes", "Solar flares are ranked A, B, C, M and X. Each letter is 10 times stronger than the one before. X is the strongest!" },
            { "cme_what", "A CME is a giant cloud of hot gas blown off the Sun. Fast ones travel more than 1000 km every second!" },
            { "shelter", "Shelter" },
            { "return_base", "Return to base!" },
            { "bip_return", "You may not have enough oxygen to get back! Follow the house on the compass." },
            { "tut_move", "Walk with WASD or the left stick. Hold Shift to run." },
            { "tut_move_touch", "Drag on the left side of the screen to walk." },
            { "tut_jump", "Press Space to jump. Hold it in the air for the jetpack!" },
            { "tut_jump_touch", "Tap the jump button on the right. Hold it for the jetpack!" },
            { "tut_scan", "Follow the white dot on the compass. At the glowing spot, press E to scan!" },
            { "tut_scan_touch", "Follow the white dot on the compass. At the glowing spot, tap SCAN!" },
            { "tut_base", "Great! Now go back to base: follow the house on the compass. Oxygen and power refill there." },
            { "tut_done", "You know it all! Now find the other discoveries." },
            { "sheltered", "You are sheltered" },
            { "refill", "Refilling..." },

            // summary
            { "sum_title", "Mission report" },
            { "sum_all", "All discoveries found!" },
            { "star1", "Find all {0} discoveries" },
            { "star2", "Find half with no rescues" },
            { "star3", "Find half, dose under {0}%" },
            { "star3_power", "Find half, never run out of power" },
            { "sum_dose", "Your dose: {0}%" },
            { "sum_rescues", "Rescues: {0}" },
            { "again", "Play again" },
            { "rescued", "Bip carried you back to base!" },
            { "dose_full", "Radiation limit reached. This mission is over — your discoveries are saved." },
            { "rescue_limit", "Bip rescued you 3 times — this mission is over. Your discoveries are saved." },
            { "tip_compass", "Look at the compass at the top: the white dot is the nearest discovery." },
            { "tip_auto", "One discovery is hidden — you can't scan it. Hint: {0}" },
            { "power_bonus", "Power +15!" },
            { "quiz_title", "Quick check!" },
            { "quiz_q", "Which real number goes with this discovery?\n“{0}”" },
            { "quiz_right", "Correct! Great memory!" },
            { "quiz_wrong", "Almost! The right answer is green." },
            { "rotate", "Turn your phone sideways" },
            { "new", "NEW!" },
            { "locked_card", "Not found yet" },
            { "source", "Source" },
            { "real_data", "Real number" },
        };
    }
}
