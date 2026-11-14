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
        RectTransform info; Image iWalkImg; Button mLaunch, mBack, mJournal; readonly Image[] iStars = new Image[3]; RectTransform iProgress;
        PlanetInfo selected;
        // travel
        Text trRoute; readonly RectTransform[] chips = new RectTransform[3]; readonly Text[] chipLbl = new Text[3], chipVal = new Text[3]; Button trSkip; Image trBar;
        // pause
        Text pTitle; Button pResume, pMap, pTitleBtn, pSound, pReal;
        // summary
        Text sTitle, sWorld, sMsg, sDose, sRescue, sLesson; Image sMsgImg; Text[] sRows; Image[] sIcons;
        readonly Image[] sStars = new Image[3], sMini = new Image[3]; readonly Text[] sStarTxt = new Text[3]; Button sMap, sAgain;
        // journal
        Text jTitle; Button jClose; RectTransform jGrid;
        // quiz
        RectTransform quiz; Text qTitle, qText, qFeedback; readonly Button[] qOpts = new Button[3]; Button qNext; int qRight;
        Text rotTxt;

        static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), C = new Vector2(0.5f, 0.5f), BL = new Vector2(0, 0), BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0), TR = new Vector2(1, 1);

        public void Build(Game game)
        {
            g = game;
            BuildTitle(); BuildMap(); BuildTravel(); BuildPause(); BuildSummary(); BuildQuiz(); BuildJournal(); BuildRotate();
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
            float half = (colW - Theme.S2) * 0.5f;
            tSound = UI.Btn(title, "Sound", "", BtnStyle.Secondary, TL, new Vector2(x + half * 0.5f, -692), new Vector2(half, 88), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
            tReal = UI.Btn(title, "RealSun", "", BtnStyle.Secondary, TL, new Vector2(x + half * 1.5f + Theme.S2, -692), new Vector2(half, 88), () => { Save.RealStorms = !Save.RealStorms; Relabel(); }, "clock", 28);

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
            mBack = UI.Btn(mapUi, "Back", null, BtnStyle.Secondary, TL, new Vector2(x + 46, -228), new Vector2(92, 92), () => g.GoTitle(), "back");
            mJournal = UI.Btn(mapUi, "Journal", null, BtnStyle.Secondary, TL, new Vector2(x + 46 + 92 + Theme.S2, -228), new Vector2(92, 92), () => ShowJournal(), "book");

            const float pw = 660f, pad = 40f, iw = pw - pad * 2f;
            var ip = UI.Surface(mapUi, "Info", PanelStyle.Card, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(pw, 960), null, Theme.Radius, true);
            info = (RectTransform)ip.transform;
            iName = UI.Label(info, "Name", "", TextStyle.H1, Theme.Text, TextAnchor.MiddleLeft, TL, new Vector2(pw * 0.5f, -72), new Vector2(iw, 80));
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

        public void ShowPlanet(PlanetInfo p)
        {
            selected = p;
            info.gameObject.SetActive(p != null);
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
            UI.SetLabel(trSkip, Loc.T("skip"));
        }

        public void TravelProgress(float k, int chipsShown)
        {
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
            float half = (w - Theme.S2) * 0.5f;
            pSound = UI.Btn(p, "Sound", "", BtnStyle.Ghost, TC, new Vector2(-(half + Theme.S2) * 0.5f, -566), new Vector2(half, 88), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 26);
            pReal = UI.Btn(p, "RealSun", "", BtnStyle.Ghost, TC, new Vector2((half + Theme.S2) * 0.5f, -566), new Vector2(half, 88), () => { Save.RealStorms = !Save.RealStorms; Relabel(); }, "clock", 26);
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
            sDose = UI.Label(pt, "Dose", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(colR + colW * 0.5f, -484), new Vector2(colW, 38));
            sRescue = UI.Label(pt, "Rescue", "", TextStyle.Small, Theme.TextDim, TextAnchor.MiddleLeft, TL, new Vector2(colR + colW * 0.5f, -522), new Vector2(colW, 38));
            var lb = UI.Surface(pt, "Lesson", PanelStyle.Paper, TL, TL, new Vector2(colR, -560), new Vector2(colW, 126), null, Theme.RadiusSm);
            UI.Icon(lb.transform, "info", Theme.Ink, new Vector2(0, 0.5f), new Vector2(36, 0), 40);
            sLesson = UI.TxtOn(UI.Fill(lb.transform, "T", 70, 10, 20, 10), "", 24, Theme.Ink, TextAnchor.MiddleLeft, UI.Bold);
            sLesson.resizeTextForBestFit = true; sLesson.resizeTextMinSize = 18; sLesson.resizeTextMaxSize = 24;

            sMap = UI.Btn(pt, "Map", "", BtnStyle.Primary, BR, new Vector2(-pad - 220, 76), new Vector2(440, 100), () => g.GoMap(), "map", 34);
            sAgain = UI.Btn(pt, "Again", "", BtnStyle.Secondary, BR, new Vector2(-pad - 440 - Theme.S3 - 180, 76), new Vector2(360, 100), () => g.ReplayWorld(), "refresh", 32);
        }

        public void ShowSummary(WorldScene w, Mission m, bool[] got, string reason)
        {
            HideAll();
            summary.gameObject.SetActive(true); summary.SetAsLastSibling();
            sTitle.text = Loc.T("sum_title");
            sWorld.text = w.def.name + "  ·  " + w.def.site;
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
            sDose.text = Loc.F("sum_dose", Mathf.RoundToInt(m.dose));
            sRescue.text = Loc.F("sum_rescues", m.rescues);
            sLesson.text = w.def.lesson;
            UI.SetLabel(sMap, Loc.T("to_map")); UI.SetLabel(sAgain, Loc.T("again"));
            UI.Focus(sMap);
        }

        // ================================================================ quiz
        // One multiple-choice question about a discovery found this run, before the report.
        void BuildQuiz()
        {
            quiz = UI.Fill(UI.Root, "Quiz");
            var pt = Modal(quiz, new Vector2(1160, 840));
            qTitle = UI.Label(pt, "Title", "", TextStyle.H1, Theme.Primary, TextAnchor.MiddleCenter, TC, new Vector2(0, -72), new Vector2(1060, 80));
            qText = UI.Label(pt, "Question", "", TextStyle.Body, Theme.Text, TextAnchor.MiddleCenter, TC, new Vector2(0, -186), new Vector2(1040, 130));
            qText.fontSize = 34;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                qOpts[i] = UI.Btn(pt, "Option", "", BtnStyle.Secondary, TC, new Vector2(0, -322 - i * 118), new Vector2(980, 96), () => Answer(idx), null, 32);
            }
            qFeedback = UI.Label(pt, "Feedback", "", TextStyle.H2, Theme.Good, TextAnchor.MiddleCenter, BC, new Vector2(0, 182), new Vector2(1060, 50));
            qFeedback.fontSize = 34;
            qNext = UI.Btn(pt, "Next", "", BtnStyle.Primary, BC, new Vector2(0, 80), new Vector2(420, 100), null, "next", 36);
        }

        public void ShowQuizThenSummary(WorldScene w, Mission m, bool[] got, string reason)
        {
            HideAll();
            System.Action report = () => ShowSummary(w, m, got, reason);
            var found = w.pois.FindAll(x => x.found);
            if (found.Count < 2) { report(); return; }
            var ask = found[Random.Range(0, found.Count)];
            // answers: the right number plus two others from this world
            var answers = new System.Collections.Generic.List<string> { ask.def.data };
            var others = w.pois.FindAll(x => x != ask && (string)x.def.data != (string)ask.def.data);
            while (answers.Count < 3 && others.Count > 0) { int k = Random.Range(0, others.Count); answers.Add(others[k].def.data); others.RemoveAt(k); }
            for (int i = answers.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = answers[i]; answers[i] = answers[j]; answers[j] = t; }
            qRight = answers.IndexOf(ask.def.data);

            quiz.gameObject.SetActive(true); quiz.SetAsLastSibling();
            qTitle.text = Loc.T("quiz_title");
            qText.text = Loc.F("quiz_q", (string)ask.def.title);
            qFeedback.text = "";
            for (int i = 0; i < 3; i++)
            {
                bool has = i < answers.Count;
                qOpts[i].gameObject.SetActive(has);
                if (!has) continue;
                UI.SetLabel(qOpts[i], answers[i]);
                qOpts[i].interactable = true;
                UI.SetBtnColor(qOpts[i], BtnStyle.Secondary);
            }
            qNext.gameObject.SetActive(false);
            qNext.onClick.RemoveAllListeners();
            qNext.onClick.AddListener(() => { Sfx.Click(); quiz.gameObject.SetActive(false); report(); });
            UI.SetLabel(qNext, Loc.T("continue"));
            UI.Focus(qOpts[0]);
        }

        void Answer(int i)
        {
            bool right = i == qRight;
            for (int k = 0; k < 3; k++)
            {
                qOpts[k].interactable = false;
                if (k == qRight) UI.SetBtnColor(qOpts[k], BtnStyle.Good);
                else if (k == i) UI.SetBtnColor(qOpts[k], BtnStyle.Danger);
                else UI.SetBtnColor(qOpts[k], Theme.PanelLo, Theme.TextOff);
            }
            qFeedback.text = Loc.T(right ? "quiz_right" : "quiz_wrong");
            qFeedback.color = right ? Theme.Good : Theme.Warn;
            if (right) Sfx.Found(); else Sfx.Warn();
            qNext.gameObject.SetActive(true);
            UI.Focus(qNext);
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
        }

        public void ShowTitle() { HideAll(); title.gameObject.SetActive(true); Relabel(); RefreshSuit(); UI.Focus(tPlay); }

        public void ShowMap()
        {
            HideAll(); mapUi.gameObject.SetActive(true); Relabel();
            ShowPlanet(null);
        }

        public void Relabel()
        {
            tSub.text = Loc.T("subtitle");
            UI.SetLabel(tPlay, Loc.T("play")); UI.SetLabel(tJournal, Loc.T("journal"));
            UI.SetLabel(tSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            UI.SetLabel(tReal, Loc.T(Save.RealStorms ? "real_on" : "real_off"));
            tSuit.text = Loc.T("suit"); tCredits.text = Loc.T("credits_ai") + "   ·   " + Loc.T("credits_event");
            mTitle.text = Loc.T("map_title"); mHint.text = Loc.T("map_hint"); mScale.text = Loc.T("map_scale");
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
}
