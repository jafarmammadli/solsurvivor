using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // In-world interface: meters, compass, Bip's speech bubble and touch controls.
    public class HUD
    {
        public RectTransform root;
        Image o2Fill, powFill, radFill; Text o2Val, powVal, radVal, o2Lbl, powLbl, radLbl;
        RectTransform compass; readonly List<Image> markers = new List<Image>(); Image baseMarker; Text nearText;
        Text foundText, foundLbl; readonly List<Image> dots = new List<Image>();
        RectTransform bubble; Text bubbleText; float bubbleUntil; readonly List<string> queue = new List<string>();
        public RectTransform touchGroup; GameObject scanBtnGo; RectTransform scanPrompt; Text scanPromptText;
        Image scanRing; Button vestBtn, finishBtn; Text keyHint;
        RectTransform banner; Text bannerText; Image bannerImg;
        RectTransform flare; Text flareText, flareTag; Image flareTagImg; bool flareDirty = true, saidFlare;
        public Image fade;
        Image pauseBtn, vestImg; Rect safe;
        WorldScene world;
        // last values shown, so text is only rebuilt when it changes (no per-frame garbage)
        readonly int[] shown = { -1, -1, -1 }; int shownFound = -1, shownDist = -1; Poi shownNear, shownScan; bool shownPad; int shownMode = -1;
        // first-time tutorial: 0 move, 1 jump, 2 scan, 3 back to base, 4 done
        int tut = 4; float tutMove; bool saidReturn;
        static readonly string[] TutKeys = { "tut_move", "tut_jump", "tut_scan", "tut_base" };
        static readonly Color VestOnCol = new Color(0.184f, 0.561f, 0.353f), VestOffCol = new Color(0.227f, 0.29f, 0.416f);

        public void Build(System.Action onPause, System.Action onVest, System.Action onFinish)
        {
            root = UI.Fill(UI.Root, "HUD");

            // camera drag area (behind everything else)
            var pad = UI.Fill(root, "Camera pad");
            var padImg = pad.gameObject.AddComponent<Image>(); padImg.color = new Color(0, 0, 0, 0); padImg.raycastTarget = true;
            pad.gameObject.AddComponent<CamPad>();

            // meters
            var mp = UI.Panel(root, "Meters", new Color(0.04f, 0.07f, 0.17f, 0.72f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -22), new Vector2(470, 200), 1f, false);
            Meter(mp.transform, 0, "o2", UI.Cyan, out o2Fill, out o2Val, out o2Lbl);
            Meter(mp.transform, 1, "power", UI.Yellow, out powFill, out powVal, out powLbl);
            Meter(mp.transform, 2, "rad", UI.Green, out radFill, out radVal, out radLbl);

            // compass
            var cp = UI.Panel(root, "Compass", new Color(0.04f, 0.07f, 0.17f, 0.72f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(720, 66), 1.2f, false);
            compass = (RectTransform)cp.transform;
            compass.gameObject.AddComponent<RectMask2D>();
            UI.Img(compass, "Tick", UI.WhiteSprite, new Color(1, 1, 1, 0.6f), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(4, 16));
            baseMarker = UI.Icon(compass, "home", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 38);
            nearText = UI.Txt(root, "Nearest", "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -112), new Vector2(900, 40));
            UI.Shade(nearText);

            // discoveries
            var fp = UI.Panel(root, "Found", new Color(0.04f, 0.07f, 0.17f, 0.72f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -22), new Vector2(300, 120), 1f, false);
            foundLbl = UI.Txt(fp.transform, "Label", "", 24, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(110, -28), new Vector2(190, 34));
            foundText = UI.Txt(fp.transform, "Count", "0/6", 44, Color.white, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-80, -30), new Vector2(140, 50), UI.Black);
            for (int i = 0; i < Data.MaxDisc; i++)
                dots.Add(UI.Img(fp.transform, "Dot", UI.Circle, new Color(1, 1, 1, 0.18f), new Vector2(0, 0), new Vector2(40 + i * 44, 32), new Vector2(30, 30)));

            var pb = UI.Btn(root, "Pause", null, new Color(0.04f, 0.07f, 0.17f, 0.8f), Color.white, new Vector2(1, 1), new Vector2(-394, -70), new Vector2(112, 112), onPause, "pause");
            pauseBtn = pb.GetComponent<Image>();

            // Bip bubble
            var bp = UI.Panel(root, "Bip bubble", new Color(0.95f, 0.97f, 1f, 0.97f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(980, 120), 1.2f, false);
            bubble = (RectTransform)bp.transform;
            var face = UI.Img(bubble, "Bip", UI.Circle, Gfx.Hex("#1a2340"), new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(84, 84));
            UI.Img(face.transform, "Eye", UI.Round, UI.Cyan, new Vector2(0.5f, 0.5f), new Vector2(-14, 4), new Vector2(14, 22));
            UI.Img(face.transform, "Eye", UI.Round, UI.Cyan, new Vector2(0.5f, 0.5f), new Vector2(14, 4), new Vector2(14, 22));
            var bt = UI.Fill(bubble, "Text", 124, 10, 24, 10);
            bubbleText = UI.TxtOn(bt, "", 30, UI.Ink, TextAnchor.MiddleLeft, UI.Bold);
            bubble.gameObject.AddComponent<Button>().onClick.AddListener(() => bubbleUntil = 0f);   // tap to skip
            bubble.gameObject.SetActive(false);

            // storm banner
            bannerImg = UI.Panel(root, "Banner", new Color(0.85f, 0.15f, 0.2f, 0.92f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -292), new Vector2(980, 78), 1.2f, false);
            banner = (RectTransform)bannerImg.transform;
            bannerText = UI.TxtOn(UI.Fill(banner, "Text", 20, 0, 20, 0), "", 32, Color.white, TextAnchor.MiddleCenter, UI.Black);
            banner.gameObject.SetActive(false);

            // the real flare behind the Moon's solar storm (NASA DONKI), shown under the storm banner
            var fl = UI.Panel(root, "Flare", new Color(0.04f, 0.07f, 0.17f, 0.88f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -376), new Vector2(980, 54), 1.2f, false);
            flare = (RectTransform)fl.transform;
            flareText = UI.TxtOn(UI.Fill(flare, "Text", 24, 0, 256, 0), "", 26, Color.white, TextAnchor.MiddleLeft, UI.Bold);
            flareText.verticalOverflow = VerticalWrapMode.Truncate;   // one line: best fit shrinks the long CME text
            flareText.resizeTextForBestFit = true; flareText.resizeTextMinSize = 18; flareText.resizeTextMaxSize = 26;
            flareTagImg = UI.Panel(flare, "Tag", UI.Green, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(236, 38), 1f, false);
            flareTag = UI.TxtOn(UI.Fill(flareTagImg.transform, "T", 6, 0, 6, 0), "", 22, UI.Ink, TextAnchor.MiddleCenter, UI.Black);
            flare.gameObject.SetActive(false);
            SpaceWeather.OnUpdated += () => flareDirty = true;   // the live fetch can land mid-storm

            // scan progress ring
            scanRing = UI.Img(root, "Scan ring", UI.RingSprite, UI.Cyan, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(170, 170));
            scanRing.type = Image.Type.Filled; scanRing.fillMethod = Image.FillMethod.Radial360; scanRing.fillOrigin = 2; scanRing.fillAmount = 0f;
            scanRing.gameObject.SetActive(false);

            // desktop scan prompt
            var sp = UI.Panel(root, "Scan prompt", new Color(0.06f, 0.1f, 0.24f, 0.92f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(620, 92), 1.4f, false);
            scanPrompt = (RectTransform)sp.transform;
            UI.Icon(scanPrompt, "scan", UI.Cyan, new Vector2(0, 0.5f), new Vector2(54, 0), 54);
            scanPromptText = UI.TxtOn(UI.Fill(scanPrompt, "Text", 96, 0, 20, 0), "", 32, Color.white, TextAnchor.MiddleLeft, UI.Black);
            scanPrompt.gameObject.SetActive(false);

            // base buttons
            vestBtn = UI.Btn(root, "Vest", "", Gfx.Hex("#3a4a6a"), Color.white, new Vector2(0.5f, 0), new Vector2(-280, 290), new Vector2(480, 96), onVest, "shield", 30);
            finishBtn = UI.Btn(root, "Finish", "", UI.Green, UI.Ink, new Vector2(0.5f, 0), new Vector2(280, 290), new Vector2(480, 96), onFinish, "check", 30);
            vestImg = vestBtn.GetComponent<Image>();
            vestBtn.gameObject.SetActive(false); finishBtn.gameObject.SetActive(false);

            // touch controls
            touchGroup = UI.Fill(root, "Touch");
            var joyArea = UI.Box(touchGroup, "Joystick", new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(760, 620));
            var ja = joyArea.gameObject.AddComponent<Image>(); ja.color = new Color(0, 0, 0, 0); ja.raycastTarget = true;
            var joy = joyArea.gameObject.AddComponent<Joystick>();
            var ringImg = UI.Img(joyArea, "Ring", UI.RingSprite, new Color(1, 1, 1, 0.35f), new Vector2(0, 0), Joystick.Rest, new Vector2(280, 280));
            var knobImg = UI.Img(joyArea, "Knob", UI.Circle, new Color(1, 1, 1, 0.55f), new Vector2(0, 0), Joystick.Rest, new Vector2(120, 120));
            joy.ring = (RectTransform)ringImg.transform; joy.knob = (RectTransform)knobImg.transform;
            joy.ring.anchorMin = joy.ring.anchorMax = joy.knob.anchorMin = joy.knob.anchorMax = new Vector2(0, 0);
            joy.ring.pivot = joy.knob.pivot = new Vector2(0.5f, 0.5f);
            joy.ring.anchoredPosition = joy.knob.anchoredPosition = Joystick.Rest;

            var jb = UI.Img(touchGroup, "Jump", UI.Circle, new Color(1, 1, 1, 0.22f), new Vector2(1, 0), new Vector2(-190, 190), new Vector2(210, 210), true);
            UI.Icon(jb.transform, "jump", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 96);
            var hb = jb.gameObject.AddComponent<HoldButton>();
            hb.onChange = down => { GameInput.UIJumpHeld = down; if (down) GameInput.UIJumpTap = true; };

            var sb = UI.Img(touchGroup, "Scan", UI.Circle, Gfx.A(UI.Cyan, 0.85f), new Vector2(1, 0), new Vector2(-430, 150), new Vector2(180, 180), true);
            UI.Icon(sb.transform, "scan", UI.Ink, new Vector2(0.5f, 0.5f), new Vector2(0, 12), 84);
            UI.Txt(sb.transform, "Label", Loc.T("scan"), 26, UI.Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(170, 34), UI.Black);
            var sbtn = sb.gameObject.AddComponent<HoldButton>();
            sbtn.onChange = down => { if (down) GameInput.UIScanTap = true; };
            scanBtnGo = sb.gameObject;

            keyHint = UI.Txt(root, "Keys", "", 22, new Color(1, 1, 1, 0.7f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(700, 26), new Vector2(1360, 60));
            UI.Shade(keyHint);

            var f = UI.Fill(root, "Fade", -200, -200, -200, -200);   // still covers the screen when the HUD is inset by the safe area
            fade = f.gameObject.AddComponent<Image>(); fade.color = new Color(0, 0, 0, 0); fade.raycastTarget = false;
            Show(false);
        }

        void Meter(Transform parent, int row, string icon, Color c, out Image fill, out Text val, out Text lbl)
        {
            float y = -40 - row * 60;
            UI.Icon(parent, icon, c, new Vector2(0, 1), new Vector2(44, y), 44);
            var bg = UI.Panel(parent, "Bar", new Color(1, 1, 1, 0.12f), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(80, y), new Vector2(290, 40), 0.75f, false);
            var fr = UI.Panel(bg.transform, "Fill", c, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(290, 40), 0.75f, false);
            fill = fr;
            lbl = UI.TxtOn(UI.Fill(bg.transform, "Label", 14, 0, 10, 0), "", 23, Color.white, TextAnchor.MiddleLeft, UI.Black);
            UI.Shade(lbl, 0.6f, 2f);
            val = UI.Txt(parent, "Value", "100%", 28, Color.white, TextAnchor.MiddleRight, new Vector2(0, 1), new Vector2(420, y), new Vector2(90, 40), UI.Black);
        }

        public void Show(bool on) { root.gameObject.SetActive(on); }

        public void Bind(WorldScene w)
        {
            world = w;
            foreach (var m in markers) if (m != null) Object.Destroy(m.gameObject);
            markers.Clear();
            foreach (var p in w.pois)
            {
                if (p.def.auto) { markers.Add(null); continue; }
                var img = UI.Icon(compass, "dot", w.def.accent, new Vector2(0.5f, 0.5f), Vector2.zero, 26);
                markers.Add(img);
            }
            queue.Clear(); bubble.gameObject.SetActive(false); bubbleUntil = 0;
            banner.gameObject.SetActive(false);
            flare.gameObject.SetActive(false); saidFlare = false;
            for (int i = 0; i < dots.Count; i++) dots[i].gameObject.SetActive(i < w.pois.Count);
            for (int i = 0; i < shown.Length; i++) shown[i] = -1;
            shownFound = -1; shownDist = -1; shownNear = null; shownScan = null; shownMode = -1;
            tut = Save.TutorialSeen ? 4 : 0; tutMove = 0f; saidReturn = false;
            Relabel();
        }

        public void Relabel()
        {
            o2Lbl.text = Loc.T("o2"); powLbl.text = Loc.T("power"); radLbl.text = Loc.T("rad");
            foundLbl.text = Loc.T("found");
            keyHint.text = Loc.T("keys") + (world != null && world.def.glide ? "\n" + Loc.T("keys_titan") : "");
            var t = scanBtnGo.GetComponentInChildren<Text>(); if (t != null) t.text = Loc.T("scan");
            UI.SetLabel(finishBtn, Loc.T("end_mission") + (GameInput.TouchMode ? "" : Loc.T("key_e")));
        }

        public void Say(string text, bool urgent = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (queue.Contains(text) || (bubble.gameObject.activeSelf && bubbleText.text == text)) return;
            if (queue.Count >= 6) queue.RemoveAt(queue.Count - 1);
            // urgent lines jump the queue and cut the current one short; the rest still get said
            if (urgent) { queue.Insert(0, text); bubbleUntil = 0; }
            else queue.Add(text);
        }

        public void SetBanner(string text, Color c)
        {
            bool on = !string.IsNullOrEmpty(text);
            banner.gameObject.SetActive(on);
            if (on) { bannerText.text = text; bannerImg.color = c; }
        }

        public void Tick(Mission m, Astronaut a, CameraRig rig)
        {
            float dt = Time.unscaledDeltaTime;
            // keep meters and buttons out from under a phone's notch and rounded corners
            if (Screen.safeArea != safe)
            {
                safe = Screen.safeArea; float sc = Mathf.Max(0.01f, UI.Canvas.scaleFactor);
                root.offsetMin = safe.min / sc; root.offsetMax = (safe.max - new Vector2(Screen.width, Screen.height)) / sc;
            }
            Bar(0, o2Fill, o2Val, m.o2, m.o2 < 25f ? UI.Red : UI.Cyan, m.o2 < 25f);
            Bar(1, powFill, powVal, m.power, m.power < 20f ? UI.Orange : UI.Yellow, m.power < 20f);
            Color rc = m.dose < 50f ? UI.Green : m.dose < 80f ? UI.Orange : UI.Red;
            Bar(2, radFill, radVal, m.dose, rc, m.dose >= 80f);

            // compass
            float yaw = rig.yaw;
            Vector2 ap = new Vector2(a.transform.position.x, a.transform.position.z);
            // not enough oxygen left to walk back: the compass points home.
            // ponytail: straight-line distance at 2.5 m/s with a 1.5x margin; hills and detours aren't counted
            bool returnMode = !m.inBase && m.o2Back > 0.01f && m.o2 / m.o2Back < ap.magnitude / 2.5f * 1.5f + 10f;
            if (returnMode && !saidReturn) { saidReturn = true; Say(Loc.T("bip_return"), true); Sfx.Warn(); }
            if (m.inBase) saidReturn = false;
            // solar storm coming or on: the compass points to the nearest shelter instead
            bool shelterMode = !returnMode && world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1 && !m.sheltered;
            bool homeMode = returnMode || shelterMode;
            Vector3 home = shelterMode ? world.NearestShelter(a.transform.position) : Vector3.zero;
            Poi near = world.NearestUnfound(a.transform.position);
            for (int i = 0; i < world.pois.Count; i++)
            {
                var img = markers[i]; if (img == null) continue;
                var p = world.pois[i];
                if (p.found) { img.gameObject.SetActive(false); continue; }
                img.gameObject.SetActive(true);
                PlaceMarker(img, a.transform.position, p.pos, yaw);
                img.color = p == near ? Color.white : world.def.accent;
                img.transform.localScale = Vector3.one * (p == near ? 1.35f : 1f);
                if (homeMode) { var c = img.color; c.a *= 0.3f; img.color = c; }
            }
            baseMarker.color = returnMode ? UI.Red : shelterMode ? UI.Orange : Color.white;
            baseMarker.transform.localScale = Vector3.one * (homeMode ? 1.5f : 1f);
            PlaceMarker(baseMarker, a.transform.position, home, yaw);
            int found = world.FoundCount();
            int dist = homeMode ? Mathf.RoundToInt(Vector2.Distance(new Vector2(home.x, home.z), ap)) : near != null ? Mathf.RoundToInt(Vector2.Distance(new Vector2(near.pos.x, near.pos.z), ap)) : Mathf.RoundToInt(ap.magnitude);
            int mode = returnMode ? 2 : shelterMode ? 1 : 0;
            if (near != shownNear || dist != shownDist || found != shownFound || mode != shownMode)
            {
                shownNear = near; shownDist = dist; shownMode = mode;
                nearText.color = returnMode ? UI.Red : Color.white;
                if (returnMode) nearText.text = Loc.T("return_base") + "  ·  " + dist + " m";
                else if (shelterMode) nearText.text = Loc.T("shelter") + "  ·  " + dist + " m";
                else if (near != null) nearText.text = near.def.label + "  ·  " + dist + " m";
                else nearText.text = found >= world.pois.Count ? Loc.T("base") + "  ·  " + dist + " m" : "";
            }
            if (found != shownFound)
            {
                shownFound = found;
                foundText.text = found + "/" + world.pois.Count;
                for (int i = 0; i < dots.Count; i++) dots[i].color = i < found ? UI.Green : new Color(1, 1, 1, 0.18f);
            }

            // scanning UI
            bool touch = GameInput.TouchMode;
            touchGroup.gameObject.SetActive(touch && (!m.locked || m.scanning));   // stick stays usable to cancel a scan
            keyHint.gameObject.SetActive(!touch);
            bool canScan = m.candidate != null && !m.scanning;
            scanBtnGo.SetActive(canScan && touch);
            scanPrompt.gameObject.SetActive(canScan && !touch);
            if (canScan && (m.candidate != shownScan || GameInput.UsingPad != shownPad))
            {
                shownScan = m.candidate; shownPad = GameInput.UsingPad;
                scanPromptText.text = Loc.F("scan_prompt", shownPad ? "X" : "E", m.candidate.def.label);
            }
            if (!canScan) shownScan = null;
            scanRing.gameObject.SetActive(m.scanning);
            scanRing.fillAmount = m.scanProgress;

            vestBtn.gameObject.SetActive(m.atVest && !m.locked);
            if (m.atVest) UI.SetLabel(vestBtn, (a.vest ? Loc.T("vest_on") : Loc.T("vest_off")) + (touch ? "" : Loc.T("key_e")));
            vestImg.color = a.vest ? VestOnCol : VestOffCol;
            finishBtn.gameObject.SetActive(m.inBase && found > 0 && !m.locked);

            // real flare line: up for as long as the solar storm warning or the storm itself
            bool flareOn = world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1;
            if (flareOn && (flareDirty || !flare.gameObject.activeSelf))
            {
                flareDirty = false;
                flareText.text = Loc.F(SpaceWeather.IsFlare ? "flare_real" : "cme_real", SpaceWeather.Label,
                    SpaceWeather.PeakUtc.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
                flareTag.text = Loc.T(SpaceWeather.IsLive ? "tag_live" : "tag_saved");
                flareTagImg.color = SpaceWeather.IsLive ? UI.Green : UI.Muted;
            }
            if (flare.gameObject.activeSelf != flareOn) flare.gameObject.SetActive(flareOn);
            if (flareOn && !saidFlare) { saidFlare = true; Say(Loc.T(SpaceWeather.IsFlare ? "flare_classes" : "cme_what")); }

            if (tut < 4) Tutorial(m, a, found);

            // bubble
            if (Time.unscaledTime > bubbleUntil)
            {
                if (queue.Count > 0)
                {
                    string s = queue[0]; queue.RemoveAt(0);
                    bubbleText.text = s;
                    bubble.gameObject.SetActive(true);
                    bubbleUntil = Time.unscaledTime + 3.5f + s.Length / 15f;   // slow young readers; tap the bubble to skip
                    var h = Mathf.Max(120f, bubbleText.preferredHeight + 34f);
                    bubble.sizeDelta = new Vector2(980, h);
                    Sfx.Beep();
                }
                else bubble.gameObject.SetActive(false);
            }
        }

        string TutText(int i) { return Loc.T(TutKeys[i] + (GameInput.TouchMode && i < 3 ? "_touch" : "")); }

        // Each step stays at the front of Bip's queue until the player has done it.
        void Tutorial(Mission m, Astronaut a, int found)
        {
            if (m.locked && !m.scanning) return;   // paused, card or menu open
            if (a.speed01 > 0.2f) tutMove += Time.deltaTime;
            bool done = tut == 0 ? tutMove > 1f : tut == 1 ? GameInput.JumpDown : tut == 2 ? m.scanning : m.inBase && found > 0;
            if (done)
            {
                foreach (var k in new[] { Loc.T(TutKeys[tut]), TutText(tut) })
                {
                    queue.Remove(k);
                    if (bubbleText.text == k) bubbleUntil = 0f;
                }
                tut++;
                Debug.Log("[AstroScout] tutorial step " + tut);
                if (tut == 4) { Save.TutorialSeen = true; Say(Loc.T("tut_done")); return; }
            }
            string s = TutText(tut);
            if (!queue.Contains(s) && !(bubble.gameObject.activeSelf && bubbleText.text == s)) queue.Insert(0, s);
        }

        void PlaceMarker(Image img, Vector3 from, Vector3 to, float camYaw)
        {
            var r = img.rectTransform;
            Vector3 d = to - from; d.y = 0;
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(camYaw, ang);
            float x = Mathf.Clamp(delta / 100f, -1f, 1f) * 330f;
            r.anchoredPosition = new Vector2(x, 0);
            var c = img.color; c.a = Mathf.Abs(delta) > 100f ? 0.45f : 1f; img.color = c;
        }

        void Bar(int i, Image fill, Text val, float v, Color c, bool low)
        {
            float k = Mathf.Clamp01(v / 100f);
            var r = (RectTransform)fill.transform;
            r.sizeDelta = new Vector2(Mathf.Max(28f, 290f * k), 40f);
            // low: the bar and its number flash so it's noticed without reading
            float flash = low ? Mathf.PingPong(Time.unscaledTime * 3f, 1f) : 0f;
            fill.color = Color.Lerp(c, Color.white, flash * 0.7f); fill.enabled = k > 0.005f;
            val.color = low ? Color.Lerp(Color.white, c, 1f - flash) : Color.white;
            int n = Mathf.RoundToInt(v);
            if (n != shown[i]) { shown[i] = n; val.text = n + "%"; }
        }
    }
}
