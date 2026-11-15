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
        Image scanRing; Button vestBtn, finishBtn, toolBtn;
        // key hints (desktop)
        RectTransform keys; CanvasGroup keysGroup; string keysShown;
        // alert slot: storm banner with the real-flare strip under it
        RectTransform banner; Text bannerText; Image bannerImg;
        RectTransform flare; Text flareText, flareTag; Image flareTagImg; bool flareDirty = true, saidFlare; int fcShown = int.MinValue;
        public Image fade;
        // score pill, discovery pop, points floaters, bonus goals
        Text scoreText; Image scoreImg; float scoreShown; int scoreInt = -1; float scoreBump;
        RectTransform pop; Text popText; Image comboImg; Text comboText; float popT = 99f;
        readonly List<Text> floaters = new List<Text>(); readonly List<float> floatT = new List<float>(); int floatNext;
        RectTransform goalsCard; readonly Image[] goalIcons = new Image[3]; readonly Text[] goalTexts = new Text[3];
        Image scanZone; Text scanNow;
        float pingT, pingPulse;
        // shelter: side panel while inside, tags over the base and the cave outside
        RectTransform shelter; Image shHead; Text shTitle, shFact; readonly Text[] shRows = new Text[4]; float shelterK; string shKey;
        Image baseTag, caveTag, hwTag; Text baseTagT, caveTagT, hwTagT;
        readonly HashSet<string> hwSaid = new HashSet<string>();
        Rect safe;
        WorldScene world;
        // last values shown, so text is only rebuilt when it changes (no per-frame garbage)
        readonly int[] shown = { -1, -1, -1 }; int shownFound = -1, shownDist = -1; Poi shownNear, shownScan; bool shownPad; int shownMode = -1;
        // first-time tutorial: 0 move, 1 jump, 2 scan, 3 back to base, 4 done
        int tut = 4; float tutMove; bool saidReturn;
        static readonly string[] TutKeys = { "tut_move", "tut_jump", "tut_scan", "tut_base" };

        const float M = Theme.Margin;
        const float CompassW = 680f, CompassH = 60f, AlertW = 820f, BubbleMaxW = 900f;

        public void Build(System.Action onPause, System.Action onVest, System.Action onFinish, System.Action onTool)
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

            // ---- score pill under the Found card, bonus goals under it
            scoreImg = UI.Surface(root, "Score", PanelStyle.Card, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-M, -M - 96 - 12), new Vector2(236, 60), null, 30f);
            UI.Icon(scoreImg.transform, "star", Theme.Primary, new Vector2(0, 0.5f), new Vector2(34, 0), 34);
            scoreText = UI.Txt(scoreImg.transform, "Value", "0", 34, Theme.Primary, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-84, 0), new Vector2(150, 50), UI.Black);
            var gc = UI.Surface(root, "Goals", PanelStyle.Card, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-M, -M - 96 - 12 - 60 - 12), new Vector2(400, 168), null, Theme.RadiusSm);
            goalsCard = (RectTransform)gc.transform;
            UI.Txt(goalsCard, "Title", Loc.T("goals").ToUpperInvariant(), 18, Theme.TextDim, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(200, -20), new Vector2(360, 26), UI.Black);
            for (int i = 0; i < 3; i++)
            {
                float y = -56 - i * 40;
                goalIcons[i] = UI.Icon(goalsCard, "dot", Theme.TextOff, new Vector2(0, 1), new Vector2(34, y), 26);
                goalTexts[i] = UI.Txt(goalsCard, "Goal", "", 21, Theme.TextDim, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(56 + 166, y), new Vector2(332, 36), UI.Bold);
                goalTexts[i].resizeTextForBestFit = true; goalTexts[i].resizeTextMinSize = 15; goalTexts[i].resizeTextMaxSize = 21;
                goalTexts[i].gameObject.AddComponent<PopIn>().from = 1.25f;
            }

            // ---- discovery pop (centre) and the points floaters (under the score pill)
            pop = UI.Box(root, "Discovery pop", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1000, 220));
            popText = UI.Txt(pop, "Text", "", 92, Theme.Primary, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1000, 120), UI.Black);
            UI.Chunk(popText, 7f, 0f, 9f);
            comboImg = UI.Pill(pop, "Combo", "", Theme.Danger, Theme.Ink, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -62), 58, 0, out comboText, 32);
            pop.gameObject.AddComponent<PopIn>().from = 0.2f;
            pop.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                var ft = UI.Txt(root, "Points", "", 30, Theme.Primary, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(-M - 300, -200), new Vector2(600, 44), UI.Black);
                ft.horizontalOverflow = HorizontalWrapMode.Overflow;
                ft.rectTransform.pivot = new Vector2(1f, 0.5f);   // grows to the left when it pops, never off screen
                UI.Shade(ft, 0.6f, 3f);
                ft.gameObject.SetActive(false);
                floaters.Add(ft); floatT.Add(99f);
            }

            // ---- shelter panel (left, under the meters) and the tags over the base / cave
            var sh = UI.Surface(root, "Shelter", PanelStyle.Card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(M, -238), new Vector2(520, 360), null, Theme.RadiusSm);
            shelter = (RectTransform)sh.transform;
            shHead = UI.Pill(shelter, "Head", "", Theme.Good, Theme.Ink, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(20, -36), 46, 0, out shTitle, 24);
            for (int i = 0; i < shRows.Length; i++)
            {
                shRows[i] = UI.Txt(shelter, "Row", "", 25, Theme.Text, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(260, -88 - i * 38), new Vector2(480, 36), UI.Bold);
                shRows[i].resizeTextForBestFit = true; shRows[i].resizeTextMinSize = 16; shRows[i].resizeTextMaxSize = 25;
            }
            var fb = UI.Surface(shelter, "Fact", PanelStyle.Paper, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 16), new Vector2(488, 108), null, Theme.RadiusSm);
            shFact = UI.TxtOn(UI.Fill(fb.transform, "T", 16, 8, 16, 8), "", 20, Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            shFact.resizeTextForBestFit = true; shFact.resizeTextMinSize = 14; shFact.resizeTextMaxSize = 20;
            shelter.gameObject.SetActive(false);
            baseTag = UI.Pill(root, "Base tag", "", Theme.Panel, Theme.Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, 42, 0, out baseTagT, 20);
            caveTag = UI.Pill(root, "Cave tag", "", Theme.Panel, Theme.Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, 42, 0, out caveTagT, 20);
            hwTag = UI.Pill(root, "Hardware tag", "", Theme.Panel, Theme.Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, 42, 0, out hwTagT, 20);
            baseTag.gameObject.SetActive(false); caveTag.gameObject.SetActive(false); hwTag.gameObject.SetActive(false);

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
            // timing scan: press again while the ring is inside the green zone
            scanZone = UI.Img(scanRing.transform, "Zone", UI.RingSprite, Gfx.A(Theme.Good, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 210));
            scanZone.type = Image.Type.Filled; scanZone.fillMethod = Image.FillMethod.Radial360; scanZone.fillOrigin = 2;
            scanZone.fillAmount = Mission.PerfectB - Mission.PerfectA;
            scanZone.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mission.PerfectA * 360f);
            scanZone.transform.SetAsFirstSibling();
            scanNow = UI.Txt(scanRing.transform, "Now", Loc.T("perfect_now"), 40, Theme.Good, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 60), UI.Black);
            UI.Shade(scanNow, 0.6f, 3f);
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
            // suit mod / ice extraction (Scan-to-Survive): same slot as the vest button, which only shows inside the base
            toolBtn = UI.Btn(root, "Tool", "", BtnStyle.Secondary, new Vector2(0.5f, 0), new Vector2(-330, 316), new Vector2(380, 72), onTool, "shield", 26);   // up all mission: kept small so the centre stays clear
            vestBtn.gameObject.SetActive(false); finishBtn.gameObject.SetActive(false); toolBtn.gameObject.SetActive(false);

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
            scoreShown = 0f; scoreInt = -1; popT = 99f; pop.gameObject.SetActive(false);
            for (int i = 0; i < floaters.Count; i++) { floaters[i].gameObject.SetActive(false); floatT[i] = 99f; }
            for (int i = 0; i < 3; i++)
            {
                bool has = w.def.goals != null && i < w.def.goals.Length;
                goalIcons[i].gameObject.SetActive(has); goalTexts[i].gameObject.SetActive(has);
                if (!has) continue;
                goalTexts[i].text = Loc.T("goal_" + w.def.goals[i]); goalTexts[i].color = Theme.TextDim;
                goalIcons[i].sprite = Icons.Get("dot"); goalIcons[i].color = Theme.TextOff;
            }
            goalsCard.gameObject.SetActive(w.def.goals != null);
            shelterK = 0f; shKey = null; shelter.gameObject.SetActive(false);
            caveTagT.text = Loc.T("shelter_cave"); UI.FitPill(caveTag, caveTagT);
            hwSaid.Clear(); hwTag.gameObject.SetActive(false);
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

        // "DISCOVERY 3/6" in the middle of the screen, with the combo chip when finds come quickly
        public void FoundPop(int found, int total, int combo)
        {
            popText.text = Loc.F("discovery_pop", found, total);
            comboImg.gameObject.SetActive(combo > 1);
            if (combo > 1) { comboText.text = Loc.F("combo_chip", combo); UI.FitPill(comboImg, comboText); }
            pop.gameObject.SetActive(false); pop.gameObject.SetActive(true);   // restarts PopIn
            popT = 0f;
            for (int i = 0; i < dots.Count; i++) if (i < found) dots[i].transform.localScale = Vector3.one * 1.6f;
        }

        // "+150  Perfect scan" rising under the score pill
        public void Points(int pts, string label)
        {
            int i = floatNext; floatNext = (floatNext + 1) % floaters.Count;
            floaters[i].text = "+" + pts + "  " + label;
            floaters[i].gameObject.SetActive(true); floatT[i] = 0f;
            scoreBump = 1f;
        }

        public void GoalTick(int i)
        {
            if (i < 0 || i >= 3) return;
            goalIcons[i].sprite = Icons.Get("check"); goalIcons[i].color = Theme.Good;
            goalTexts[i].color = Theme.Good;
            goalTexts[i].gameObject.SetActive(false); goalTexts[i].gameObject.SetActive(true);   // pop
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
            bool shelterMode = !returnMode && world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1 && m.hazardPhase <= 2 && !m.sheltered;
            bool homeMode = returnMode || shelterMode;
            Vector3 home = shelterMode ? m.NearestShelter(a.transform.position) : Vector3.zero;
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

            Juice(m, dt);
            Shelter(m, a);

            // hot/cold radar: pings faster as you get close to the next site
            pingPulse = Mathf.MoveTowards(pingPulse, 0f, dt * 4f);
            if (!homeMode && near != null && dist < 60 && m.candidate == null && !m.locked && !m.over)
            {
                pingT -= dt;
                if (pingT <= 0f) { pingT = Mathf.Lerp(0.3f, 1.6f, dist / 60f); pingPulse = 1f; Sfx.Ping(Mathf.Lerp(0.45f, 0.15f, dist / 60f)); }
            }
            else pingT = 0.4f;
            int ni = world.pois.IndexOf(near);
            if (ni >= 0 && markers[ni] != null && !homeMode) markers[ni].transform.localScale = Vector3.one * (1.35f + pingPulse * 0.6f);

            // scanning UI
            bool touch = GameInput.TouchMode;
            touchGroup.gameObject.SetActive(touch && (!m.locked || m.scanning));   // stick stays usable to cancel a scan
            keys.gameObject.SetActive(!touch);
            // full strength while learning, quieter once the tutorial is done, gone 20 s into a mission so the corner is clean (they come back on every landing)
            keysGroup.alpha = Mathf.MoveTowards(keysGroup.alpha, tut < 4 ? 1f : m.elapsed < 20f ? 0.7f : 0f, dt);
            bool canScan = m.candidate != null && !m.scanning;
            scanBtnGo.SetActive((canScan || m.scanning) && touch);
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
            if (m.scanning)
            {
                bool zone = m.PerfectZone;
                scanNow.gameObject.SetActive(zone);
                scanZone.color = Gfx.A(Theme.Good, zone ? 0.95f : 0.45f);
                scanRing.color = zone ? Theme.Good : Theme.Brand;
            }

            vestBtn.gameObject.SetActive(m.atVest && !m.locked);
            if (m.atVest) UI.SetLabel(vestBtn, (a.vest ? Loc.T("vest_on") : Loc.T("vest_off")) + (touch ? "" : Loc.T("key_e")));
            UI.SetBtnColor(vestBtn, a.vest ? BtnStyle.Good : BtnStyle.Secondary);
            finishBtn.gameObject.SetActive(m.inBase && found > 0 && !m.locked);
            bool atIce = m.IceNow; string tool = m.Tool;
            bool toolShow = !m.inBase && !m.locked && m.candidate == null && (atIce || tool != null);
            toolBtn.gameObject.SetActive(toolShow);
            if (toolShow)
            {
                UI.SetLabel(toolBtn, (atIce ? Loc.T("ice_extract") : Loc.T("mod_" + tool) + ": " + Loc.T(m.toolOn ? "tool_on" : "tool_off")) + (touch ? "" : Loc.T("key_e")));
                UI.SetBtnColor(toolBtn, atIce || m.toolOn ? BtnStyle.Good : BtnStyle.Secondary);
            }

            // real flare line: up for as long as the solar storm warning or the storm itself
            bool flareOn = world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1 && m.hazardPhase <= 2;
            // Forecaster: before the storm the same strip counts down to the child's own forecast
            float fcEta = m.ForecastEta;
            bool fcOn = world.def.hazard == Hazard.SolarStorm && !float.IsNaN(fcEta);
            if (fcOn)
            {
                int s = Mathf.CeilToInt(fcEta);
                if (s != fcShown || !flare.gameObject.activeSelf)
                {
                    fcShown = s; flareDirty = true;   // the real line comes back when the warning starts
                    flareText.text = s > 0 ? Loc.F("fc_strip", Clock(fcEta)) : Loc.T("fc_strip_due");
                    flareTag.text = Loc.T(SpaceWeather.IsTest ? "tag_test" : SpaceWeather.IsLive ? "tag_live" : "tag_saved");
                    flareTagImg.color = SpaceWeather.IsTest ? Theme.Warn : SpaceWeather.IsLive ? Theme.Good : Theme.TextDim;
                    UI.FitPill(flareTagImg, flareTag, 14f);
                }
            }
            else if (flareOn && (flareDirty || !flare.gameObject.activeSelf))
            {
                flareDirty = false;
                // a dev "flare" with a made-up class is labelled as a test, never as NASA data
                flareText.text = Loc.F(SpaceWeather.IsTest ? "flare_test" : SpaceWeather.IsFlare ? "flare_real" : "cme_real", SpaceWeather.Label,
                    SpaceWeather.PeakUtc.ToString(Save.RealStorms ? "d MMM yyyy, HH:mm 'UTC'" : "d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
                flareTag.text = Loc.T(SpaceWeather.IsTest ? "tag_test" : !SpaceWeather.IsLive ? "tag_saved" : SpaceWeather.ArrivingNow ? "tag_now" : "tag_live");
                flareTagImg.color = SpaceWeather.IsTest ? Theme.Warn : SpaceWeather.IsLive ? Theme.Good : Theme.TextDim;
                UI.FitPill(flareTagImg, flareTag, 14f);
            }
            if (flare.gameObject.activeSelf != (flareOn || fcOn)) flare.gameObject.SetActive(flareOn || fcOn);
            // the flare strip tucks under the banner when both are up
            flare.anchoredPosition = new Vector2(0, banner.gameObject.activeSelf ? banner.anchoredPosition.y - banner.sizeDelta.y - 14f : banner.anchoredPosition.y);
            if ((flareOn || fcOn) && !saidFlare) { saidFlare = true; Say(Loc.T(SpaceWeather.IsFlare ? "flare_classes" : "cme_what")); }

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

        void Juice(Mission m, float dt)
        {
            // score counts up toward the real value
            scoreShown = Mathf.MoveTowards(scoreShown, m.score, Mathf.Max(60f, (m.score - scoreShown) * 4f) * dt);
            int si = Mathf.RoundToInt(scoreShown);
            if (si != scoreInt) { scoreInt = si; scoreText.text = si.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }
            scoreBump = Mathf.MoveTowards(scoreBump, 0f, dt * 3f);
            scoreImg.transform.localScale = Vector3.one * (1f + scoreBump * 0.15f);
            // discovery pop: hold, then rise and fade
            if (popT < 99f)
            {
                popT += dt;
                float k = Mathf.Clamp01((popT - 1.0f) / 0.5f);
                pop.anchoredPosition = new Vector2(0, 170 + k * 60f);
                popText.color = Gfx.A(Theme.Primary, 1f - k);
                comboImg.color = Gfx.A(Theme.Danger, 1f - k); comboText.color = Gfx.A(Theme.Ink, 1f - k);
                if (popT > 1.5f) { popT = 99f; pop.gameObject.SetActive(false); }
            }
            for (int i = 0; i < dots.Count; i++) dots[i].transform.localScale = Vector3.one * Mathf.MoveTowards(dots[i].transform.localScale.x, 1f, dt * 2f);
            for (int i = 0; i < floaters.Count; i++)
            {
                if (floatT[i] >= 99f) continue;
                floatT[i] += dt;
                float k = floatT[i] / 1.6f;
                // each floater has its own lane, so two awards at once don't overlap
                floaters[i].rectTransform.anchoredPosition = new Vector2(-M - 8, -M - 96 - 12 - 60 - 12 - 190 - i * 44f - k * 40f);
                floaters[i].color = Gfx.A(Theme.Primary, Mathf.Clamp01(2f - k * 2f));
                floaters[i].transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.3f - floatT[i]) * 1.5f);
                if (k >= 1f) { floatT[i] = 99f; floaters[i].gameObject.SetActive(false); }
            }
        }

        static string Clock(float s) { int t = Mathf.Max(0, Mathf.CeilToInt(s)); return (t / 60) + ":" + (t % 60).ToString("00"); }

        // Shelter panel: what the base / cave is doing for you right now, with one real fact.
        void Shelter(Mission m, Astronaut a)
        {
            bool cave = !m.inBase && m.sheltered;
            bool on = (m.inBase || m.sheltered) && !m.locked;
            shelterK = Mathf.MoveTowards(shelterK, on ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            shelter.gameObject.SetActive(shelterK > 0.001f);
            if (shelterK > 0.001f)
            {
                float e = A2.E(shelterK, Ease.Out);
                shelter.anchoredPosition = new Vector2(Mathf.Lerp(-560f, M, e), -238f);
                bool storm = m.stormActive;
                float eta = m.HazardEta;
                bool safe = m.sheltered;   // on the pad you refill, but only inside blocks radiation
                string key = (cave ? "c" : "b") + (storm ? "s" : "") + (safe ? "!" : "") + Mathf.RoundToInt(m.O2Refill) + "|" + Mathf.RoundToInt(m.PowRefill) + "|" + (eta >= 0f ? Mathf.CeilToInt(eta) : -1) + "|" + Mathf.RoundToInt(m.doseSaved * 10f);
                if (key != shKey)
                {
                    shKey = key;
                    shTitle.text = (cave ? Loc.T("shelter_cave") : Loc.T("shelter_base")) + (safe ? "  ·  " + Loc.T("storm_safe") : "");
                    shHead.color = storm || !safe ? Theme.Warn : Theme.Good;
                    UI.FitPill(shHead, shTitle);
                    if (cave) { shRows[0].text = Loc.T("sh_cave"); }
                    else
                    {
                        shRows[0].text = m.O2Refill > 0f ? Loc.F("sh_o2", Mathf.RoundToInt(m.O2Refill)) : Loc.T("sh_o2_full");
                        shRows[1].text = m.PowRefill > 0f ? Loc.F("sh_pow", Mathf.RoundToInt(m.PowRefill)) : Loc.T("sh_pow_full");
                    }
                    shRows[0].color = cave ? Theme.TextDim : Theme.Brand; shRows[1].color = Theme.Primary;
                    shRows[2].text = Loc.T(safe ? "sh_rad" : "sh_rad_out"); shRows[2].color = safe ? Theme.Good : Theme.Warn;
                    if (storm) { shRows[3].text = Loc.F("sh_saved", Loc.Num(m.doseSaved, 1)); shRows[3].color = Theme.Warn; }
                    else if (eta >= 0f) { shRows[3].text = Loc.F(world.def.hazard == Hazard.DustStorm ? "sh_eta_dust" : "sh_eta", Clock(eta)); shRows[3].color = m.hazardPhase == 1 ? Theme.Warn : Theme.Text; }
                    else if (m.doseSaved > 0.05f) { shRows[3].text = Loc.F("sh_saved", Loc.Num(m.doseSaved, 1)); shRows[3].color = Theme.Text; }
                    else { shRows[3].text = Loc.T("sh_calm"); shRows[3].color = Theme.TextDim; }
                    shFact.text = cave && !string.IsNullOrEmpty(world.def.caveFact) ? world.def.caveFact : world.def.shelterFact;
                    if (cave)   // no power row in the cave: move the rest up one
                    {
                        for (int r = 1; r < shRows.Length - 1; r++) { shRows[r].text = shRows[r + 1].text; shRows[r].color = shRows[r + 1].color; }
                        shRows[shRows.Length - 1].text = "";
                    }
                }
            }

            // tags over the base and the cave: always within 70 m, orange when a storm is coming or on
            bool alarm = world.def.hazard == Hazard.SolarStorm && m.hazardPhase >= 1 && m.hazardPhase <= 2;
            // in a storm the tag sits over the habitat door: that is where safety is
            if (alarm) Tag(baseTag, baseTagT, world.HabDoor + Vector3.up * 3.2f, a, true, m.sheltered, Loc.T("shelter").ToUpperInvariant());
            else Tag(baseTag, baseTagT, world.Ground(world.padCenter.x, world.padCenter.y) + Vector3.up * 3.2f, a, false, m.inBase, Loc.T("shelter_base"));
            Hardware(a);
            if (world.pit != null && Save.HasMod("pin")) Tag(caveTag, caveTagT, world.Ground(world.pit.c.x, world.pit.c.y) + Vector3.up * (world.pit.depth + 2f), a, alarm, cave, null);
            else caveTag.gameObject.SetActive(false);
        }

        // real NASA hardware: name tag on the nearest piece within 25 m, one sourced Bip line the first time you come within 10 m
        void Hardware(Astronaut a)
        {
            Vector3 p = a.transform.position; WorldScene.Landmark best = default(WorldScene.Landmark); float bd = 25f;
            foreach (var l in world.landmarks)
            {
                float d = Vector2.Distance(new Vector2(l.pos.x, l.pos.z), new Vector2(p.x, p.z));
                if (d < bd) { bd = d; best = l; }
                if (d < 10f && hwSaid.Add(l.key)) Say(Loc.T(l.key + "_fact"));
            }
            if (best.key == null || world.Indoors(p)) { hwTag.gameObject.SetActive(false); return; }
            Tag(hwTag, hwTagT, best.pos, a, false, bd < 4f, Loc.T(best.key));
        }

        void Tag(Image tag, Text t, Vector3 wpos, Astronaut a, bool alarm, bool inside, string text)
        {
            var cam = Camera.main;
            float d = Vector3.Distance(wpos, a.transform.position);
            Vector3 sp = cam != null ? cam.WorldToScreenPoint(wpos) : Vector3.back;
            bool show = !inside && sp.z > 0f && d < 70f && d > 6f;
            tag.gameObject.SetActive(show);
            if (!show) return;
            if (text != null && t.text != text) { t.text = text; UI.FitPill(tag, t); }
            Vector2 lp;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out lp);
            tag.rectTransform.anchoredPosition = lp;
            float pulse = alarm ? 1f + Mathf.PingPong(Time.unscaledTime * 2f, 1f) * 0.15f : 1f;
            tag.transform.localScale = Vector3.one * pulse * Mathf.Lerp(1f, 0.75f, d / 70f);
            tag.color = alarm ? Theme.Warn : Theme.Panel;
            t.color = alarm ? Theme.Ink : Theme.Text;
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
