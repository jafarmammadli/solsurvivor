using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // Short looping 2D animations that explain each discovery (720 x 720 stage, origin in the centre).
    public static class Explainers
    {
        static MonoBehaviour H;

        static readonly Color Sky = Gfx.Hex("#081028");
        static readonly Color EarthBlue = Gfx.Hex("#3d7bd9");
        static readonly Color EarthGreen = Gfx.Hex("#4caf50");
        static readonly Color Suit = Gfx.Hex("#ff8c42");

        public static IEnumerator Run(string kind, WorldDef w, MonoBehaviour host)
        {
            H = host;
            switch (kind)
            {
                case "gravity": return Gravity(w);
                case "fly": return Fly(w);
                case "antenna": return Antenna(w);
                case "ice": return Ice(w);
                case "pit": return Pit(w);
                case "dust": return Dust(w);
                case "crater": return Crater(w);
                case "rust": return Rust(w);
                case "delta": return Delta(w);
                case "moxie": return Moxie(w);
                case "heli": return Heli(w);
                case "ocean": return Ocean(w);
                case "cracks": return Cracks(w);
                case "oxygen": return Oxygen(w);
                case "vault": return Vault(w);
                case "sea": return Sea(w);
                case "rain": return Rain(w);
                case "haze": return Haze(w);
                case "pebbles": return Pebbles(w);
            }
            return Gravity(w);
        }

        static Coroutine Go(IEnumerator e) { return H.StartCoroutine(e); }

        // ------------------------------------------------------------ gravity
        static IEnumerator Gravity(WorldDef w)
        {
            float ratio = 9.8f / w.gravity;
            string rtxt = "×" + (Mathf.Abs(ratio - Mathf.Round(ratio)) < 0.1f ? Loc.Num(Mathf.Round(ratio)) : Loc.Num(ratio, 1));
            while (true)
            {
                A2.Clear();
                A2.Box(new Vector2(-180, 0), new Vector2(330, 660), new Color(1, 1, 1, 0.04f), 0.6f);
                A2.Box(new Vector2(180, 0), new Vector2(330, 660), new Color(1, 1, 1, 0.04f), 0.6f);
                A2.Label(Loc.T("x_earth"), new Vector2(-180, 300), 36, Color.white);
                A2.Label(w.name, new Vector2(180, 300), 36, w.accent);
                A2.Rect(new Vector2(-180, -262), new Vector2(330, 44), EarthGreen);
                A2.Rect(new Vector2(180, -262), new Vector2(330, 44), w.ground);
                A2.Label("9.8 m/s²", new Vector2(-180, -312), 28, UI.Muted);
                A2.Label(w.gravityTxt, new Vector2(180, -312), 28, UI.Muted);
                var k1 = A2.Kid(new Vector2(-180, -180), 1f, Suit);
                var k2 = A2.Kid(new Vector2(180, -180), 1f, Suit);
                A2.Step(0);
                yield return A2.WaitTap(new Vector2(0, 120));
                float hE = 34f, hW = Mathf.Min(hE * ratio, 360f);
                float tE = 0.55f, tW = tE * Mathf.Pow(ratio, 0.55f);
                A2.Step(1); Sfx.Jump();
                Go(Jump(k1, -180f, hE, tE));
                yield return Jump(k2, -180f, hW, tW);
                var m1 = A2.Line(new Vector2(-300, -124 + hE), new Vector2(-60, -124 + hE), 4, UI.Yellow);
                var m2 = A2.Line(new Vector2(60, -124 + hW), new Vector2(300, -124 + hW), 4, UI.Yellow);
                var big = A2.Label(rtxt, new Vector2(180, -100 + hW * 0.5f), 72, UI.Yellow);
                big.transform.localScale = Vector3.zero;
                A2.Step(2);
                yield return A2.Scale(big.transform, 1f, 0.4f, Ease.Back);
                yield return A2.Wait(2.2f);
            }
        }

        static IEnumerator Jump(Transform kid, float baseY, float h, float dur)
        {
            var r = (RectTransform)kid; float x = r.anchoredPosition.x;
            yield return A2.Tween(0.15f, k => r.localScale = new Vector3(1f + 0.1f * k, 1f - 0.12f * k, 1), Ease.Out);
            r.localScale = Vector3.one;
            yield return A2.Tween(dur, k => r.anchoredPosition = new Vector2(x, baseY + h * 4f * k * (1f - k)), Ease.Linear);
            yield return A2.Tween(0.18f, k => r.localScale = new Vector3(1f + 0.12f * (1 - k), 1f - 0.14f * (1 - k), 1), Ease.Out);
        }

        // ------------------------------------------------------------ fly (Titan)
        static IEnumerator Fly(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Rect(new Vector2(0, 0), new Vector2(720, 720), Gfx.A(Gfx.Hex("#c98a4a"), 0.25f));
                var rnd = new Rand(3);
                for (int i = 0; i < 70; i++) A2.Circle(new Vector2(rnd.R(-350, 350), rnd.R(-260, 330)), rnd.R(6, 12), new Color(1f, 0.85f, 0.6f, 0.25f));
                A2.Rect(new Vector2(0, -320), new Vector2(720, 80), w.ground);
                A2.Label(Loc.T("x_air_4_times_denser_than_ea"), new Vector2(0, 300), 30, Color.white, 680);
                A2.Step(0);
                yield return A2.Wait(0.5f);
                A2.Label(Loc.T("x_gravity_1_7_of_earth"), new Vector2(0, 255), 30, UI.Yellow, 680);
                A2.Step(1);
                var kid = A2.Kid(new Vector2(-300, -220), 0.9f, Suit);
                var wl = A2.Box(new Vector2(-55, 10), new Vector2(110, 14), Gfx.Hex("#ffe1b3"), 0.3f, kid);
                var wr = A2.Box(new Vector2(55, 10), new Vector2(110, 14), Gfx.Hex("#ffe1b3"), 0.3f, kid);
                wl.transform.SetAsFirstSibling(); wr.transform.SetAsFirstSibling();
                var r = (RectTransform)kid;
                yield return A2.Tween(3.6f, k =>
                {
                    float x = -300f + 600f * k;
                    float y = -220f + Mathf.Sin(k * Mathf.PI) * 260f + Mathf.Sin(k * 18f) * 10f;
                    r.anchoredPosition = new Vector2(x, y);
                    float flap = Mathf.Sin(k * 40f) * 18f;
                    wl.rectTransform.localRotation = Quaternion.Euler(0, 0, flap);
                    wr.rectTransform.localRotation = Quaternion.Euler(0, 0, -flap);
                }, Ease.Linear);
                A2.Step(2);
                // drone
                var drone = A2.Group(new Vector2(-260, 120));
                A2.Box(Vector2.zero, new Vector2(90, 26), Color.white, 0.4f, drone);
                for (int i = 0; i < 4; i++) A2.Box(new Vector2(-60 + i * 40, 22), new Vector2(42, 6), UI.Muted, 0.2f, drone);
                A2.Label(Loc.T("x_dragonfly_2034"), new Vector2(0, -40), 26, UI.Yellow, 300, TextAnchor.MiddleCenter, drone);
                yield return A2.Move(drone, new Vector2(150, 160), 2.2f);
                yield return A2.Wait(1.2f);
            }
        }

        // ------------------------------------------------------------ antenna / radio delay
        static IEnumerator Antenna(WorldDef w)
        {
            float minM = w.radioMin, maxM = w.radioMax; bool seconds = maxM <= 0f;
            while (true)
            {
                A2.Clear();
                var from = new Vector2(-240, 40); var to = new Vector2(250, 40);
                A2.Glow(from, 240, Gfx.A(w.accent, 0.25f)); A2.Circle(from, 150, w.ground);
                A2.Icon("radio", from + new Vector2(0, 110), 70, Color.white);
                A2.Glow(to, 260, Gfx.A(EarthBlue, 0.3f)); A2.Circle(to, 170, EarthBlue);
                A2.Circle(to + new Vector2(-30, 20), 60, EarthGreen); A2.Circle(to + new Vector2(30, -40), 44, EarthGreen);
                A2.Label(w.name, from + new Vector2(0, -120), 32, w.accent);
                A2.Label(Loc.T("x_earth"), to + new Vector2(0, -125), 32, Color.white);
                for (int i = 0; i < 14; i++) A2.Rect(Vector2.Lerp(from, to, (i + 0.5f) / 14f), new Vector2(12, 4), new Color(1, 1, 1, 0.25f));
                A2.Label(w.distance, new Vector2(0, 150), 30, UI.Muted, 600);
                var clock = A2.Label(seconds ? "0.0 s" : "0 min", new Vector2(0, -230), 72, Color.white, 600);
                var lbl = A2.Label(Loc.T("x_message_on_its_way"), new Vector2(0, -300), 30, UI.Muted, 640);
                A2.Step(0);
                yield return A2.WaitTap(new Vector2(0, -140));
                var pulse = A2.Glow(from, 70, UI.Yellow);
                float dur = seconds ? 1.28f : 3.2f;
                A2.Step(1); Go(A2.Trail(pulse, dur));
                yield return A2.Tween(dur, k =>
                {
                    pulse.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k);
                    clock.text = seconds ? Loc.Num(1.28f * k, 1) + " s" : Mathf.RoundToInt(maxM * k) + " " + "min";
                }, Ease.Linear);
                Object.Destroy(pulse.gameObject);
                Sfx.Radio();
                clock.text = seconds ? "1.3 s" : Loc.Num(minM) + "–" + Loc.Num(maxM) + " " + "min";
                lbl.text = Loc.T(seconds ? "x_almost_a_live_chat" : "x_the_delay_changes_as_the_p");
                clock.color = UI.Yellow;
                var back = A2.Glow(to, 70, UI.Green);
                A2.Step(2); Go(A2.Trail(back, seconds ? 1.28f : 1.6f));
                yield return A2.Tween(seconds ? 1.28f : 1.6f, k => back.rectTransform.anchoredPosition = Vector2.Lerp(to, from, k), Ease.Linear);
                yield return A2.Wait(2.4f);
            }
        }

        // ------------------------------------------------------------ ice in shadowed craters
        static IEnumerator Ice(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Rect(new Vector2(0, -230), new Vector2(720, 300), w.groundDark);
                A2.Circle(new Vector2(60, -80), 420, Sky);
                A2.Rect(new Vector2(0, 160), new Vector2(720, 400), Sky);
                var sun = A2.Glow(new Vector2(-330, -40), 160, UI.Yellow); A2.Circle(new Vector2(-330, -40), 54, Color.white);
                A2.Label(Loc.T("x_sun_on_the_horizon"), new Vector2(-200, 40), 26, UI.Yellow, 300);
                A2.Step(0);
                yield return A2.WaitTap(new Vector2(-200, 140));
                var rays = new Image[6];
                for (int i = 0; i < rays.Length; i++)
                {
                    Vector2 a = new Vector2(-300, -40 + i * 6);
                    Vector2 b = new Vector2(250, -60 - i * 10 + 30);
                    rays[i] = A2.Line(a, a, 4, Gfx.A(UI.Yellow, 0.7f));
                    float delay = i * 0.08f;
                    Go(Ray(rays[i], a, b, delay));
                }
                A2.Rect(new Vector2(60, -210), new Vector2(330, 120), Gfx.A(Color.black, 0.35f));
                A2.Label(Loc.T("x_eternal_shadow"), new Vector2(60, -150), 28, UI.Muted, 300);
                A2.Step(1);
                yield return A2.Wait(1.2f);
                var crystals = new Image[7];
                A2.Step(2);
                for (int i = 0; i < crystals.Length; i++)
                {
                    crystals[i] = A2.Icon("star", new Vector2(-40 + i * 34, -235 + (i % 2) * 14), 30, UI.Cyan);
                    crystals[i].transform.localScale = Vector3.zero;
                    Go(A2.Scale(crystals[i].transform, 1f, 0.3f, Ease.Back));
                    yield return A2.Wait(0.08f);
                }
                A2.Icon("thermo", new Vector2(250, -180), 70, UI.Cyan);
                A2.Label("< −157 °C", new Vector2(250, -250), 34, UI.Cyan, 260);
                yield return A2.Wait(1.4f);
                // ice -> water -> oxygen + fuel
                var g = A2.Group(new Vector2(0, 230));
                A2.Box(Vector2.zero, new Vector2(680, 120), new Color(1, 1, 1, 0.07f), 0.7f, g);
                A2.Icon("star", new Vector2(-260, 0), 60, UI.Cyan, g);
                A2.Icon("next", new Vector2(-185, 0), 40, UI.Muted, g);
                A2.Icon("drop", new Vector2(-110, 0), 60, UI.Cyan, g);
                A2.Icon("next", new Vector2(-35, 0), 40, UI.Muted, g);
                A2.Icon("o2", new Vector2(50, 0), 60, Color.white, g);
                A2.Label(Loc.T("x_air"), new Vector2(50, -48), 22, UI.Muted, 120, TextAnchor.MiddleCenter, g);
                A2.Label("+", new Vector2(125, 0), 44, UI.Muted, 60, TextAnchor.MiddleCenter, g);
                A2.Icon("rocket", new Vector2(200, 0), 60, UI.Orange, g);
                A2.Label(Loc.T("x_fuel"), new Vector2(200, -48), 22, UI.Muted, 140, TextAnchor.MiddleCenter, g);
                A2.GroupAlpha(g, 0f);
                yield return A2.FadeGroup(g, 1f, 0.5f);
                for (int k = 0; k < 6; k++)
                {
                    foreach (var c in crystals) c.transform.localScale = Vector3.one * (0.8f + Random.value * 0.4f);
                    yield return A2.Wait(0.25f);
                }
                yield return A2.Wait(1.5f);
            }
        }

        static IEnumerator Ray(Image img, Vector2 a, Vector2 b, float delay)
        {
            yield return A2.Wait(delay);
            yield return A2.Tween(0.6f, k => A2.SetLine(img, a, Vector2.Lerp(a, b, k)), Ease.Out);
        }

        // ------------------------------------------------------------ lunar pit
        static IEnumerator Pit(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                var skyImg = A2.Rect(new Vector2(0, 190), new Vector2(720, 340), Gfx.Hex("#0c1838"));
                A2.Rect(new Vector2(-230, -180), new Vector2(260, 360), w.ground);
                A2.Rect(new Vector2(230, -180), new Vector2(260, 360), w.ground);
                A2.Rect(new Vector2(0, -290), new Vector2(720, 140), w.ground);
                A2.Rect(new Vector2(0, -60), new Vector2(200, 120), Sky);
                A2.Box(new Vector2(0, -170), new Vector2(560, 120), Gfx.Hex("#151b2c"), 0.9f);
                var kid = A2.Kid(new Vector2(150, -175), 0.75f, Suit);
                var sun = A2.Circle(new Vector2(-250, 280), 70, UI.Yellow);
                var temp = A2.Label("+127 °C", new Vector2(-180, 60), 40, UI.Orange, 260);
                var inside = A2.Label("+17 °C", new Vector2(-120, -170), 40, UI.Green, 240);
                A2.Icon("thermo", new Vector2(-230, -170), 50, UI.Green);
                A2.Label(Loc.T("x_inside_the_pit_always"), new Vector2(-60, -235), 22, UI.Muted, 420);
                // radiation arrows that stop at the rock
                var arrows = new Image[5];
                for (int i = 0; i < arrows.Length; i++) arrows[i] = A2.Line(new Vector2(-300 + i * 150, 330), new Vector2(-300 + i * 150, 330), 5, Gfx.A(UI.Red, 0.8f));
                A2.Step(0);
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    bool night = cycle == 1;
                    if (night) A2.Step(1);
                    yield return A2.Tween(0.8f, k =>
                    {
                        skyImg.color = Color.Lerp(night ? Gfx.Hex("#0c1838") : Gfx.Hex("#020308"), night ? Gfx.Hex("#020308") : Gfx.Hex("#0c1838"), k);
                        sun.rectTransform.anchoredPosition = new Vector2(night ? -250 + 500 * k : 250 - 500 * k, 280 + Mathf.Sin(k * Mathf.PI) * 30f);
                    }, Ease.InOut);
                    temp.text = night ? "−173 °C" : "+127 °C"; temp.color = night ? UI.Cyan : UI.Orange;
                    for (int i = 0; i < arrows.Length; i++)
                    {
                        float x = -300 + i * 150; float stop = Mathf.Abs(x) < 110 ? -110f : -10f;
                        Go(Drop(arrows[i], new Vector2(x, 330), new Vector2(x, stop), i * 0.1f));
                    }
                    yield return A2.Wait(1.6f);
                }
                A2.Step(2);
                A2.Label(Loc.T("x_rock_blocks_radiation"), new Vector2(0, 230), 30, Color.white, 600);
                yield return A2.Wait(2f);
            }
        }

        static IEnumerator Drop(Image img, Vector2 a, Vector2 b, float delay)
        {
            yield return A2.Wait(delay);
            yield return A2.Tween(0.5f, k => A2.SetLine(img, a, Vector2.Lerp(a, b, k)), Ease.In);
        }

        // ------------------------------------------------------------ sharp dust
        static IEnumerator Dust(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Label(Loc.T("x_earth_sand"), new Vector2(-180, 300), 32, Color.white);
                A2.Label(Loc.T("x_moon_dust"), new Vector2(180, 300), 32, w.accent);
                A2.Circle(new Vector2(-180, 60), 320, Gfx.Hex("#3a2f1c")); A2.Ring(new Vector2(-180, 60), 330, UI.Muted);
                A2.Circle(new Vector2(180, 60), 320, Gfx.Hex("#2a2b30")); A2.Ring(new Vector2(180, 60), 330, UI.Muted);
                A2.Step(0);
                yield return A2.Wait(0.6f);
                var r = new Rand(5);
                for (int i = 0; i < 16; i++)
                {
                    var p = r.InCircle(110f);
                    A2.Circle(new Vector2(-180, 60) + p, r.R(26, 44), Gfx.Hex("#d9b77a"));
                }
                for (int i = 0; i < 16; i++)
                {
                    var p = r.InCircle(110f);
                    var s = A2.Icon("star", new Vector2(180, 60) + p, r.R(36, 56), Gfx.Hex("#b9bbc0"));
                    s.rectTransform.localRotation = Quaternion.Euler(0, 0, r.R(0, 360));
                }
                A2.Step(1);
                yield return A2.Wait(0.8f);
                A2.Icon("drop", new Vector2(-240, -180), 56, UI.Cyan); A2.Label(Loc.T("x_water"), new Vector2(-240, -235), 24, UI.Muted, 160);
                A2.Icon("wing", new Vector2(-120, -180), 60, UI.Muted); A2.Label(Loc.T("x_wind"), new Vector2(-120, -235), 24, UI.Muted, 160);
                A2.Label(Loc.T("x_smooth_it"), new Vector2(-180, -280), 26, UI.Green, 300);
                A2.Icon("drop", new Vector2(120, -180), 56, Gfx.A(UI.Cyan, 0.3f)); A2.Icon("close", new Vector2(120, -180), 60, UI.Red);
                A2.Icon("wing", new Vector2(240, -180), 60, Gfx.A(UI.Muted, 0.3f)); A2.Icon("close", new Vector2(240, -180), 60, UI.Red);
                A2.Label(Loc.T("x_stays_sharp"), new Vector2(180, -280), 26, UI.Red, 300);
                A2.Step(2);
                yield return A2.Wait(1.2f);
                for (int k = 0; k < 3; k++)
                {
                    yield return A2.Tween(0.6f, t => { }, Ease.Linear);
                }
                yield return A2.Wait(2.5f);
            }
        }

        // ------------------------------------------------------------ craters
        static IEnumerator Crater(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Label(Loc.T("x_earth_has_air"), new Vector2(-180, 310), 28, Color.white, 340);
                A2.Label(Loc.T("x_moon_no_air"), new Vector2(180, 310), 28, w.accent, 340);
                A2.Rect(new Vector2(-180, 60), new Vector2(340, 300), Gfx.A(EarthBlue, 0.3f));
                A2.Rect(new Vector2(-180, -180), new Vector2(340, 180), EarthGreen);
                A2.Rect(new Vector2(180, -180), new Vector2(340, 180), w.ground);
                A2.Step(0);
                var m1 = A2.Glow(new Vector2(-300, 300), 50, UI.Orange); var m2 = A2.Glow(new Vector2(60, 300), 50, UI.Orange);
                Go(A2.Move(m1.transform, new Vector2(-120, -10), 1.2f, Ease.In));
                Go(A2.Tween(1.2f, k => A2.Alpha(m1, k < 0.5f ? 1f : 1f - (k - 0.5f) * 2f), Ease.Linear));
                Go(A2.Trail(m2, 1.2f));
                yield return A2.Move(m2.transform, new Vector2(220, -90), 1.2f, Ease.In);
                Object.Destroy(m2.gameObject);
                var flash = A2.Glow(new Vector2(220, -90), 200, Color.white);
                A2.Step(1); Sfx.Land(0.7f);
                Go(A2.Fade(flash, 0f, 0.5f));
                A2.Box(new Vector2(220, -98), new Vector2(120, 30), w.groundDark, 1f);
                A2.Label(Loc.T("x_shooting_star"), new Vector2(-180, -40), 26, UI.Yellow, 300);
                A2.Label(Loc.T("x_crater"), new Vector2(220, -40), 30, UI.Yellow, 300);
                yield return A2.Wait(0.8f);
                var r = new Rand(7);
                for (int i = 0; i < 6; i++)
                {
                    var c = A2.Box(new Vector2(r.R(80, 300), r.R(-250, -130)), new Vector2(r.R(30, 70), r.R(12, 20)), w.groundDark, 1f);
                    c.transform.localScale = Vector3.zero; Go(A2.Scale(c.transform, 1f, 0.25f, Ease.Back));
                    yield return A2.Wait(0.18f);
                }
                for (int i = 0; i < 6; i++) A2.Box(new Vector2(40 + i * 46, -280 + (i % 2) * 14), new Vector2(18, 30), Gfx.A(Color.black, 0.5f), 1f);
                A2.Step(2);
                A2.Label(Loc.T("x_prints_last_millions_of_ye"), new Vector2(0, -330), 28, Color.white, 680);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ rust (Mars)
        static IEnumerator Rust(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                var fe = new Image[5];
                for (int i = 0; i < 5; i++)
                {
                    fe[i] = A2.Circle(new Vector2(-260 + i * 46, 160), 44, Gfx.Hex("#9aa3b0"));
                    A2.Label(Loc.T("x_fe"), Vector2.zero, 22, UI.Ink, 60, TextAnchor.MiddleCenter, fe[i].transform);
                }
                var ox = new Image[5];
                for (int i = 0; i < 5; i++)
                {
                    ox[i] = A2.Circle(new Vector2(120 + i * 46, 260), 34, UI.Cyan);
                    A2.Label("O", Vector2.zero, 20, UI.Ink, 60, TextAnchor.MiddleCenter, ox[i].transform);
                }
                A2.Step(0);
                A2.Label(Loc.T("x_iron"), new Vector2(-170, 220), 26, UI.Muted, 200);
                A2.Label(Loc.T("x_oxygen"), new Vector2(210, 310), 26, UI.Muted, 200);
                yield return A2.Wait(0.8f);
                A2.Step(1);
                for (int i = 0; i < 5; i++) Go(A2.Move(ox[i].transform, fe[i].rectTransform.anchoredPosition + new Vector2(18, 18), 0.9f, Ease.InOut));
                yield return A2.Wait(1.0f);
                yield return A2.Tween(0.6f, k => { foreach (var f in fe) f.color = Color.Lerp(Gfx.Hex("#9aa3b0"), Gfx.Hex("#b5532e"), k); }, Ease.Linear);
                A2.Step(2);
                A2.Label(Loc.T("x_rust"), new Vector2(160, 160), 48, UI.Orange, 300);
                var planet = A2.Circle(new Vector2(0, -160), 260, Gfx.Hex("#9aa3b0"));
                A2.Glow(new Vector2(0, -160), 340, Gfx.A(UI.Orange, 0.2f)).transform.SetSiblingIndex(planet.transform.GetSiblingIndex());
                yield return A2.Tween(1.6f, k => planet.color = Color.Lerp(Gfx.Hex("#9aa3b0"), Gfx.Hex("#c8643c"), k), Ease.InOut);
                A2.Label(Loc.T("x_rusty_dust_makes_mars_red"), new Vector2(0, -330), 30, Color.white, 680);
                yield return A2.Wait(2.4f);
            }
        }

        // ------------------------------------------------------------ ancient delta (Mars)
        static IEnumerator Delta(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Circle(new Vector2(40, -20), 560, Gfx.Hex("#7a4630"));
                A2.Circle(new Vector2(40, -20), 500, Gfx.Hex("#a85e3a"));
                A2.Step(0);
                var river = A2.Line(new Vector2(-360, 220), new Vector2(-360, 220), 26, UI.Cyan);
                yield return A2.Tween(1.0f, k => A2.SetLine(river, new Vector2(-360, 220), Vector2.Lerp(new Vector2(-360, 220), new Vector2(-170, 120), k)), Ease.Out);
                var lake = A2.Circle(new Vector2(40, -20), 10, Gfx.A(UI.Cyan, 0.85f));
                yield return A2.Tween(1.4f, k => lake.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(10f, 470f, k), Ease.Out);
                A2.Label(Loc.T("x_lake_35_km_wide"), new Vector2(40, -20), 34, Color.white, 420);
                A2.Step(1);
                var fan = A2.Group(new Vector2(-150, 100));
                for (int i = 0; i < 5; i++)
                {
                    var b = A2.Box(new Vector2(i * 10, -i * 12), new Vector2(180 - i * 24, 34), Color.Lerp(Gfx.Hex("#d9a070"), Gfx.Hex("#8a4a2c"), i / 4f), 0.9f, fan);
                    b.rectTransform.localRotation = Quaternion.Euler(0, 0, -28f);
                }
                fan.localScale = Vector3.zero;
                yield return A2.Scale(fan, 1f, 1.0f, Ease.Out);
                A2.Label(Loc.T("x_delta"), new Vector2(-150, 190), 28, UI.Yellow, 200);
                yield return A2.Wait(1.0f);
                A2.Label(Loc.T("x_billions_of_years_later"), new Vector2(0, 300), 30, UI.Muted, 600);
                yield return A2.Tween(1.6f, k => { A2.Alpha(lake, 0.85f * (1f - k)); A2.Alpha(river, 1f - k); }, Ease.InOut);
                A2.Step(2);
                A2.Label(Loc.T("x_the_layers_remain_like_a_h"), new Vector2(0, -320), 28, Color.white, 680);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ MOXIE
        static IEnumerator Moxie(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                var box = A2.Box(new Vector2(0, 40), new Vector2(220, 220), Gfx.Hex("#e8b94a"), 0.5f);
                A2.Label(Loc.T("x_moxie"), new Vector2(0, 40), 40, UI.Ink, 220, TextAnchor.MiddleCenter);
                A2.Label(Loc.T("x_mars_air_co2"), new Vector2(-230, 230), 28, UI.Muted, 300);
                A2.Label(Loc.T("x_oxygen_o2"), new Vector2(230, 230), 28, UI.Cyan, 300);
                var counter = A2.Label("0 g", new Vector2(0, -170), 64, Color.white, 400);
                A2.Label(Loc.T("x_a_small_dog_s_breathing_fo"), new Vector2(0, -250), 28, UI.Muted, 680);
                float total = 0f;
                for (int n = 0; n < 6; n++)
                {
                    if (n == 0) A2.Step(0);
                    var mol = A2.Group(new Vector2(-360, 40 + Random.Range(-60f, 60f)));
                    A2.Circle(Vector2.zero, 34, Gfx.Hex("#3a3f4a"), mol);
                    A2.Circle(new Vector2(-30, 0), 28, UI.Red, mol); A2.Circle(new Vector2(30, 0), 28, UI.Red, mol);
                    yield return A2.Move(mol, new Vector2(-60, 40), 0.6f, Ease.InOut);
                    Object.Destroy(mol.gameObject);
                    if (n == 0) A2.Step(1);
                    var o2 = A2.Group(new Vector2(60, 40));
                    if (n == 2) A2.Step(2);
                    A2.Circle(new Vector2(-14, 0), 30, UI.Cyan, o2); A2.Circle(new Vector2(14, 0), 30, UI.Cyan, o2);
                    Go(A2.Move(o2, new Vector2(330, 40 + Random.Range(-80f, 80f)), 0.8f, Ease.Out));
                    total += 122f / 6f;
                    counter.text = Mathf.RoundToInt(total) + " g";
                    box.transform.localScale = Vector3.one * 1.05f; yield return A2.Wait(0.05f); box.transform.localScale = Vector3.one;
                }
                counter.text = "122 g";
                yield return A2.Wait(2.4f);
            }
        }

        // ------------------------------------------------------------ helicopter
        static IEnumerator Heli(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Rect(new Vector2(0, -300), new Vector2(720, 120), w.ground);
                A2.Label(Loc.T("x_earth_air"), new Vector2(-210, 300), 26, UI.Muted, 300);
                A2.Label(Loc.T("x_mars_air"), new Vector2(200, 300), 26, w.accent, 300);
                A2.Box(new Vector2(-210, 200), new Vector2(240, 140), new Color(1, 1, 1, 0.06f), 0.6f);
                A2.Box(new Vector2(200, 200), new Vector2(240, 140), new Color(1, 1, 1, 0.06f), 0.6f);
                var r = new Rand(9);
                for (int i = 0; i < 60; i++) A2.Circle(new Vector2(-210 + r.R(-105, 105), 200 + r.R(-55, 55)), 10, Gfx.A(UI.Cyan, 0.8f));
                A2.Circle(new Vector2(200, 200), 10, Gfx.A(UI.Cyan, 0.8f));
                A2.Label(Loc.T("x_100_times_thinner"), new Vector2(200, 110), 24, UI.Yellow, 300);
                A2.Step(0);
                yield return A2.Wait(0.6f);
                var heli = A2.Group(new Vector2(-280, -225));
                A2.Box(Vector2.zero, new Vector2(46, 40), Gfx.Hex("#e8b94a"), 0.4f, heli);
                A2.Rect(new Vector2(0, 40), new Vector2(6, 40), UI.Muted, heli);
                var ra = A2.Box(new Vector2(0, 48), new Vector2(180, 8), Color.white, 0.2f, heli);
                var rb = A2.Box(new Vector2(0, 62), new Vector2(180, 8), Color.white, 0.2f, heli);
                A2.Line(new Vector2(-14, -18), new Vector2(-34, -40), 4, UI.Muted, heli); A2.Line(new Vector2(14, -18), new Vector2(34, -40), 4, UI.Muted, heli);
                A2.Step(1);
                var count = A2.Label(Loc.F("x_flight", 0), new Vector2(0, 30), 46, Color.white, 600);
                var hr = (RectTransform)heli;
                for (int f = 1; f <= 6; f++)
                {
                    float x0 = hr.anchoredPosition.x, x1 = Mathf.Min(280f, x0 + 95f);
                    yield return A2.Tween(0.7f, k =>
                    {
                        hr.anchoredPosition = new Vector2(Mathf.Lerp(x0, x1, k), -225f + Mathf.Sin(k * Mathf.PI) * 130f);
                        float s = Mathf.Abs(Mathf.Sin(k * 60f));
                        ra.rectTransform.localScale = new Vector3(0.2f + s, 1, 1); rb.rectTransform.localScale = new Vector3(1.2f - s, 1, 1);
                    }, Ease.Linear);
                    int shown = f == 6 ? 72 : f * 12;
                    count.text = Loc.F("x_flight", shown);
                }
                A2.Step(2);
                A2.Label(Loc.T("x_17_km_24_m_high_128_min"), new Vector2(0, -40), 28, UI.Yellow, 700);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ hidden ocean (Europa)
        static IEnumerator Ocean(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                var c = new Vector2(-90, 0);
                var shell = A2.Circle(c, 10, Gfx.Hex("#eef2f6"));
                var ocean = A2.Circle(c, 10, Gfx.Hex("#2a6fd0"));
                var core = A2.Circle(c, 10, Gfx.Hex("#7a5a44"));
                A2.Step(0);
                yield return A2.Tween(0.8f, k => shell.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(10, 520, k), Ease.Out);
                A2.Step(1);
                yield return A2.Tween(0.8f, k => ocean.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(10, 470, k), Ease.Out);
                yield return A2.Tween(0.8f, k => core.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(10, 330, k), Ease.Out);
                A2.Line(c + new Vector2(0, 252), new Vector2(200, 270), 3, Color.white);
                A2.Label(Loc.T("x_ice_29_km"), new Vector2(270, 270), 28, Color.white, 260, TextAnchor.MiddleLeft);
                A2.Line(c + new Vector2(150, 150), new Vector2(200, 160), 3, UI.Cyan);
                A2.Label(Loc.T("x_ocean_60_150_km"), new Vector2(270, 160), 28, UI.Cyan, 260, TextAnchor.MiddleLeft);
                A2.Line(c + new Vector2(80, 0), new Vector2(200, 40), 3, UI.Muted);
                A2.Label(Loc.T("x_rock"), new Vector2(270, 40), 28, UI.Muted, 260, TextAnchor.MiddleLeft);
                yield return A2.Wait(1.0f);
                A2.Step(2);
                var e = A2.Icon("drop", new Vector2(160, -200), 70, EarthBlue);
                A2.Label(Loc.T("x_earth_s_oceans"), new Vector2(160, -260), 22, UI.Muted, 220);
                var eu = A2.Icon("drop", new Vector2(300, -200), 10, UI.Cyan);
                yield return A2.Tween(0.8f, k => eu.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(10, 112, k), Ease.Back);
                A2.Label("× 2", new Vector2(300, -290), 40, UI.Yellow, 200);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ cracks (Europa)
        static IEnumerator Cracks(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Rect(new Vector2(0, 40), new Vector2(720, 380), Gfx.Hex("#eae6dc"));
                A2.Rect(new Vector2(0, -250), new Vector2(720, 200), Gfx.Hex("#2a6fd0"));
                A2.Label(Loc.T("x_ocean"), new Vector2(0, -300), 28, Color.white, 300);
                A2.Step(0);
                var lines = new Image[3];
                Vector2[] a = { new Vector2(-340, 120), new Vector2(-200, 230), new Vector2(60, 230) };
                Vector2[] b = { new Vector2(340, -20), new Vector2(140, -140), new Vector2(-40, -140) };
                for (int i = 0; i < 3; i++)
                {
                    lines[i] = A2.Line(a[i], a[i], 6, Gfx.Hex("#6a3a24"));
                    int ii = i;
                    yield return A2.Tween(0.6f, k => A2.SetLine(lines[ii], a[ii], Vector2.Lerp(a[ii], b[ii], k)), Ease.Out);
                }
                yield return A2.Tween(1.0f, k => { foreach (var l in lines) l.rectTransform.sizeDelta = new Vector2(l.rectTransform.sizeDelta.x, Mathf.Lerp(6f, 22f, k)); }, Ease.InOut);
                A2.Step(1);
                var up = A2.Glow(new Vector2(-40, -140), 80, UI.Cyan);
                yield return A2.Move(up.transform, new Vector2(0, 40), 1.2f, Ease.InOut);
                yield return A2.Tween(0.6f, k => { foreach (var l in lines) l.color = Color.Lerp(Gfx.Hex("#6a3a24"), Gfx.Hex("#9a5a38"), k); }, Ease.Linear);
                A2.Step(2);
                A2.Label(Loc.T("x_1_2_km_wide"), new Vector2(-180, 300), 30, Color.white, 320);
                A2.Label(Loc.T("x_40_90_million_years_old"), new Vector2(180, 300), 30, UI.Yellow, 340);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ oxygen from radiation (Europa)
        static IEnumerator Oxygen(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Circle(new Vector2(-470, 120), 520, Gfx.Hex("#d9b48a"));
                for (int i = 0; i < 3; i++) A2.Ring(new Vector2(-470, 120), 640 + i * 140, Gfx.A(UI.Purple, 0.35f));
                A2.Label(Loc.T("x_jupiter"), new Vector2(-300, 320), 30, Color.white, 260);
                A2.Rect(new Vector2(120, -260), new Vector2(600, 200), Gfx.Hex("#eef2f6"));
                A2.Label(Loc.T("x_europa_s_ice"), new Vector2(120, -320), 26, UI.Ink, 400);
                var count = A2.Label("0 t", new Vector2(160, 250), 64, UI.Cyan, 400);
                A2.Label(Loc.T("x_oxygen_every_day"), new Vector2(160, 190), 26, UI.Muted, 400);
                float tons = 0f;
                for (int n = 0; n < 7; n++)
                {
                    var p = A2.Glow(new Vector2(-180, 160), 40, UI.Purple);
                    if (n == 0) A2.Step(0);
                    Go(A2.Trail(p, 0.45f));
                    var target = new Vector2(Random.Range(-60f, 320f), -160f);
                    yield return A2.Move(p.transform, target, 0.45f, Ease.In);
                    Object.Destroy(p.gameObject);
                    var o2 = A2.Group(target);
                    if (n == 0) A2.Step(1);
                    A2.Circle(new Vector2(-12, 0), 26, UI.Cyan, o2); A2.Circle(new Vector2(12, 0), 26, UI.Cyan, o2);
                    Go(A2.Move(o2, target + new Vector2(Random.Range(-40f, 40f), 160f), 1.2f, Ease.Out));
                    tons += 1000f / 7f; count.text = Mathf.RoundToInt(tons) + " t";
                }
                count.text = "≈1000 t";
                A2.Step(2);
                A2.Label(Loc.T("x_breath_for_1_million_peopl"), new Vector2(160, 120), 26, UI.Yellow, 520);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ Jupiter & the radiation vault
        static IEnumerator Vault(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Label(Loc.T("x_moon_from_earth"), new Vector2(-250, 300), 24, UI.Muted, 240);
                A2.Circle(new Vector2(-250, 230), 14, Color.white);
                A2.Label(Loc.T("x_jupiter_from_europa"), new Vector2(90, 300), 24, UI.Muted, 300);
                var jup = A2.Circle(new Vector2(90, 120), 14, Gfx.Hex("#d9b48a"));
                yield return A2.Tween(1.0f, k => jup.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(14f, 300f, k), Ease.Out);
                A2.Step(0);
                A2.Label("× 24", new Vector2(300, 140), 52, UI.Yellow, 200);
                yield return A2.Wait(0.8f);
                var vault = A2.Box(new Vector2(-170, -180), new Vector2(200, 160), Gfx.Hex("#aab4c2"), 0.3f);
                A2.Box(new Vector2(-170, -180), new Vector2(150, 110), Gfx.Hex("#1a2a20"), 0.2f);
                A2.Rect(new Vector2(-170, -180), new Vector2(90, 50), UI.Green);
                A2.Label(Loc.T("x_1_cm_aluminum"), new Vector2(-170, -290), 24, UI.Muted, 300);
                A2.Label(Loc.T("x_magnetic_field_nearth_20_0"), new Vector2(170, -180), 32, Color.white, 360);
                A2.Step(1);
                for (int n = 0; n < 8; n++)
                {
                    var p = A2.Glow(new Vector2(Random.Range(-320f, -20f), 320f), 34, UI.Red);
                    Go(A2.Trail(p, 0.35f));
                    Vector2 hit = new Vector2(Random.Range(-250f, -90f), -100f);
                    yield return A2.Move(p.transform, hit, 0.35f, Ease.In);
                    Go(A2.Move(p.transform, hit + new Vector2(Random.Range(-160f, 160f), 140f), 0.4f, Ease.Out));
                    Go(A2.Fade(p, 0f, 0.4f));
                    if (n == 3) A2.Step(2);
                }
                yield return A2.Wait(2f);
            }
        }

        // ------------------------------------------------------------ Kraken vs Caspian (Titan)
        static IEnumerator Sea(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Label(Loc.T("x_caspian_sea"), new Vector2(-190, 290), 30, Color.white, 320);
                A2.Label(Loc.T("x_kraken_mare_titan"), new Vector2(170, 290), 30, w.accent, 360);
                var cas = A2.Group(new Vector2(-190, 30));
                A2.Box(new Vector2(0, 40), new Vector2(120, 260), EarthBlue, 1f, cas);
                A2.Box(new Vector2(-20, -90), new Vector2(150, 160), EarthBlue, 1f, cas);
                var kr = A2.Group(new Vector2(170, 30));
                A2.Box(new Vector2(0, 50), new Vector2(170, 280), Gfx.Hex("#3a2412"), 1f, kr);
                A2.Box(new Vector2(-30, -100), new Vector2(200, 170), Gfx.Hex("#3a2412"), 1f, kr);
                A2.Box(new Vector2(50, -20), new Vector2(120, 120), Gfx.Hex("#3a2412"), 1f, kr);
                cas.localScale = Vector3.zero; kr.localScale = Vector3.zero;
                A2.Step(0);
                yield return A2.Scale(cas, 1f, 0.7f, Ease.Back);
                A2.Label(Loc.T("x_371_000_km"), new Vector2(-190, -230), 30, UI.Cyan, 320);
                yield return A2.WaitTap(new Vector2(170, 30));
                A2.Step(1);
                yield return A2.Scale(kr, 1f, 0.7f, Ease.Back);
                A2.Label(Loc.T("x_400_000_km"), new Vector2(170, -230), 30, UI.Orange, 340);
                A2.Step(2);
                A2.Label(Loc.T("x_not_water_liquid_methane_a"), new Vector2(0, -310), 28, UI.Yellow, 700);
                yield return A2.Wait(3f);
            }
        }

        // ------------------------------------------------------------ slow rain (Titan)
        static IEnumerator Rain(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Label(Loc.T("x_rain_on_earth"), new Vector2(-190, 300), 28, Color.white, 320);
                A2.Label(Loc.T("x_rain_on_titan"), new Vector2(190, 300), 28, w.accent, 320);
                A2.Rect(new Vector2(-190, -300), new Vector2(320, 30), EarthGreen);
                A2.Rect(new Vector2(190, -300), new Vector2(320, 30), w.ground);
                var d1 = A2.Icon("drop", new Vector2(-190, 180), 40, UI.Cyan);
                var d2 = A2.Icon("drop", new Vector2(190, 180), 62, UI.Orange);
                // speeds sit under the titles so the falling drops never cover them
                var s1 = A2.Label("9 m/s", new Vector2(-190, 250), 34, UI.Cyan, 300);
                var s2 = A2.Label("1.6 m/s", new Vector2(190, 250), 34, UI.Orange, 300);
                A2.Step(0); Go(A2.Trail(d1, 0.55f, 0.04f));
                Go(A2.Move(d1.transform, new Vector2(-190, -270), 0.55f, Ease.In));
                A2.Step(1); Go(A2.Trail(d2, 3.1f, 0.1f));
                yield return A2.Move(d2.transform, new Vector2(190, -270), 3.1f, Ease.Linear);
                A2.Step(2);
                A2.Label(Loc.T("x_6_times_slower"), new Vector2(0, 30), 52, UI.Yellow, 600);
                yield return A2.Wait(2.2f);
            }
        }

        // ------------------------------------------------------------ haze (Titan)
        static IEnumerator Haze(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                var e = new Vector2(-220, 140); var t = new Vector2(150, 40);
                A2.Circle(e, 150, Gfx.A(EarthBlue, 0.35f)); A2.Circle(e, 130, EarthBlue);
                A2.Label(Loc.T("x_earth"), e + new Vector2(0, -110), 26, Color.white, 200);
                var atm = A2.Circle(t, 260, Gfx.A(UI.Orange, 0.35f));
                A2.Circle(t, 220, Gfx.Hex("#c47a2c"));
                A2.Label(Loc.T("x_titan"), t + new Vector2(0, -190), 26, w.accent, 200);
                yield return A2.Tween(1.0f, k => atm.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(230f, 420f, k), Ease.Out);
                A2.Step(0);
                A2.Label(Loc.T("x_air_10_times_higher"), t + new Vector2(0, 230), 26, UI.Yellow, 360);
                A2.Step(1);
                var n2 = Img(new Vector2(-220, -200), 170, UI.Cyan, 0.95f);
                var ch4 = Img(new Vector2(-220, -200), 170, UI.Orange, 0.05f);
                ch4.fillClockwise = false;
                A2.Label(Loc.T("x_95_nitrogen"), new Vector2(40, -170), 28, UI.Cyan, 300, TextAnchor.MiddleLeft);
                A2.Label(Loc.T("x_5_methane"), new Vector2(40, -230), 28, UI.Orange, 300, TextAnchor.MiddleLeft);
                for (int i = 0; i < 12; i++)
                {
                    var p = A2.Glow(t + new Vector2(Random.Range(-180f, 180f), Random.Range(-60f, 200f)), 30, Gfx.A(UI.Orange, 0.9f));
                    if (i == 0) A2.Step(2);
                    Go(A2.Move(p.transform, ((RectTransform)p.transform).anchoredPosition + new Vector2(Random.Range(-40f, 40f), -60f), 2f, Ease.Linear));
                    yield return A2.Wait(0.12f);
                }
                A2.Label(Loc.T("x_sunlight_breaks_methane_or"), new Vector2(0, -320), 26, Color.white, 700);
                yield return A2.Wait(2.6f);
            }
        }

        // ------------------------------------------------------------ Huygens pebbles (Titan)
        static IEnumerator Pebbles(WorldDef w)
        {
            while (true)
            {
                A2.Clear();
                A2.Rect(new Vector2(0, 120), new Vector2(720, 480), Gfx.A(Gfx.Hex("#c98a4a"), 0.3f));
                A2.Rect(new Vector2(0, -260), new Vector2(720, 200), w.ground);
                var probe = A2.Group(new Vector2(0, 330));
                A2.Box(new Vector2(0, 80), new Vector2(200, 70), new Color(1, 1, 1, 0.85f), 1f, probe);
                A2.Line(new Vector2(-90, 50), new Vector2(-30, 0), 3, Color.white, probe); A2.Line(new Vector2(90, 50), new Vector2(30, 0), 3, Color.white, probe);
                A2.Box(new Vector2(0, -10), new Vector2(110, 40), Gfx.Hex("#e8b94a"), 0.8f, probe);
                A2.Step(0);
                yield return A2.Move(probe, new Vector2(0, -130), 2.4f, Ease.Out);
                A2.Step(1); Sfx.Land(0.6f);
                A2.Label(Loc.T("x_14_january_2005"), new Vector2(0, 220), 40, Color.white, 600);
                var r = new Rand(13);
                for (int i = 0; i < 9; i++)
                {
                    var pb = A2.Box(new Vector2(r.R(-320, 320), r.R(-320, -220)), new Vector2(r.R(40, 80), r.R(26, 44)), Gfx.Hex("#e2ddd2"), 1f);
                    pb.transform.localScale = Vector3.zero; Go(A2.Scale(pb.transform, 1f, 0.3f, Ease.Back));
                    yield return A2.Wait(0.12f);
                }
                A2.Step(2);
                A2.Label(Loc.T("x_ice_pebbles_smoothed_by_li"), new Vector2(0, 150), 28, UI.Yellow, 700);
                A2.Label(Loc.T("x_first_landing_in_the_outer"), new Vector2(0, 90), 26, UI.Muted, 700);
                yield return A2.Wait(2.8f);
            }
        }

        static Image Img(Vector2 pos, float d, Color c, float fill)
        {
            var img = A2.Circle(pos, d, c);
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = 2; img.fillAmount = fill;
            return img;
        }

    }

}
