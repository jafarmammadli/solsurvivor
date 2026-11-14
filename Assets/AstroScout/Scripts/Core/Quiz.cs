using System.Collections.Generic;

namespace AstroScout
{
    // One end-of-run quiz question. answers[right] is correct; "why" is the fun fact shown after answering.
    public class QuizQ
    {
        public string q; public string[] answers; public int right; public string why;
        public QuizQ(string q, int right, string why, params string[] answers) { this.q = q; this.right = right; this.why = why; this.answers = answers; }
    }

    // Hand-written questions, keyed by world id + discovery kind (Data.Worlds[].disc[].kind).
    // Facts match the discovery cards (NASA sources listed there). Wrong answers stay in the
    // same unit or category as the right one, so you have to remember, not guess from the format.
    public static class Quiz
    {
        public static QuizQ For(string worldId, string kind)
        {
            QuizQ q; return Q.TryGetValue(worldId + "/" + kind, out q) ? q : null;
        }

        static readonly Dictionary<string, QuizQ> Q = new Dictionary<string, QuizQ>
        {
            // ---------------------------------------------------------------- Moon
            { "moon/gravity", new QuizQ("You can jump 50 cm high on Earth.\nHow high could you jump on the Moon?", 1,
                "Moon gravity is 6 times weaker, so the same push sends you about 6 times higher — 3 meters!",
                "About 1 meter", "About 3 meters", "About 50 meters") },
            { "moon/antenna", new QuizQ("You say \"Hi!\" to mission control from the Moon.\nHow long until you hear their reply?", 0,
                "Radio takes 1.3 seconds each way — there and back is about 2.6 seconds. Almost a normal chat!",
                "About 2.6 seconds", "About 2.6 minutes", "About 2.6 hours") },
            { "moon/ice", new QuizQ("True or false?\nSome craters at the Moon's south pole have NEVER seen sunlight.", 0,
                "True! The Moon is barely tilted, so the Sun never climbs high enough to light those crater floors. Ice has hidden there for billions of years.",
                "True", "False") },
            { "moon/pit", new QuizQ("Moon days reach +127 °C and nights −173 °C.\nWhere could astronauts stay near a comfy +17 °C?", 1,
                "Shaded pit floors stay near +17 °C all the time, and the rock above blocks radiation too.",
                "On a sunny hilltop", "Inside a shaded Moon pit", "In an icy polar crater") },
            { "moon/dust", new QuizQ("Why is Moon dust as sharp as tiny bits of glass?", 2,
                "On Earth, wind and water round off sand grains. The Moon has neither, so its dust stays jagged.",
                "It is frozen solid", "Astronauts' boots chipped it", "No wind or water ever smooths it") },
            { "moon/crater", new QuizQ("You leave a footprint on the Moon.\nHow long could it last?", 2,
                "No wind, no rain: the Apollo footprints from 1969 are still there, and they could last millions of years.",
                "Until tomorrow", "About 100 years", "Millions of years") },

            // ---------------------------------------------------------------- Mars
            { "mars/gravity", new QuizQ("Odd one out: on which world would the same jump take you HIGHEST?", 2,
                "The Moon wins: its gravity (1.6 m/s²) is weaker than Mars' (3.7) and much weaker than Earth's (9.8).",
                "Earth", "Mars", "The Moon") },
            { "mars/antenna", new QuizQ("A Mars rover spots a cliff ahead.\nWhy can't a driver on Earth just steer it live?", 0,
                "A radio message takes 3 to 22 minutes each way, so rovers have to make many decisions by themselves.",
                "Each message takes minutes to arrive", "Radio doesn't work on Mars", "Rovers have no antenna") },
            { "mars/rust", new QuizQ("What makes Mars look red?", 1,
                "Iron in the rocks and dust has rusted — the same thing that happens to an old bicycle left in the rain.",
                "Hot lava under the ground", "Rusty iron in the dust", "Red plants") },
            { "mars/delta", new QuizQ("True or false?\nJezero crater, where Perseverance landed, was once a lake.", 0,
                "True! Billions of years ago a river filled a lake 35 km wide here. Its mud layers might still hold signs of ancient life.",
                "True", "False") },
            { "mars/moxie", new QuizQ("The MOXIE machine made breathable oxygen on Mars.\nWhat did it make it from?", 1,
                "Martian air is mostly carbon dioxide (CO₂). MOXIE split off the oxygen: 122 grams in 16 runs.",
                "Ice from the poles", "The thin Martian air", "Red rocks") },
            { "mars/heli", new QuizQ("Flying the Ingenuity helicopter on Mars was very hard.\nWhy?", 2,
                "Mars air is about 100 times thinner than Earth's, so the blades had almost nothing to push on. It still flew 72 times!",
                "Mars gravity is stronger than Earth's", "It is always windy", "The air is about 100 times thinner") },

            // ---------------------------------------------------------------- Europa
            { "europa/gravity", new QuizQ("True or false?\nYou can jump higher on Europa than on the Moon.", 0,
                "True! Europa's gravity is 1.3 m/s², a bit weaker than the Moon's 1.6 — about 7.5 times higher than on Earth.",
                "True", "False") },
            { "europa/antenna", new QuizQ("A message from the Moon takes 1.3 seconds.\nAbout how long does one from Europa take?", 1,
                "33 to 54 minutes — over 1,500 times longer, because Jupiter is so far away.",
                "About 13 seconds", "About 40 minutes", "About 4 days") },
            { "europa/ocean", new QuizQ("Europa hides an ocean under its ice.\nHow much water might it hold?", 2,
                "Maybe twice as much as all of Earth's oceans — on a moon smaller than our Moon!",
                "As much as one big lake", "Half of Earth's oceans", "About twice Earth's oceans") },
            { "europa/cracks", new QuizQ("Europa's surface is only 40–90 million years old.\nWhat does that tell us?", 0,
                "Europa itself is 4.5 billion years old, but its ice keeps cracking and refreezing, so old craters get covered up.",
                "Its ice keeps renewing itself", "Europa formed after the dinosaurs", "Space rocks never hit Europa") },
            { "europa/oxygen", new QuizQ("Europa makes about 1,000 tons of oxygen every day.\nHow?", 1,
                "Jupiter's radiation splits water molecules in the ice into hydrogen and oxygen.",
                "Plants in the ocean", "Radiation splits water in the ice", "Volcanoes breathe it out") },
            { "europa/vault", new QuizQ("Why does Europa Clipper keep its electronics inside a metal vault?", 0,
                "Jupiter's magnetic field is 20,000 times stronger than Earth's and traps fierce radiation that would fry computer chips.",
                "To shield them from radiation", "To keep them warm", "To keep Europa's dust out") },

            // ---------------------------------------------------------------- Titan
            { "titan/fly", new QuizQ("On Titan you could fly with wings strapped to your arms.\nWhat makes that possible?", 2,
                "Air 4 times denser than Earth's and gravity only 1/7 of Earth's. NASA's Dragonfly drone will fly there in 2034.",
                "Strong winds lift you up", "There is no air to slow you", "Thick air and weak gravity") },
            { "titan/antenna", new QuizQ("You send \"Hello!\" from Titan to Earth.\nWhat's the longest you might wait for the reply?", 1,
                "Up to 92 minutes each way — so a hello and a reply can take about 3 hours.",
                "About 3 minutes", "About 3 hours", "About 3 days") },
            { "titan/sea", new QuizQ("Kraken Mare is a sea on Titan bigger than the Caspian Sea.\nWhat is it full of?", 1,
                "Liquid methane and ethane — on Earth those are gases we burn for cooking. At −179 °C they are liquid.",
                "Salty water", "Liquid methane and ethane", "Melted rock") },
            { "titan/rain", new QuizQ("True or false?\nRaindrops on Titan fall faster than on Earth.", 1,
                "False! Titan's methane drops drift down at 1.6 m/s — Earth's rain falls up to 9 m/s. Thick air and weak gravity slow them.",
                "True", "False") },
            { "titan/haze", new QuizQ("What is Titan's thick orange air mostly made of?", 0,
                "Nitrogen (95%) — just like Earth's air is mostly nitrogen (78%). The orange haze comes from sunlight breaking up methane.",
                "Nitrogen", "Oxygen", "Methane") },
            { "titan/pebbles", new QuizQ("The Huygens probe photographed pebbles where it landed.\nWhat were they made of?", 2,
                "Water ice — at −179 °C it is as hard as rock. Liquid once rolled these pebbles smooth.",
                "Iron", "Frozen methane", "Water ice") },
        };
    }
}
