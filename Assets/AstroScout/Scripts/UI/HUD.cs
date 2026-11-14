using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // In-world interface: meters, compass, Bip's speech bubble and touch controls.
    public class HUD
    {
        public RectTransform root;
        // vitals
        Image o2Fill, powFill, radFill, o2Chip, powChip, radChip; Text o2Val, powVal, radVal;
        // compass + distance pill
        RectTransform compass; readonly List<Image> markers = new List<Image>(); Image baseMarker; Text nearText; Image nearPill;
        // discoveries
        Text foundText; readonly List<Image> dots = new List<Image>();
        // Bip
        RectTransform bubble; Text bubbleText; float bubbleUntil; bool bubbleTouch; readonly List<string> queue = new List<string>();
        public RectTransform touchGroup; GameObject scanBtnGo; RectTransform scanPrompt; Text scanPromptText, scanKey; Image scanKeyImg;
        Image scanRing; Button vestBtn, finishBtn;
        // key hints (desktop)
        RectTransform keys; CanvasGroup keysGroup; string keysShown;
        // alert slot: storm banner with the real-flare strip under it
        RectTransform banner; Text bannerText; Image bannerImg;
        RectTransform flare; Text flareText, flareTag; Image flareTagImg; bool flareDirty = true, saidFlare;
        public Image fade;
        Rect safe;
        WorldScene world;
        // last values shown, so text is only rebuilt when it changes (no per-frame garbage)
        readonly int[] shown = { -1, -1, -1 }; int shownFound = -1, shownDist = -1; Poi shownNear, shownScan; bool shownPad; int shownMode = -1;
        // first-time tutorial: 0 move, 1 jump, 2 scan, 3 back to base, 4 done
        int tut = 4; float tutMove; bool saidReturn;
        static readonly string[] TutKeys = { "tut_move", "tut_jump", "tut_scan", "tut_base" };

        const float M = Theme.Margin;
        const float CompassW = 680f, CompassH = 60f, AlertW = 820f, BubbleMaxW = 900f;

        public void Build(System.Action onPause, System.Action onVest, System.Action onFinish)
        {
            root = UI.Fill(UI.Root, "HUD");

            // camera drag area (behind everything else)
            var pad = UI.Fill(root, "Camera pad");
            var padImg = pad.gameObject.AddComponent<Image>(); padImg.color = Color.clear; padImg.raycastTarget = true;
            pad.gameObject.AddComponent<CamPad>();

            // ---- top-left: vitals (icon chip + chunky track, the number inside the track)
            Meter(0, "o2", Theme.Brand, out o2Chip, out o2Fill, out o2Val);
            Meter(1, "power", Theme.Primary, out powChip, out powFill, out powVal);
            Meter(2, "rad", Theme.Good, out radChip, out radFill, out radVal);

            // ---- top-centre: compass strip, the distance pill hangs under it
            var cp = UI.Surface(root, "Compass", PanelStyle.Card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -M), new Vector2(CompassW, CompassH), null, CompassH * 0.5f);
            compass = (RectTransform)cp.transform;
            var mask = UI.Fill(compass, "Mask", 6, 0, 6, 0); mask.gameObject.AddComponent<RectMask2D>();
            UI.Img(compass, "Tick", UI.WhiteSprite, Gfx.A(Theme.Text, 0.7f), new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(4, 14));
            compass = mask;
            baseMarker = UI.Icon(compass, "home", Theme.Text, new Vector2(0.5f, 0.5f), Vector2.zero, 38);
            UI.Shade(baseMarker, 0.5f, 2f);
            nearPill = UI.Pill(root, "Nearest", "", Theme.Panel, Theme.Text, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -M - CompassH - 12), 46, 0, out nearText, 24);

            // ---- top-right: discoveries card and the pause button beside it
            var fp = UI.Surface(root, "Found", PanelStyle.Card, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-M, -M), new Vector2(236, 96));
            UI.Icon(fp.transform, "star", Theme.Primary, new Vector2(0, 1), new Vector2(42, -34), 44);
            foundText = UI.Txt(fp.transform, "Count", "0/6", Theme.Size(TextStyle.Number), Theme.Text, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-84, -34), new Vector2(140, 50), UI.Black);
            for (int i = 0; i < Data.MaxDisc; i++)
            {
                var d = UI.Img(fp.transform, "Pip", UI.Circle, Theme.PanelLo, new Vector2(0, 0), new Vector2(30 + i * 35, 22), new Vector2(22, 22));
                UI.Chunk(d, 2f, 0f, 0f);
                dots.Add(d);
            }
            UI.Btn(root, "Pause", null, BtnStyle.Secondary, new Vector2(1, 1), new Vector2(-M - 236 - Theme.S2 - 46, -M - 46), new Vector2(92, 92), onPause, "pause");

            // ---- alert slot under the compass: storm banner, then the real NASA flare strip
            bannerImg = UI.Surface(root, "Banner", PanelStyle.Card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(AlertW, 68), Theme.Danger);
            banner = (RectTransform)bannerImg.transform;
            bannerText = UI.TxtOn(UI.Fill(banner, "Text", 20, 0, 20, 0), "", 34, Theme.Ink, TextAnchor.MiddleCenter, UI.Black);
            bannerText.resizeTextForBestFit = true; bannerText.resizeTextMinSize = 22; bannerText.resizeTextMaxSize = 34;
            banner.gameObject.SetActive(false);

            var fl = UI.Surface(root, "Flare", PanelStyle.Card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(AlertW, 56));
            flare = (RectTransform)fl.transform;
            flareText = UI.TxtOn(UI.Fill(flare, "Text", 22, 0, 250, 0), "", 24, Theme.Text, TextAnchor.MiddleLeft, UI.Bold);
            flareText.verticalOverflow = VerticalWrapMode.Truncate;   // one line: best fit shrinks the long CME text
            flareText.resizeTextForBestFit = true; flareText.resizeTextMinSize = 16; flareText.resizeTextMaxSize = 24;
            flareTagImg = UI.Pill(flare, "Tag", "", Theme.Good, Theme.Ink, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), 36, 220, out flareTag, 19);
            flare.gameObject.SetActive(false);
            SpaceWeather.OnUpdated += () => flareDirty = true;   // the live fetch can land mid-storm

            // ---- centre: only the scan ring
            scanRing = UI.Img(root, "Scan ring", UI.RingSprite, Theme.Brand, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(170, 170));
            scanRing.type = Image.Type.Filled; scanRing.fillMethod = Image.FillMethod.Radial360; scanRing.fillOrigin = 2; scanRing.fillAmount = 0f;
            UI.Chunk(scanRing, Theme.OutlineSm, 0f, 0f);
            scanRing.gameObject.SetActive(false);

            // ---- bottom-centre: Bip's dialogue (a paper card, Bip's face sits on its left edge)
            var bp = UI.Surface(root, "Bip bubble", PanelStyle.Paper, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, M), new Vector2(BubbleMaxW, 112), null, Theme.Radius, true);
            bubble = (RectTransform)bp.transform;
            var face = UI.Img(bubble, "Bip", UI.Circle, Theme.Panel, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(92, 92));
            UI.Chunk(face, Theme.Outline, 0f, 4f);
            UI.Img(face.transform, "Eye", UI.Round, Theme.Brand, new Vector2(0.5f, 0.5f), new Vector2(-15, 4), new Vector2(15, 24));
            UI.Img(face.transform, "Eye", UI.Round, Theme.Brand, new Vector2(0.5f, 0.5f), new Vector2(15, 4), new Vector2(15, 24));
            var bt = UI.Fill(bubble, "Text", 88, 14, 28, 14);
            bubbleText = UI.TxtOn(bt, "", Theme.Size(TextStyle.Body), Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            bubbleText.lineSpacing = 1.08f;
            bubble.gameObject.AddComponent<Button>().onClick.AddListener(() => bubbleUntil = 0f);   // tap to skip
            bubble.gameObject.SetActive(false);

            // desktop scan prompt: key cap + what you'd scan, above Bip
            var sp = UI.Surface(root, "Scan prompt", PanelStyle.Card, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 230), new Vector2(520, 72));
            scanPrompt = (RectTransform)sp.transform;
            scanKeyImg = UI.Pill(scanPrompt, "Key", "E", Theme.Paper, Theme.Ink, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), 48, 56, out scanKey, 26);
            scanPromptText = UI.TxtOn(UI.Fill(scanPrompt, "Text", 86, 0, 20, 0), "", 30, Theme.Text, TextAnchor.MiddleLeft, UI.Black);
            scanPrompt.gameObject.SetActive(false);

            // base buttons (only near the vest rack / inside the base)
            vestBtn = UI.Btn(root, "Vest", "", BtnStyle.Secondary, new Vector2(0.5f, 0), new Vector2(-270, 330), new Vector2(500, 92), onVest, "shield", 30);
            finishBtn = UI.Btn(root, "Finish", "", BtnStyle.Good, new Vector2(0.5f, 0), new Vector2(270, 330), new Vector2(500, 92), onFinish, "check", 30);
            vestBtn.gameObject.SetActive(false); finishBtn.gameObject.SetActive(false);

            // ---- touch controls: bottom-left stick, bottom-right jump + scan
            touchGroup = UI.Fill(root, "Touch");
            var joyArea = UI.Box(touchGroup, "Joystick", new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(760, 620));
            var ja = joyArea.gameObject.AddComponent<Image>(); ja.color = Color.clear; ja.raycastTarget = true;
            var joy = joyArea.gameObject.AddComponent<Joystick>();
            var ringImg = UI.Img(joyArea, "Ring", UI.RingSprite, Gfx.A(Theme.Paper, 0.6f), new Vector2(0, 0), Joystick.Rest, new Vector2(280, 280));
            UI.Chunk(ringImg, Theme.OutlineSm, 0f, 0f);
            var knobImg = UI.Img(joyArea, "Knob", UI.Circle, Theme.Paper, new Vector2(0, 0), Joystick.Rest, new Vector2(116, 116));
            UI.Chunk(knobImg, Theme.Outline, 0f, Theme.Drop);
            joy.ring = (RectTransform)ringImg.transform; joy.knob = (RectTransform)knobImg.transform;
            joy.ring.anchorMin = joy.ring.anchorMax = joy.knob.anchorMin = joy.knob.anchorMax = new Vector2(0, 0);
            joy.ring.pivot = joy.knob.pivot = new Vector2(0.5f, 0.5f);
            joy.ring.anchoredPosition = joy.knob.anchoredPosition = Joystick.Rest;

            var jb = UI.Img(touchGroup, "Jump", UI.Circle, Theme.PanelHi, new Vector2(1, 0), new Vector2(-190, 190), new Vector2(200, 200), true);
            UI.Chunk(jb, Theme.Outline, Theme.Lip, Theme.Drop);
            UI.Icon(jb.transform, "jump", Theme.Text, new Vector2(0.5f, 0.5f), Vector2.zero, 92);
            var hb = jb.gameObject.AddComponent<HoldButton>();
            hb.onChange = down => { GameInput.UIJumpHeld = down; if (down) GameInput.UIJumpTap = true; };

            var sb = UI.Img(touchGroup, "Scan", UI.Circle, Theme.Brand, new Vector2(1, 0), new Vector2(-430, 150), new Vector2(176, 176), true);
            UI.Chunk(sb, Theme.Outline, Theme.Lip, Theme.Drop);
            UI.Icon(sb.transform, "scan", Theme.Ink, new Vector2(0.5f, 0.5f), new Vector2(0, 14), 80);
            UI.Txt(sb.transform, "Label", Loc.T("scan"), 24, Theme.Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(160, 32), UI.Black);
            var sbtn = sb.gameObject.AddComponent<HoldButton>();
            sbtn.onChange = down => { if (down) GameInput.UIScanTap = true; };
            scanBtnGo = sb.gameObject;

            // ---- bottom-left (desktop): key caps, one control per row
            keys = UI.Box(root, "Keys", new Vector2(0, 0), new Vector2(0, 0), new Vector2(M, M), new Vector2(440, 320));
            keysGroup = keys.gameObject.AddComponent<CanvasGroup>(); keysGroup.blocksRaycasts = false;

            var f = UI.Fill(root, "Fade", -200, -200, -200, -200);   // still covers the screen when the HUD is inset by the safe area
            fade = f.gameObject.AddComponent<Image>(); fade.color = new Color(0, 0, 0, 0); fade.raycastTarget = false;
            Show(false);
        }

        void Meter(int row, string icon, Color c, out Image chip, out Image fill, out Text val)
        {
            const float chipS = 54f, trackW = 280f, trackH = 34f;
            float y = -M - chipS * 0.5f - row * (chipS + 12f);
            chip = UI.IconChip(root, icon, c, Theme.Ink, new Vector2(0, 1), new Vector2(M + chipS * 0.5f, y), chipS, out _);
            var tr = UI.Track(root, "Track " + icon, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(M + chipS + 12f, y), new Vector2(trackW, trackH), c, out fill);
            // the number sits right of the track, never on top of a bright fill
            val = UI.Txt(root, "Value " + icon, "100%", 28, Theme.Text, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(M + chipS + 12f + trackW + 14f + 50f, y), new Vector2(100, 40), UI.Black);
            UI.Shade(val, 0.5f, 3f);
        }

        // "WASD — move · Space — jump" -> one row per control: [key cap] action
        void BuildKeys(string s)
        {
            if (s == keysShown) return;
            keysShown = s;
            for (int i = keys.childCount - 1; i >= 0; i--) Object.Destroy(keys.GetChild(i).gameObject);
            var rows = new List<string>();
            foreach (var line in s.Split('\n')) rows.AddRange(line.Split(new[] { " · " }, System.StringSplitOptions.RemoveEmptyEntries));
            for (int i = 0; i < rows.Count; i++)
            {
                var kv = rows[i].Split(new[] { " — " }, 2, System.StringSplitOptions.None);
                float y = (rows.Count - 1 - i) * 42f + 18f;
                Text k;
                var cap = UI.Pill(keys, "Cap", kv[0].Trim(), Theme.Paper, Theme.Ink, new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(4, y), 34, 0, out k, 19);
                if (kv.Length > 1)
                {
                    float x = cap.rectTransform.sizeDelta.x + 14f;
                    var t = UI.Txt(keys, "Action", kv[1].Trim(), 21, Theme.Text, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(x + 200, y), new Vector2(400, 34), UI.Black);
                    UI.Shade(t, 0.5f, 2f);
                }
            }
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
            BuildKeys(Loc.T("keys") + (world != null && world.def.glide ? "\n" + Loc.T("keys_titan") : ""));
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
            Bar(0, o2Chip, o2Fill, o2Val, m.o2, m.o2 < 25f ? Theme.Danger : Theme.Brand, m.o2 < 25f);
            Bar(1, powChip, powFill, powVal, m.power, m.power < 20f ? Theme.Warn : Theme.Primary, m.power < 20f);
            Color rc = m.dose < 50f ? Theme.Good : m.dose < 80f ? Theme.Warn : Theme.Danger;
            Bar(2, radChip, radFill, radVal, m.dose, rc, m.dose >= 80f);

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
            baseMarker.color = returnMode ? Theme.Danger : shelterMode ? Theme.Warn : Theme.Text;
            baseMarker.transform.localScale = Vector3.one * (homeMode ? 1.5f : 1f);
            PlaceMarker(baseMarker, a.transform.position, home, yaw);
            int found = world.FoundCount();
            int dist = homeMode ? Mathf.RoundToInt(Vector2.Distance(new Vector2(home.x, home.z), ap)) : near != null ? Mathf.RoundToInt(Vector2.Distance(new Vector2(near.pos.x, near.pos.z), ap)) : Mathf.RoundToInt(ap.magnitude);
            int mode = returnMode ? 2 : shelterMode ? 1 : 0;
            if (near != shownNear || dist != shownDist || found != shownFound || mode != shownMode)
            {
                shownNear = near; shownDist = dist; shownMode = mode;
                // the pill turns red (go home) or orange (find shelter) so the mode reads without the words
                nearPill.color = returnMode ? Theme.Danger : shelterMode ? Theme.Warn : Theme.Panel;
                nearText.color = homeMode ? Theme.Ink : Theme.Text;
                if (returnMode) nearText.text = Loc.T("return_base") + "  ·  " + dist + " m";
                else if (shelterMode) nearText.text = Loc.T("shelter") + "  ·  " + dist + " m";
                else if (near != null) nearText.text = near.def.label + "  ·  " + dist + " m";
                else nearText.text = found >= world.pois.Count ? Loc.T("base") + "  ·  " + dist + " m" : "";
                nearPill.gameObject.SetActive(nearText.text.Length > 0);
                UI.FitPill(nearPill, nearText);
            }
            if (found != shownFound)
            {
                shownFound = found;
                foundText.text = found + "/" + world.pois.Count;
                for (int i = 0; i < dots.Count; i++) dots[i].color = i < found ? Theme.Primary : Theme.PanelLo;
            }

            // scanning UI
            bool touch = GameInput.TouchMode;
            touchGroup.gameObject.SetActive(touch && (!m.locked || m.scanning));   // stick stays usable to cancel a scan
            keys.gameObject.SetActive(!touch);
            // full strength while learning, quieter once the tutorial is done
            keysGroup.alpha = Mathf.MoveTowards(keysGroup.alpha, tut < 4 ? 1f : 0.7f, dt);
            bool canScan = m.candidate != null && !m.scanning;
            scanBtnGo.SetActive(canScan && touch);
            scanPrompt.gameObject.SetActive(canScan && !touch);
            if (canScan && (m.candidate != shownScan || GameInput.UsingPad != shownPad))
            {
                shownScan = m.candidate; shownPad = GameInput.UsingPad;
                scanKey.text = shownPad ? "X" : "E";
                scanPromptText.text = Loc.T("scan") + ":  " + m.candidate.def.label;
                scanPrompt.sizeDelta = new Vector2(Mathf.Clamp(UI.TextWidth(scanPromptText) + 120f, 360f, 900f), scanPrompt.sizeDelta.y);
            }
            if (!canScan) shownScan = null;
            scanRing.gameObject.SetActive(m.scanning);
            scanRing.fillAmount = m.scanProgress;

            vestBtn.gameObject.SetActive(m.atVest && !m.locked);
            if (m.atVest) UI.SetLabel(vestBtn, (a.vest ? Loc.T("vest_on") : Loc.T("vest_off")) + (touch ? "" : Loc.T("key_e")));
            UI.SetBtnColor(vestBtn, a.vest ? BtnStyle.Good : BtnStyle.Secondary);
            finishBtn.gameObject.SetActive(m.inBase && found > 0 && !m.locked);

            // real flare line: up for as long as the solar storm warning or the storm itself
            bool flareOn = world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1;
            if (flareOn && (flareDirty || !flare.gameObject.activeSelf))
            {
                flareDirty = false;
                flareText.text = Loc.F(SpaceWeather.IsFlare ? "flare_real" : "cme_real", SpaceWeather.Label,
                    SpaceWeather.PeakUtc.ToString(Save.RealStorms ? "d MMM yyyy, HH:mm 'UTC'" : "d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
                flareTag.text = Loc.T(!SpaceWeather.IsLive ? "tag_saved" : SpaceWeather.ArrivingNow ? "tag_now" : "tag_live");
                flareTagImg.color = SpaceWeather.IsLive ? Theme.Good : Theme.TextDim;
                UI.FitPill(flareTagImg, flareTag, 14f);
            }
            if (flare.gameObject.activeSelf != flareOn) flare.gameObject.SetActive(flareOn);
            // the flare strip tucks under the banner when both are up
            flare.anchoredPosition = new Vector2(0, banner.gameObject.activeSelf ? banner.anchoredPosition.y - banner.sizeDelta.y - 14f : banner.anchoredPosition.y);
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
                    bubbleTouch = !touch; // forces LayoutBubble below
                    Sfx.Beep();
                }
                else bubble.gameObject.SetActive(false);
            }
            if (bubble.gameObject.activeSelf && bubbleTouch != touch) LayoutBubble(touch);
        }

        // Bip sits bottom-centre between the key hints / stick and the touch buttons. If the screen is too
        // narrow for that (4:3 with touch), it lifts above the controls instead.
        void LayoutBubble(bool touch)
        {
            bubbleTouch = touch;
            float side = touch ? 540f : M + 430f;
            float w = Mathf.Min(BubbleMaxW, UI.Size.x - 2f * side);
            float y = M;
            if (w < 640f) { w = Mathf.Min(BubbleMaxW, UI.Size.x - 2f * M); y = touch ? 420f : 360f; }
            bubble.sizeDelta = new Vector2(w, 112f);
            bubble.sizeDelta = new Vector2(w, Mathf.Max(112f, bubbleText.preferredHeight + 32f));
            bubble.anchoredPosition = new Vector2(0, y);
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

        void Bar(int i, Image chip, Image fill, Text val, float v, Color c, bool low)
        {
            UI.SetFill(fill, v / 100f);
            // low: the bar pulses (2 Hz) and its chip turns the warning colour, so it's noticed without reading
            float flash = low ? Mathf.PingPong(Time.unscaledTime * 4f, 1f) : 0f;
            val.color = low ? Color.Lerp(Theme.Text, c, 1f - flash) : Theme.Text;
            fill.color = Color.Lerp(c, Color.white, flash * 0.6f);
            chip.color = low ? c : i == 0 ? Theme.Brand : i == 1 ? Theme.Primary : c;
            chip.transform.localScale = Vector3.one * (1f + flash * 0.12f);
            int n = Mathf.RoundToInt(v);
            if (n != shown[i]) { shown[i] = n; val.text = n + "%"; }
        }
    }
}
