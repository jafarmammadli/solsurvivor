using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // Menus and overlays: title, solar-system map panel, travel, pause, mission report, discovery book.
    // Built to the UI profile (UI_STYLE.md): Theme tokens, Surface / Btn / Label / Pill components only.
    public class Screens
    {
        Game g;
        RectTransform title, mapUi, travelUi, pause, summary, journal, rotate;

        // title
        Text tSub, tSuit, tCredits; Button tPlay, tJournal, tSound, tReal; readonly Image[] suitRings = new Image[6];
        // map
        Text mTitle, mHint, mScale, iName, iBlurb, iWalk, iWhy, iFound; readonly Text[] fLbl = new Text[5], fVal = new Text[5];
        RectTransform info; Image iWalkImg; Button mLaunch, mBack, mJournal, iClose; readonly Image[] iStars = new Image[3]; RectTransform iProgress;
        PlanetInfo selected;
        Text mMisHead; Button[] mMis; Text[] mMisFound; Image[] mMisStars;   // mission list (one row per landable world)
        // travel
        Text trRoute; readonly RectTransform[] chips = new RectTransform[3]; readonly Text[] chipLbl = new Text[3], chipVal = new Text[3]; Button trSkip; Image trBar; Text trCount, trCaption; float trCountAt;
        // pause
        Text pTitle; Button pResume, pMap, pTitleBtn, pSound, pReal;
        // summary
        Text sTitle, sWorld, sMsg, sDose, sRescue, sLesson; Image sMsgImg; Text[] sRows; Image[] sIcons;
        Text sScore, sBestTxt; Image sBest; readonly Image[] sGoalIcons = new Image[3]; readonly Text[] sGoalTxt = new Text[3]; RectTransform sConfetti; Coroutine sAnim;
        readonly Image[] sStars = new Image[3], sMini = new Image[3]; readonly Text[] sStarTxt = new Text[3]; Button sMap, sAgain;
        // submit (student side of the classroom link): name + class code, then the report goes to the clipboard as JSON
        RectTransform submit; InputField subName, subClass; Text subPreview, subStatus; Image subStatusImg; Button subSend; WorldScene sumW; Mission sumM; bool[] sumGot;
        // journal
        Text jTitle; Button jClose; RectTransform jGrid;
        // quiz
        RectTransform quiz; Text qTitle, qText, qFeedback, qWhy; readonly Button[] qOpts = new Button[3]; Button qNext; int qRight;
        readonly System.Collections.Generic.List<QuizQ> quizQs = new System.Collections.Generic.List<QuizQ>();
        readonly System.Collections.Generic.List<int> qOrder = new System.Collections.Generic.List<int>();
        int quizIndex, quizRight; System.Action quizReport;
        Text rotTxt;
        // forecast (Moon): predict when the real CME arrives
        RectTransform forecast; Text fcTitle, fcBody, fcHint, fcTag; Image fcTagImg; readonly Button[] fcOpts = new Button[3]; float[] fcVals; System.Action<float> fcPick;

        static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), C = new Vector2(0.5f, 0.5f), BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0), TR = new Vector2(1, 1);

        public void Build(Game game)
        {
            g = game;
            BuildTitle(); BuildMap(); BuildTravel(); BuildPause(); BuildSummary(); BuildSubmit(); BuildQuiz(); BuildForecast(); BuildJournal(); BuildRotate();
            Relabel();
            HideAll();
        }

        // A modal: full-screen scrim + a Card panel that pops in.
        static RectTransform Modal(RectTransform root, Vector2 size)
        {
            UI.Scrim(root);
            var p = UI.Surface(root, "Panel", PanelStyle.Card, C, C, Vector2.zero, size, null, Theme.Radius, true);
            p.gameObject.AddComponent<PopIn>();
            return p.rectTransform;
        }

        // ================================================================ title
        void BuildTitle()
        {
            title = UI.Fill(UI.Root, "Title");
            const float x = 120f, colW = 520f, cx = x + colW * 0.5f;
            UI.Img(title, "Shade", UI.Soft, Gfx.A(Theme.Ink, 0.8f), new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(1700, 1700));
            // logo: white letters on a cyan extrusion, all wrapped in one thick ink outline
            var t = UI.Txt(title, "Name", Loc.T("game_name"), Theme.Size(TextStyle.Display), Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(x + 600, -180), new Vector2(1200, 170), UI.Black);
            var ext = t.gameObject.AddComponent<Shadow>(); ext.effectColor = Theme.Brand; ext.effectDistance = new Vector2(0, -10); ext.useGraphicAlpha = true;
            UI.Chunk(t, 6f, 0f, 6f);
            tSub = UI.Label(title, "Sub", "", TextStyle.H2, Theme.Brand, TextAnchor.MiddleLeft, TL, new Vector2(x + 4 + 600, -292), new Vector2(1200, 60), true);

            tPlay = UI.Btn(title, "Play", "", BtnStyle.Primary, TL, new Vector2(cx, -430), new Vector2(colW, 124), () => g.GoMap(), "play", 54);
            tJournal = UI.Btn(title, "Journal", "", BtnStyle.Secondary, TL, new Vector2(cx, -572), new Vector2(colW, 96), () => ShowJournal(), "book", 34);
            float sw = (colW - Theme.S2) * 0.5f, rw = colW - Theme.S2 - sw;
            tSound = UI.Btn(title, "Sound", "", BtnStyle.Secondary, TL, new Vector2(x + sw * 0.5f, -692), new Vector2(sw, 88), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
            tReal = UI.Btn(title, "RealSun", "", BtnStyle.Secondary, TL, new Vector2(x + sw + Theme.S2 + rw * 0.5f, -692), new Vector2(rw, 88), () => { Save.RealStorms = !Save.RealStorms; Relabel(); }, "clock", 28);

            tSuit = UI.Label(title, "SuitLbl", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(x + 260, -800), new Vector2(colW, 40), true);
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var pos = new Vector2(x + 36 + i * 89, -864);
                var ring = UI.Img(title, "SuitRing", UI.RingSprite, Theme.Text, TL, pos, new Vector2(88, 88));
                UI.Chunk(ring, Theme.OutlineSm, 0f, 0f);
                suitRings[i] = ring;
                var dot = UI.Img(title, "Suit", UI.Circle, Astronaut.SuitColors[i], TL, pos, new Vector2(62, 62), true);
                UI.Chunk(dot, Theme.Outline, 0f, 4f);
                var b = dot.gameObject.AddComponent<Button>(); b.targetGraphic = dot;
                b.onClick.AddListener(() => { Sfx.Click(); g.SetSuit(idx); RefreshSuit(); });
            }
            tCredits = UI.Label(title, "Credits", "", TextStyle.Small, Gfx.A(Theme.TextDim, 0.85f), TextAnchor.LowerLeft, BL, new Vector2(x - 80 + 720, Theme.Margin + 6), new Vector2(1440, 40), true);
            tCredits.fontSize = 20;
        }

        void RefreshSuit()
        {
            for (int i = 0; i < 6; i++) suitRings[i].gameObject.SetActive(i == Save.Suit);
        }

        // ================================================================ map
        void BuildMap()
        {
            mapUi = UI.Fill(UI.Root, "Map UI");
            const float x = 60f;
            mTitle = UI.Label(mapUi, "Title", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(x + 500, -72), new Vector2(1000, 84), true);
            mHint = UI.Label(mapUi, "Hint", "", TextStyle.Body, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(x + 2 + 500, -134), new Vector2(1000, 44), true);
            mScale = UI.Label(mapUi, "Scale", "", TextStyle.Small, Theme.TextDim, TextAnchor.LowerLeft, BL, new Vector2(x + 500, 34), new Vector2(1000, 40), true);
            // Back steps out one level: selected planet → whole system → title
            mBack = UI.Btn(mapUi, "Back", "", BtnStyle.Secondary, TL, new Vector2(x + 150, -228), new Vector2(300, 92), MapBack, "back", 30);
            mJournal = UI.Btn(mapUi, "Journal", null, BtnStyle.Secondary, TL, new Vector2(x + 300 + Theme.S2 + 46, -228), new Vector2(92, 92), () => ShowJournal(), "book");

            // mission list: every world you can land on, one tap away (no hunting in 3D)
            int nw = Data.Worlds.Length;
            mMis = new Button[nw]; mMisFound = new Text[nw]; mMisStars = new Image[nw * 3];
            mMisHead = UI.Label(mapUi, "Missions", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(x + 230, -318), new Vector2(460, 40), true);
            for (int i = 0; i < nw; i++)
            {
                string id = Data.Worlds[i].id;
                var b = UI.Btn(mapUi, "Mission", "", BtnStyle.Secondary, TL, new Vector2(x + 230, -384 - i * 104), new Vector2(460, 86), () => g.map.Select(id), "rocket", 28);
                UI.AlignLeft(b);
                mMis[i] = b;
                var face = b.transform.Find("Face");
                mMisFound[i] = UI.Txt(face, "Found", "", 24, Theme.TextDim, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-160, 0), new Vector2(90, 40), UI.Black);
                for (int k = 0; k < 3; k++)
                {
                    mMisStars[i * 3 + k] = UI.Icon(face, "star", Theme.Primary, new Vector2(1, 0.5f), new Vector2(-84 + k * 30, 0), 28);
                    UI.Chunk(mMisStars[i * 3 + k], 2f, 0f, 0f);
                }
                var nv = b.navigation; nv.mode = Navigation.Mode.None; b.navigation = nv;   // ←/→ already cycles worlds
            }

            const float pw = 660f, pad = 40f, iw = pw - pad * 2f;
            var ip = UI.Surface(mapUi, "Info", PanelStyle.Card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(pw, 960), null, Theme.Radius, true);
            info = (RectTransform)ip.transform;
            iClose = UI.Btn(info, "Close", null, BtnStyle.Ghost, TR, new Vector2(-pad - 34, -60), new Vector2(76, 76), () => g.map.Deselect(), "close");
            iName = UI.Label(info, "Name", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(pad + (iw - 96) * 0.5f, -72), new Vector2(iw - 96, 80));
            iName.resizeTextForBestFit = true; iName.resizeTextMinSize = 40; iName.resizeTextMaxSize = Theme.Size(TextStyle.H1);
            iBlurb = UI.Label(info, "Blurb", "", TextStyle.Body, Theme.TextDim, TextAnchor.UpperLeft, TL, new Vector2(pw * 0.5f, -184), new Vector2(iw, 130));
            iBlurb.fontSize = 27;
            for (int i = 0; i < 5; i++)
            {
                float y = -300 - i * 56;
                if (i % 2 == 0) UI.Panel(info, "Row", Theme.PanelHi, TL, TL, new Vector2(pad - 12, y + 27), new Vector2(iw + 24, 54), UI.R(Theme.RadiusSm), false);
                fLbl[i] = UI.Label(info, "Lbl", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(pad + 150, y), new Vector2(300, 50));
                fVal[i] = UI.Txt(info, "Val", "", 26, Theme.Text, TextAnchor.MiddleRight, TL, new Vector2(pw - pad - 160, y), new Vector2(320, 50), UI.Black);
            }
            iWalkImg = UI.Pill(info, "Walk", "", Theme.Good, Theme.Ink, TL, TL, new Vector2(pad, -586), 56, iw, out iWalk, 26);
            iWhy = UI.Label(info, "Why", "", TextStyle.Small, Theme.TextDim, TextAnchor.UpperLeft, TL, new Vector2(pw * 0.5f, -760), new Vector2(iw, 200));
            iProgress = UI.Box(info, "Progress", BL, BL, new Vector2(pad, 170), new Vector2(iw, 60));
            iFound = UI.Txt(iProgress, "Found", "", 28, Theme.Text, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(300, 50), UI.Black);
            for (int i = 0; i < 3; i++)
            {
                iStars[i] = UI.Icon(iProgress, "star", Theme.Primary, new Vector2(0, 0.5f), new Vector2(iw - 150 + i * 60, 0), 52);
                UI.Chunk(iStars[i], Theme.OutlineSm, 0f, 3f);
            }
            mLaunch = UI.Btn(info, "Launch", "", BtnStyle.Primary, BC, new Vector2(0, 80), new Vector2(iw, 108), () => { if (selected != null && selected.worldId != null) g.Launch(selected.worldId); }, "rocket", 46);
            // the planet list is picked with ←/→, so the launch button needs no up/down neighbours
            var ln = mLaunch.navigation; ln.mode = Navigation.Mode.None; mLaunch.navigation = ln;
        }

        void MapBack() { if (g.map.HasSelection) g.map.Deselect(); else g.GoTitle(); }

        public void ShowPlanet(PlanetInfo p)
        {
            selected = p;
            info.gameObject.SetActive(p != null);
            UI.SetLabel(mBack, Loc.T(p != null ? "map_all" : "to_title"));
            if (p == null) return;
            iName.text = p.name; iName.color = p.color;
            iBlurb.text = p.blurb;
            fLbl[0].text = Loc.T("f_gravity"); fVal[0].text = Loc.Num(p.gravity, 1) + " m/s²  ·  " + Loc.F("earth_g", Loc.Num(p.gravity / 9.8f, p.gravity / 9.8f < 1 ? 2 : 1));
            fLbl[1].text = Loc.T("f_temp"); fVal[1].text = p.temp;
            fLbl[2].text = Loc.T("f_day"); fVal[2].text = p.day;
            fLbl[3].text = Loc.T("f_sunlight"); fVal[3].text = p.sunlight;
            fLbl[4].text = Loc.T("f_moons"); fVal[4].text = p.moons;
            bool land = p.worldId != null;
            bool open = land && Data.Unlocked(p.worldId);
            iWalkImg.color = !land ? Theme.PanelHi : open ? Theme.Good : Theme.Warn;
            iWalk.color = land ? Theme.Ink : Theme.Text;
            iWalk.text = !land ? Loc.T("cant_walk") : open ? Loc.T("can_walk") : Loc.T("locked");
            if (!land) iWhy.text = p.why;
            else if (open) iWhy.text = (string)Data.Get(p.worldId).site + " — " + (string)Data.Get(p.worldId).trip;
            else iWhy.text = Loc.F("unlock_hint", (string)Data.Previous(p.worldId).name, Data.UnlockNeed);
            mLaunch.gameObject.SetActive(open);
            iProgress.gameObject.SetActive(land);
            if (open) UI.Focus(mLaunch);
            if (land)
            {
                int f = Save.FoundCount(p.worldId), s = Save.Stars(p.worldId);
                iFound.text = Loc.T("f_found") + ": " + f + "/" + Data.Get(p.worldId).disc.Length;
                for (int i = 0; i < 3; i++) iStars[i].color = i < s ? Theme.Primary : Theme.PanelLo;
                UI.SetLabel(mLaunch, Loc.T("launch"));
            }
        }

        // ================================================================ travel
        void BuildTravel()
        {
            travelUi = UI.Fill(UI.Root, "Travel UI");
            trRoute = UI.Label(travelUi, "Route", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -80), new Vector2(1400, 90), true);
            string[] icons = { "map", "rocket", "radio" };
            for (int i = 0; i < 3; i++)
            {
                var c = UI.Surface(travelUi, "Chip", PanelStyle.Card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(56, 180 - i * 156), new Vector2(780, 128));
                chips[i] = (RectTransform)c.transform;
                c.gameObject.AddComponent<PopIn>();
                UI.IconChip(chips[i], icons[i], Theme.Brand, Theme.Ink, new Vector2(0, 0.5f), new Vector2(66, 0), 76, out _);
                chipLbl[i] = UI.Label(chips[i], "Lbl", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(450, 26), new Vector2(620, 34));
                chipVal[i] = UI.Txt(chips[i], "Val", "", 32, Theme.Text, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(450, -18), new Vector2(620, 50), UI.Black);
            }
            // big "3, 2, 1, Liftoff!" above the rocket
            trCount = UI.Txt(travelUi, "Countdown", "", 170, Theme.Text, TextAnchor.MiddleCenter, C, new Vector2(0, 330), new Vector2(1200, 240), UI.Black);
            UI.Chunk(trCount, 7f, 0f, 10f);
            // mission-clock caption for each real launch event ("T+2:12 · Solid rocket boosters separate")
            trCaption = UI.Txt(travelUi, "Caption", "", 40, Theme.Text, TextAnchor.MiddleCenter, BC, new Vector2(0, Theme.Margin + 96), new Vector2(1500, 70), UI.Bold);
            UI.Chunk(trCaption, 4f, 0f, 6f);
            trSkip = UI.Btn(travelUi, "Skip", "", BtnStyle.Secondary, BR, new Vector2(-Theme.Margin - 140, Theme.Margin + 52), new Vector2(280, 88), () => g.travel.Skip(), "next", 32);
            UI.Track(travelUi, "Bar", BC, C, new Vector2(0, Theme.Margin + 20), new Vector2(900, 20), Theme.Brand, out trBar);
        }

        public void ShowTravel(string worldId)
        {
            HideAll();
            travelUi.gameObject.SetActive(true);
            var w = Data.Get(worldId);
            trRoute.text = Loc.F("route", w.name);
            chipLbl[0].text = Loc.T("t_distance"); chipVal[0].text = w.distance;
            chipLbl[1].text = Loc.T("t_trip"); chipVal[1].text = w.trip;
            chipLbl[2].text = Loc.T("t_radio"); chipVal[2].text = w.radio;
            for (int i = 0; i < 3; i++) chips[i].gameObject.SetActive(false);
            trCount.gameObject.SetActive(false);
            trCaption.text = "";
            UI.SetLabel(trSkip, Loc.T("skip"));
        }

        // Big "3, 2, 1, Liftoff!" over the launch pad; null hides it. Each new value pops in.
        public void TravelCountdown(string text)
        {
            trCount.gameObject.SetActive(text != null);
            if (text == null) return;
            trCount.text = text; trCountAt = Time.time;
            trCount.color = text.Length > 1 ? Theme.Primary : Theme.Text;
        }

        public void TravelCaption(string text) { trCaption.text = text ?? ""; }

        public void TravelProgress(float k, int chipsShown)
        {
            if (trCount.gameObject.activeSelf)
            {
                float p = Mathf.Clamp01((Time.time - trCountAt) / 0.35f);
                trCount.rectTransform.localScale = Vector3.one * (1f + 0.6f * (1f - p) * (1f - p) * (1f - p));
            }
            UI.SetFill(trBar, k);
            for (int i = 0; i < 3; i++) chips[i].gameObject.SetActive(i < chipsShown);
        }


        // ================================================================ pause
        void BuildPause()
        {
            pause = UI.Fill(UI.Root, "Pause");
            const float w = 560f;
            var p = Modal(pause, new Vector2(w + 96, 676));
            pTitle = UI.Label(p, "Title", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -76), new Vector2(w, 80));
            pResume = UI.Btn(p, "Resume", "", BtnStyle.Primary, TC, new Vector2(0, -198), new Vector2(w, 108), () => g.ClosePause(), "play", 40);
            pMap = UI.Btn(p, "Map", "", BtnStyle.Secondary, TC, new Vector2(0, -326), new Vector2(w, 96), () => { HidePause(); g.GoMap(); }, "map", 32);
            pTitleBtn = UI.Btn(p, "Title", "", BtnStyle.Secondary, TC, new Vector2(0, -444), new Vector2(w, 96), () => { HidePause(); g.GoTitle(); }, "home", 32);
            float sw = (w - Theme.S2) * 0.5f, rw = w - Theme.S2 - sw;
            pSound = UI.Btn(p, "Sound", "", BtnStyle.Ghost, TC, new Vector2(-w * 0.5f + sw * 0.5f, -566), new Vector2(sw, 88), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 26);
            pReal = UI.Btn(p, "RealSun", "", BtnStyle.Ghost, TC, new Vector2(w * 0.5f - rw * 0.5f, -566), new Vector2(rw, 88), () => { Save.RealStorms = !Save.RealStorms; Relabel(); }, "clock", 26);
        }

        public void ShowPause() { pause.gameObject.SetActive(true); pause.SetAsLastSibling(); Relabel(); UI.Focus(pResume); }
        public void HidePause() { pause.gameObject.SetActive(false); }

        // ================================================================ summary
        // Rewards first (big stars, top right), then what you found (left) and how you did (right).
        void BuildSummary()
        {
            summary = UI.Fill(UI.Root, "Summary");
            const float pw = 1520f, ph = 880f, pad = 56f, colR = 790f, colW = 674f;
            var pt = Modal(summary, new Vector2(pw, ph));
            sTitle = UI.Label(pt, "Title", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(pad + 400, -70), new Vector2(800, 80));
            sWorld = UI.Label(pt, "World", "", TextStyle.Body, Theme.Brand, TextAnchor.MiddleLeft, TL, new Vector2(pad + 400, -128), new Vector2(800, 44));
            sMsgImg = UI.Pill(pt, "Msg", "", Theme.Warn, Theme.Ink, TL, new Vector2(0, 0.5f), new Vector2(pad, -182), 46, 0, out sMsg, 22);
            for (int i = 0; i < 3; i++)
            {
                sStars[i] = UI.Icon(pt, "star", Theme.Primary, TR, new Vector2(-pad - 60 - (2 - i) * 132, -112), 116);
                UI.Chunk(sStars[i], Theme.Outline, 0f, Theme.Drop);
                var pop = sStars[i].gameObject.AddComponent<PopIn>(); pop.delay = 0.25f + i * 0.18f; pop.from = 0.3f; pop.time = 0.3f;
            }
            UI.Img(pt, "Divider", UI.WhiteSprite, Theme.PanelLo, TC, new Vector2(0, -226), new Vector2(pw - pad * 2, 4));

            int rows = Data.MaxDisc; sRows = new Text[rows]; sIcons = new Image[rows];
            float step = Mathf.Min(66f, 420f / rows);
            for (int i = 0; i < rows; i++)
            {
                float y = -276 - i * step;
                sIcons[i] = UI.Icon(pt, "check", Theme.Good, TL, new Vector2(pad + 22, y), 40);
                sRows[i] = UI.Label(pt, "Row", "", TextStyle.Body, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(pad + 64 + 300, y), new Vector2(600, step));
            }
            for (int i = 0; i < 3; i++)
            {
                float y = -276 - i * 66;
                sMini[i] = UI.Icon(pt, "star", Theme.Primary, TL, new Vector2(colR + 22, y), 42);
                sStarTxt[i] = UI.Label(pt, "Star", "", TextStyle.Body, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(colR + 64 + 305, y), new Vector2(610, 60));
                sStarTxt[i].fontSize = 27;
            }
            sDose = UI.Label(pt, "Dose", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(colR + colW * 0.5f, -458), new Vector2(colW, 34));
            sRescue = UI.Label(pt, "Rescue", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(colR + colW * 0.5f, -492), new Vector2(colW, 34));
            var lb = UI.Surface(pt, "Lesson", PanelStyle.Paper, TL, TL, new Vector2(colR, -522), new Vector2(colW, 140), null, Theme.RadiusSm);
            UI.Btn(pt, "Send", Loc.T("sub_open"), BtnStyle.Ghost, TL, new Vector2(colR + colW * 0.5f, -706), new Vector2(colW, 64), ShowSubmit, "radio", 26);
            UI.Icon(lb.transform, "info", Theme.Ink, new Vector2(0, 0.5f), new Vector2(36, 0), 40);
            sLesson = UI.TxtOn(UI.Fill(lb.transform, "T", 70, 6, 20, 6), "", 24, Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            sLesson.resizeTextForBestFit = true; sLesson.resizeTextMinSize = 19; sLesson.resizeTextMaxSize = 24;
            sLesson.verticalOverflow = VerticalWrapMode.Truncate;   // best fit only shrinks when the text may not overflow: three lines used to spill out of the box

            // score (counts up), NEW BEST / "beat N", bonus goals: bottom-left under the discoveries
            UI.Label(pt, "Score label", Loc.T("sum_score").ToUpperInvariant(), TextStyle.Tag, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(pad + 150, -650), new Vector2(300, 30));
            sScore = UI.Label(pt, "Score", "0", TextStyle.H1, Theme.Primary, TextAnchor.MiddleLeft, TL, new Vector2(pad + 150, -696), new Vector2(300, 64));
            UI.Shade(sScore, 0.6f, 4f);
            sBest = UI.Pill(pt, "Best", "", Theme.Primary, Theme.Ink, TL, new Vector2(0, 0.5f), new Vector2(pad + 250, -696), 48, 0, out sBestTxt, 22);
            sBest.gameObject.AddComponent<PopIn>().from = 1.8f;
            for (int i = 0; i < 3; i++)
            {
                float y = -748 - i * 38;
                sGoalIcons[i] = UI.Icon(pt, "dot", Theme.TextOff, TL, new Vector2(pad + 16, y), 28);
                sGoalTxt[i] = UI.Label(pt, "Goal", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(pad + 44 + 270, y), new Vector2(540, 36));
                sGoalTxt[i].fontSize = 22;
            }
            sConfetti = UI.Fill(summary, "Confetti");

            sMap = UI.Btn(pt, "Map", "", BtnStyle.Primary, BR, new Vector2(-pad - 220, 76), new Vector2(440, 100), () => g.GoMap(), "map", 34);
            sAgain = UI.Btn(pt, "Again", "", BtnStyle.Secondary, BR, new Vector2(-pad - 440 - Theme.S3 - 180, 76), new Vector2(360, 100), () => g.ReplayWorld(), "refresh", 32);
        }

        public void ShowSummary(WorldScene w, Mission m, bool[] got, string reason)
        {
            HideAll();
            sumW = w; sumM = m; sumGot = got;
            summary.gameObject.SetActive(true); summary.SetAsLastSibling();
            sTitle.text = Loc.T("sum_title");
            sWorld.text = w.def.name + "  ·  " + w.def.site + (quizQs.Count > 0 ? "  ·  " + Loc.F("quiz_score", quizRight, quizQs.Count) : "");
            sMsg.text = reason != null ? Loc.T(reason) : (w.FoundCount() >= w.pois.Count ? Loc.T("sum_all") : "");
            sMsgImg.color = reason != null ? Theme.Danger : Theme.Good;
            sMsgImg.gameObject.SetActive(sMsg.text.Length > 0);
            UI.FitPill(sMsgImg, sMsg);
            for (int i = 0; i < sRows.Length; i++)
            {
                bool has = i < w.pois.Count;
                sIcons[i].gameObject.SetActive(has); sRows[i].gameObject.SetActive(has);
                if (!has) continue;
                var p = w.pois[i];
                sIcons[i].sprite = Icons.Get(p.found ? "check" : "question");
                sIcons[i].color = p.found ? Theme.Good : Theme.TextOff;
                sRows[i].text = p.found ? (string)p.def.title : Loc.T("locked_card");
                sRows[i].color = p.found ? Theme.Text : Theme.TextOff;
            }
            string[] texts = { Loc.F("star1", w.pois.Count), Loc.T("star2"), w.def.starDose > 0f ? Loc.F("star3", Mathf.RoundToInt(w.def.starDose)) : Loc.T("star3_power") };
            for (int i = 0; i < 3; i++)
            {
                sStars[i].color = got[i] ? Theme.Primary : Theme.PanelLo;
                sMini[i].color = got[i] ? Theme.Primary : Theme.TextOff;
                sStarTxt[i].text = texts[i];
                sStarTxt[i].color = got[i] ? Theme.Text : Theme.TextDim;
            }
            sDose.text = Loc.F("sum_dose", Mathf.RoundToInt(m.dose)) + (m.doseSaved >= 0.5f ? "  ·  " + Loc.F("sum_saved", Mathf.RoundToInt(m.doseSaved)) : "");
            for (int i = 0; i < 3; i++)
            {
                bool has = w.def.goals != null && i < w.def.goals.Length;
                sGoalIcons[i].gameObject.SetActive(has); sGoalTxt[i].gameObject.SetActive(has);
                if (!has) continue;
                bool done = m.goalDone[i];
                sGoalIcons[i].sprite = Icons.Get(done ? "check" : "dot"); sGoalIcons[i].color = done ? Theme.Good : Theme.TextOff;
                sGoalTxt[i].text = Loc.T("goal_" + w.def.goals[i]); sGoalTxt[i].color = done ? Theme.Text : Theme.TextDim;
            }
            if (sAnim != null) g.StopCoroutine(sAnim);
            sAnim = g.StartCoroutine(SummaryAnim(w, m, got));
            sRescue.text = Loc.F("sum_rescues", m.rescues);
            // Scan-to-Survive: suit mods unlocked here and the strongest real flare ever ridden out, one extra line
            var mods = new System.Collections.Generic.List<string>();
            foreach (var d in w.def.disc) if (!string.IsNullOrEmpty(d.mod) && Save.HasMod(d.mod)) mods.Add(Loc.T("mod_" + d.mod));
            string extra = mods.Count > 0 ? Loc.F("sum_mods", string.Join(", ", mods.ToArray())) : "";
            if (w.def.hazard == Hazard.SolarStorm && Save.BestFlareText != null) extra += (extra.Length > 0 ? "  ·  " : "") + Loc.F("sum_flare", Save.BestFlareText);
            sLesson.text = w.def.lesson + (extra.Length > 0 ? "\n" + extra : "");
            UI.SetLabel(sMap, Loc.T("to_map")); UI.SetLabel(sAgain, Loc.T("again"));
            UI.Focus(sMap);
        }

        // Stars stamp in with a chime each, the score counts up, then NEW BEST (with confetti) or "beat N".
        IEnumerator SummaryAnim(WorldScene w, Mission m, bool[] got)
        {
            int best = g.prevBest, score = m.score;
            bool newBest = score > best && score > 0;
            sScore.text = "0"; sBest.gameObject.SetActive(false);
            for (int i = sConfetti.childCount - 1; i >= 0; i--) Object.Destroy(sConfetti.GetChild(i).gameObject);
            float t0 = Time.unscaledTime;
            for (int i = 0; i < 3; i++)
            {
                while (Time.unscaledTime - t0 < 0.3f + i * 0.18f) yield return null;
                if (got[i]) Sfx.Perfect();
            }
            yield return new WaitForSecondsRealtime(0.3f);
            float dur = Mathf.Clamp(score / 1500f, 0.4f, 1.4f), t = 0f, tick = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime; tick -= Time.unscaledDeltaTime;
                sScore.text = Mathf.RoundToInt(score * A2.E(t / dur, Ease.Out)).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                if (tick <= 0f) { tick = 0.07f; Sfx.Tick(); }
                yield return null;
            }
            sScore.text = score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            sBestTxt.text = newBest ? Loc.T("new_best") : Loc.F("sum_beat", best.ToString("N0", System.Globalization.CultureInfo.InvariantCulture));
            sBest.color = newBest ? Theme.Primary : Theme.PanelHi; sBestTxt.color = newBest ? Theme.Ink : Theme.Text;
            UI.FitPill(sBest, sBestTxt);
            sBest.rectTransform.anchoredPosition = new Vector2(56 + UI.TextWidth(sScore) + 24, -696);
            sBest.gameObject.SetActive(score > 0 || best > 0);
            int stars = 0; foreach (var b in got) if (b) stars++;
            if (newBest || stars == 3)
            {
                Sfx.Found();
                Color[] cols = { Theme.Primary, Theme.Brand, Theme.Good, Theme.Danger, UI.Pink, UI.Purple };
                for (int i = 0; i < 90; i++)
                {
                    var c = UI.Img(sConfetti, "Bit", i % 3 == 0 ? UI.Circle : UI.WhiteSprite, cols[i % cols.Length], new Vector2(0.5f, 1f), new Vector2(Random.Range(-900f, 900f), Random.Range(0f, 260f)), new Vector2(Random.Range(10f, 22f), Random.Range(14f, 30f)));
                    var f = c.gameObject.AddComponent<Confetti>(); f.vel = new Vector2(Random.Range(-160f, 160f), Random.Range(-60f, 120f)); f.spin = Random.Range(-400f, 400f);
                }
            }
        }

        // ================================================================ submit
        // Student side of the classroom link. There is no server: "Send" copies the report as one line of JSON,
        // and the teacher page (classroom/teacher.html) takes it by paste. Name and class code are remembered.
        [System.Serializable] class ClassReport
        {
            public string app = "solsurvivor", student, classCode, utc, world, site;
            public int found, total, stars, score, quizRight, quizTotal, rescues, stormsSurvived;
            public float dose, doseSaved, seconds;
            public string[] discoveries;
        }

        const string PrefName = "astroscout_student", PrefClass = "astroscout_class";

        void BuildSubmit()
        {
            submit = UI.Fill(UI.Root, "Submit");
            const float pw = 1000f, pad = 56f, iw = pw - pad * 2, nameW = 540f;
            var pt = Modal(submit, new Vector2(pw, 820));
            var t = UI.Label(pt, "Title", Loc.T("sub_title"), TextStyle.H1, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -70), new Vector2(iw, 76));
            t.fontSize = 50;
            UI.Label(pt, "Hint", Loc.T("sub_hint"), TextStyle.Small, Theme.TextDim, TextAnchor.MiddleCenter, TC, new Vector2(0, -128), new Vector2(iw, 40));
            subName = Field(pt, Loc.T("sub_name"), new Vector2(pad, -206), nameW, 32);
            subClass = Field(pt, Loc.T("sub_class"), new Vector2(pad + nameW + Theme.S3, -206), iw - nameW - Theme.S3, 12);
            subClass.onValidateInput = (s, i, ch) => char.IsLetterOrDigit(ch) || ch == '-' ? char.ToUpperInvariant(ch) : '\0';
            var box = UI.Surface(pt, "Preview", PanelStyle.Paper, TL, TL, new Vector2(pad, -316), new Vector2(iw, 220), null, Theme.RadiusSm);
            subPreview = UI.TxtOn(UI.Fill(box.transform, "T", 28, 10, 28, 10), "", 28, Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            subStatusImg = UI.Pill(pt, "Status", "", Theme.Good, Theme.Ink, TC, C, new Vector2(0, -590), 46, 0, out subStatus, 22);
            subSend = UI.Btn(pt, "Submit", Loc.T("sub_send"), BtnStyle.Primary, BR, new Vector2(-pad - 220, 76), new Vector2(440, 100), SendReport, "radio", 34);
            UI.Btn(pt, "Cancel", Loc.T("back"), BtnStyle.Secondary, BR, new Vector2(-pad - 440 - Theme.S3 - 150, 76), new Vector2(300, 100), () => submit.gameObject.SetActive(false), "back", 32);
        }

        // A labelled one-line text box (the only typed input in the game).
        static InputField Field(Transform parent, string label, Vector2 topLeft, float width, int limit)
        {
            UI.Label(parent, "Tag", label.ToUpperInvariant(), TextStyle.Tag, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(topLeft.x + width * 0.5f, topLeft.y + 22), new Vector2(width, 30));
            var box = UI.Surface(parent, "Field", PanelStyle.Inset, TL, TL, topLeft, new Vector2(width, 76), null, Theme.RadiusSm, true);
            var f = box.gameObject.AddComponent<InputField>();
            f.textComponent = UI.TxtOn(UI.Fill(box.transform, "T", 22, 6, 22, 6), "", 30, Theme.Text, TextAnchor.MiddleLeft, UI.Bold);
            f.textComponent.supportRichText = false;
            f.targetGraphic = box; f.characterLimit = limit; f.customCaretColor = true; f.caretColor = Theme.Text; f.selectionColor = Gfx.A(Theme.Brand, 0.5f);
            return f;
        }

        void ShowSubmit()
        {
            if (sumW == null) return;
            submit.gameObject.SetActive(true); submit.SetAsLastSibling();
            subName.text = PlayerPrefs.GetString(PrefName, ""); subClass.text = PlayerPrefs.GetString(PrefClass, "");
            var r = Report();
            subPreview.text = r.world + "  ·  " + r.site + "\n" + Loc.F("sub_line1", r.found, r.total, r.stars, r.score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)) + "\n" +
                Loc.F("sub_line2", r.quizRight, r.quizTotal, Mathf.RoundToInt(r.dose), r.rescues);
            subStatusImg.gameObject.SetActive(false);
            UI.Focus(subName.text.Length == 0 ? subName : subClass.text.Length == 0 ? subClass : (Selectable)subSend);
        }

        ClassReport Report()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var p in sumW.pois) if (p.found) names.Add((string)p.def.title);
            int stars = 0; foreach (var b in sumGot) if (b) stars++;
            return new ClassReport
            {
                student = subName.text.Trim(), classCode = subClass.text.Trim(), utc = System.DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                world = sumW.def.name, site = sumW.def.site, found = sumW.FoundCount(), total = sumW.pois.Count, stars = stars, score = sumM.score,
                quizRight = quizRight, quizTotal = quizQs.Count, rescues = sumM.rescues, stormsSurvived = sumM.stormsSurvived,
                dose = sumM.dose, doseSaved = sumM.doseSaved, seconds = sumM.elapsed, discoveries = names.ToArray()
            };
        }

        void SendReport()
        {
            var r = Report();
            bool ok = r.student.Length > 0 && r.classCode.Length > 0;
            if (ok)
            {
                PlayerPrefs.SetString(PrefName, r.student); PlayerPrefs.SetString(PrefClass, r.classCode); PlayerPrefs.Save();
                GUIUtility.systemCopyBuffer = JsonUtility.ToJson(r);
                Sfx.Perfect();
            }
            subStatus.text = Loc.T(ok ? "sub_done" : "sub_need");
            subStatusImg.color = ok ? Theme.Good : Theme.Warn;
            subStatusImg.gameObject.SetActive(true);
            UI.FitPill(subStatusImg, subStatus);
        }

        // ================================================================ quiz
        // Up to 3 hand-written questions (Quiz.cs) about discoveries found this run, before the report.
        void BuildQuiz()
        {
            quiz = UI.Fill(UI.Root, "Quiz");
            var pt = Modal(quiz, new Vector2(1160, 980));
            qTitle = UI.Label(pt, "Title", "", TextStyle.H1, Theme.Primary, TextAnchor.MiddleCenter, TC, new Vector2(0, -70), new Vector2(1060, 76));
            qTitle.fontSize = 50;
            qText = UI.Label(pt, "Question", "", TextStyle.Body, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -186), new Vector2(1040, 130));
            qText.fontSize = 34;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                qOpts[i] = UI.Btn(pt, "Option", "", BtnStyle.Secondary, TC, new Vector2(0, -316 - i * 112), new Vector2(980, 92), () => Answer(idx), null, 32);
            }
            qFeedback = UI.Label(pt, "Feedback", "", TextStyle.H2, Theme.Good, TextAnchor.MiddleCenter, TC, new Vector2(0, -630), new Vector2(1060, 50));
            qFeedback.fontSize = 34;
            qWhy = UI.Label(pt, "Why", "", TextStyle.Body, Theme.TextDim, TextAnchor.UpperCenter, TC, new Vector2(0, -722), new Vector2(1040, 120));
            qWhy.fontSize = 27;
            qNext = UI.Btn(pt, "Next", "", BtnStyle.Primary, BC, new Vector2(0, 78), new Vector2(440, 100), NextQuestion, "next", 36);
        }

        public void ShowQuizThenSummary(WorldScene w, Mission m, bool[] got, string reason)
        {
            HideAll();
            quizReport = () => ShowSummary(w, m, got, reason);
            // one question per found discovery, up to 3, in random order
            quizQs.Clear(); quizRight = 0; quizIndex = -1;
            var found = w.pois.FindAll(x => x.found && Quiz.For(w.def.id, x.def.kind) != null);
            while (quizQs.Count < 3 && found.Count > 0)
            {
                int k = Random.Range(0, found.Count);
                quizQs.Add(Quiz.For(w.def.id, found[k].def.kind)); found.RemoveAt(k);
            }
            if (quizQs.Count == 0) { quizReport(); return; }
            quiz.gameObject.SetActive(true); quiz.SetAsLastSibling();
            NextQuestion();
        }

        void NextQuestion()
        {
            quizIndex++;
            if (quizIndex >= quizQs.Count) { quiz.gameObject.SetActive(false); quizReport(); return; }
            var q = quizQs[quizIndex];
            // shuffle the answers (True/False keeps its order)
            qOrder.Clear(); for (int i = 0; i < q.answers.Length; i++) qOrder.Add(i);
            if (q.answers.Length > 2)
                for (int i = qOrder.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = qOrder[i]; qOrder[i] = qOrder[j]; qOrder[j] = t; }
            qRight = qOrder.IndexOf(q.right);

            qTitle.text = Loc.F("quiz_title", quizIndex + 1, quizQs.Count);
            qText.text = q.q;
            qFeedback.text = ""; qWhy.text = "";
            for (int i = 0; i < 3; i++)
            {
                bool has = i < qOrder.Count;
                qOpts[i].gameObject.SetActive(has);
                if (!has) continue;
                UI.SetLabel(qOpts[i], q.answers[qOrder[i]]);
                qOpts[i].interactable = true;
                UI.SetBtnColor(qOpts[i], BtnStyle.Secondary);
            }
            qNext.gameObject.SetActive(false);
            UI.SetLabel(qNext, Loc.T(quizIndex + 1 < quizQs.Count ? "quiz_next" : "continue"));
            UI.Focus(qOpts[0]);
        }

        void Answer(int i)
        {
            bool right = i == qRight;
            if (right) quizRight++;
            for (int k = 0; k < 3; k++)
            {
                qOpts[k].interactable = false;
                if (k == qRight) UI.SetBtnColor(qOpts[k], BtnStyle.Good);
                else if (k == i) UI.SetBtnColor(qOpts[k], BtnStyle.Danger);
                else UI.SetBtnColor(qOpts[k], Theme.PanelLo, Theme.TextOff);
            }
            qFeedback.text = Loc.T(right ? "quiz_right" : "quiz_wrong");
            qFeedback.color = right ? Theme.Good : Theme.Warn;
            qWhy.text = quizQs[quizIndex].why;
            if (right) Sfx.Found(); else Sfx.Warn();
            qNext.gameObject.SetActive(true);
            UI.Focus(qNext);
        }

        // ================================================================ forecast
        // Lands on the Moon: a real DONKI CME, three arrival times; the pick becomes the countdown under the compass.
        void BuildForecast()
        {
            forecast = UI.Fill(UI.Root, "Forecast");
            var pt = Modal(forecast, new Vector2(1160, 900));
            fcTitle = UI.Label(pt, "Title", "", TextStyle.H1, Theme.Primary, TextAnchor.MiddleCenter, TC, new Vector2(0, -70), new Vector2(1060, 76));
            fcTitle.fontSize = 50;
            fcTagImg = UI.Pill(pt, "Tag", "", Theme.Good, Theme.Ink, TC, new Vector2(0.5f, 0.5f), new Vector2(0, -136), 40, 0, out fcTag, 20);
            fcBody = UI.Label(pt, "Body", "", TextStyle.Body, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -250), new Vector2(1040, 170));
            fcBody.fontSize = 32;
            var hb = UI.Surface(pt, "Hint", PanelStyle.Paper, TC, TC, new Vector2(0, -350), new Vector2(1000, 100), null, Theme.RadiusSm);
            UI.Icon(hb.transform, "info", Theme.Ink, new Vector2(0, 0.5f), new Vector2(36, 0), 40);
            fcHint = UI.TxtOn(UI.Fill(hb.transform, "T", 70, 10, 20, 10), "", 26, Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            fcHint.resizeTextForBestFit = true; fcHint.resizeTextMinSize = 18; fcHint.resizeTextMaxSize = 26;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                fcOpts[i] = UI.Btn(pt, "Forecast", "", BtnStyle.Secondary, TC, new Vector2(0, -540 - i * 112), new Vector2(760, 92), () => PickForecast(idx), "clock", 32);
            }
        }

        public void ShowForecast(Mission m, System.Action<float> pick)
        {
            fcPick = pick; fcVals = m.ForecastOptions();
            forecast.gameObject.SetActive(true); forecast.SetAsLastSibling();
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string speed = Mathf.RoundToInt(m.fcEv.speed).ToString("N0", ci);
            fcTitle.text = Loc.T("fc_title");
            fcBody.text = Loc.F("fc_body", m.fcEv.t.ToString("d MMM yyyy, HH:mm 'UTC'", ci), speed);
            fcHint.text = Loc.F("fc_hint", speed, Mathf.RoundToInt(m.fcEv.speed * 3600f).ToString("N0", ci));
            fcTag.text = Loc.T(SpaceWeather.IsTest ? "tag_test" : SpaceWeather.IsLive ? "tag_live" : "tag_saved");
            fcTagImg.color = SpaceWeather.IsTest ? Theme.Warn : SpaceWeather.IsLive ? Theme.Good : Theme.PanelHi;
            fcTag.color = SpaceWeather.IsLive || SpaceWeather.IsTest ? Theme.Ink : Theme.Text;
            UI.FitPill(fcTagImg, fcTag);
            for (int i = 0; i < 3; i++) UI.SetLabel(fcOpts[i], Loc.F("fc_opt", Mathf.RoundToInt(fcVals[i])));
            UI.Focus(fcOpts[0]);
        }

        void PickForecast(int i)
        {
            if (fcPick == null) return;
            var p = fcPick; fcPick = null;
            Sfx.Click();
            forecast.gameObject.SetActive(false);
            p(fcVals[i]);
        }

        // ================================================================ journal
        void BuildJournal()
        {
            journal = UI.Fill(UI.Root, "Journal");
            UI.Backdrop(journal, Gfx.A(Theme.Ink, 0.97f), true);
            jTitle = UI.Label(journal, "Title", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -72), new Vector2(1200, 80));
            jClose = UI.Btn(journal, "Close", null, BtnStyle.Secondary, TR, new Vector2(-Theme.Margin - 46, -Theme.Margin - 46), new Vector2(92, 92), () => { journal.gameObject.SetActive(false); FocusCurrent(); }, "close");
            jGrid = UI.Box(journal, "Grid", C, C, new Vector2(0, -40), new Vector2(1760, 860));
        }

        public void ShowJournal()
        {
            journal.gameObject.SetActive(true); journal.SetAsLastSibling();
            jTitle.text = Loc.T("journal");
            for (int i = jGrid.childCount - 1; i >= 0; i--) Object.Destroy(jGrid.GetChild(i).gameObject);
            for (int c = 0; c < Data.Worlds.Length; c++)
            {
                var w = Data.Worlds[c];
                float x = -660 + c * 440;
                UI.Label(jGrid, "World", w.name, TextStyle.H2, w.accent, TextAnchor.MiddleCenter, TC, new Vector2(x, -30), new Vector2(420, 60), true);
                for (int i = 0; i < w.disc.Length; i++)
                {
                    bool f = Save.IsFound(w.id, i);
                    var d = w.disc[i]; int idx = i; var ww = w;
                    var b = f
                        ? UI.Btn(jGrid, "Card", (string)d.title, BtnStyle.Secondary, TC, new Vector2(x, -120 - i * 122), new Vector2(408, 104), () => g.card.Show(ww, d, idx, false, null), "check", 24)
                        : UI.Btn(jGrid, "Card", "?", Theme.PanelLo, Theme.TextOff, TC, new Vector2(x, -120 - i * 122), new Vector2(408, 104), null, "lock", 24);
                    b.interactable = f;
                    UI.AlignLeft(b);
                }
            }
            UI.Focus(jClose);
        }

        void FocusCurrent()
        {
            if (title.gameObject.activeSelf) UI.Focus(tPlay);
            else if (mapUi.gameObject.activeSelf) UI.Focus(mLaunch);
        }

        // ================================================================ rotate prompt
        void BuildRotate()
        {
            rotate = UI.Fill(UI.Root, "Rotate");
            UI.Backdrop(rotate, Theme.Ink, true);
            var ic = UI.Icon(rotate, "refresh", Theme.Brand, C, new Vector2(0, 80), 200);
            UI.Chunk(ic, Theme.Outline, 0f, Theme.Drop);
            rotTxt = UI.Label(rotate, "Text", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleCenter, C, new Vector2(0, -120), new Vector2(900, 200));
        }

        // ================================================================ common
        public void HideAll()
        {
            title.gameObject.SetActive(false); mapUi.gameObject.SetActive(false); travelUi.gameObject.SetActive(false);
            pause.gameObject.SetActive(false); summary.gameObject.SetActive(false); journal.gameObject.SetActive(false); quiz.gameObject.SetActive(false);
            forecast.gameObject.SetActive(false); fcPick = null;
            submit.gameObject.SetActive(false);
        }

        public void ShowTitle() { HideAll(); title.gameObject.SetActive(true); Relabel(); RefreshSuit(); UI.Focus(tPlay); }

        public void ShowMap()
        {
            HideAll(); mapUi.gameObject.SetActive(true); Relabel();
            ShowPlanet(null);
            RefreshMissions();
        }

        void RefreshMissions()
        {
            string next = SolarMap.NextMission();
            for (int i = 0; i < mMis.Length; i++)
            {
                var w = Data.Worlds[i];
                bool isNext = w.id == next, open = Data.Unlocked(w.id);
                UI.SetLabel(mMis[i], isNext ? Loc.F("mis_next", w.name) : w.name);
                // the next mission is the green one; locked worlds sink into the background but still explain how to unlock
                if (isNext) UI.SetBtnColor(mMis[i], BtnStyle.Good);
                else if (open) UI.SetBtnColor(mMis[i], BtnStyle.Secondary);
                else UI.SetBtnColor(mMis[i], Theme.PanelLo, Theme.TextDim);
                mMisFound[i].color = isNext ? Theme.Ink : Theme.TextDim;
                mMis[i].interactable = true;
                mMisFound[i].text = Save.FoundCount(w.id) + "/" + w.disc.Length;
                int st = Save.Stars(w.id);
                for (int k = 0; k < 3; k++) mMisStars[i * 3 + k].color = k < st ? Theme.Primary : Theme.PanelLo;
            }
        }

        public void Relabel()
        {
            tSub.text = Loc.T("subtitle");
            UI.SetLabel(tPlay, Loc.T("play")); UI.SetLabel(tJournal, Loc.T("journal"));
            UI.SetLabel(tSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            UI.SetLabel(tReal, Loc.T(Save.RealStorms ? "real_on" : "real_off"));
            tSuit.text = Loc.T("suit"); tCredits.text = Loc.T("credits_event");
            mTitle.text = Loc.T("map_title"); mHint.text = Loc.T("map_hint"); mMisHead.text = Loc.T("missions"); mScale.text = Loc.T("map_scale");
            if (selected != null) ShowPlanet(selected);
            pTitle.text = Loc.T("paused");
            UI.SetLabel(pResume, Loc.T("resume")); UI.SetLabel(pMap, Loc.T("to_map")); UI.SetLabel(pTitleBtn, Loc.T("to_title"));
            UI.SetLabel(pSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            UI.SetLabel(pReal, Loc.T(Save.RealStorms ? "real_on" : "real_off"));
            rotTxt.text = Loc.T("rotate");
            if (journal.gameObject.activeSelf) ShowJournal();
        }

        public void Tick()
        {
            bool portrait = Screen.height > Screen.width * 1.05f;
            if (rotate.gameObject.activeSelf != portrait) { rotate.gameObject.SetActive(portrait); rotate.SetAsLastSibling(); }
            // the canvas is only ~500 units wide in portrait: wrap the text inside it
            if (portrait) rotTxt.rectTransform.sizeDelta = new Vector2(Mathf.Min(900f, UI.Size.x - 60f), 300f);
        }
    }

    // One bit of summary confetti: falls, sways and spins, then removes itself.
    public class Confetti : MonoBehaviour
    {
        public Vector2 vel; public float spin;
        float t;
        void Update()
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            vel.y -= 520f * dt; vel.x += Mathf.Sin(t * 5f + spin) * 40f * dt;
            var r = (RectTransform)transform;
            r.anchoredPosition += vel * dt;
            r.localRotation = Quaternion.Euler(0, 0, spin * t);
            if (t > 4f) Destroy(gameObject);
        }
    }
}
