using UnityEngine;
using UnityEngine.UI;

namespace AstroScout
{
    // Menus and overlays: title, solar-system map panel, travel, pause, mission report, discovery book.
    public class Screens
    {
        Game g;
        RectTransform title, mapUi, travelUi, pause, summary, journal, rotate;

        // title
        Text tSub, tSuit, tCredits; Button tPlay, tJournal, tSound; readonly Image[] suitRings = new Image[6];
        // map
        Text mTitle, mHint, mScale, iName, iBlurb, iWalk, iWhy, iFound; readonly Text[] fLbl = new Text[5], fVal = new Text[5];
        RectTransform info; Image iWalkImg; Button mLaunch, mBack, mJournal, iClose; readonly Image[] iStars = new Image[3]; RectTransform iProgress;
        PlanetInfo selected;
        Text mMisHead; Button[] mMis; Text[] mMisFound; Image[] mMisStars;   // mission list (one row per landable world)
        // travel
        Text trRoute; readonly RectTransform[] chips = new RectTransform[3]; readonly Text[] chipLbl = new Text[3], chipVal = new Text[3]; Button trSkip; Image trBar; Text trCount, trCaption; float trCountAt;
        // pause
        Text pTitle; Button pResume, pMap, pTitleBtn, pSound;
        // summary
        Text sTitle, sWorld, sMsg, sDose, sRescue, sLesson; Text[] sRows; Image[] sIcons;
        readonly Image[] sStars = new Image[3]; readonly Text[] sStarTxt = new Text[3]; Button sMap, sAgain;
        // journal
        Text jTitle; Button jClose; RectTransform jGrid;
        // quiz
        RectTransform quiz; Text qTitle, qText, qFeedback, qWhy; readonly Button[] qOpts = new Button[3]; Button qNext; int qRight;
        readonly System.Collections.Generic.List<QuizQ> quizQs = new System.Collections.Generic.List<QuizQ>();
        readonly System.Collections.Generic.List<int> qOrder = new System.Collections.Generic.List<int>();
        int quizIndex, quizRight; System.Action quizReport;
        Text rotTxt;

        public void Build(Game game)
        {
            g = game;
            BuildTitle(); BuildMap(); BuildTravel(); BuildPause(); BuildSummary(); BuildQuiz(); BuildJournal(); BuildRotate();
            Relabel();
            HideAll();
        }

        // ================================================================ title
        void BuildTitle()
        {
            title = UI.Fill(UI.Root, "Title");
            var shade = UI.Img(title, "Shade", UI.Soft, new Color(0.02f, 0.03f, 0.1f, 0.85f), new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(1700, 1700));
            var t = UI.Txt(title, "Name", Loc.T("game_name"), 132, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(120 + 600, -190), new Vector2(1200, 170), UI.Black);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = Gfx.A(UI.Cyan, 0.6f); sh.effectDistance = new Vector2(5, -5);
            tSub = UI.Txt(title, "Sub", "", 44, UI.Cyan, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(126 + 600, -305), new Vector2(1200, 60), UI.Bold);
            tPlay = UI.Btn(title, "Play", "", UI.Cyan, UI.Ink, new Vector2(0, 1), new Vector2(380, -455), new Vector2(520, 130), () => g.GoMap(), "play", 56);
            tJournal = UI.Btn(title, "Journal", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(380, -600), new Vector2(520, 100), () => ShowJournal(), "book", 36);
            tSound = UI.Btn(title, "Sound", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(252, -728), new Vector2(264, 92), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
            tSuit = UI.Txt(title, "SuitLbl", "", 28, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(120 + 260, -830), new Vector2(520, 40), UI.Bold);
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var ring = UI.Img(title, "SuitRing", UI.RingSprite, Color.white, new Vector2(0, 1), new Vector2(160 + i * 88, -900), new Vector2(84, 84));
                suitRings[i] = ring;
                var dot = UI.Img(title, "Suit", UI.Circle, Astronaut.SuitColors[i], new Vector2(0, 1), new Vector2(160 + i * 88, -900), new Vector2(64, 64), true);
                var b = dot.gameObject.AddComponent<Button>(); b.targetGraphic = dot;
                b.onClick.AddListener(() => { Sfx.Click(); g.SetSuit(idx); RefreshSuit(); });
            }
            tCredits = UI.Txt(title, "Credits", "", 22, new Color(1, 1, 1, 0.6f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(760, 34), new Vector2(1440, 60), UI.Semi);
        }

        void RefreshSuit()
        {
            for (int i = 0; i < 6; i++) suitRings[i].color = i == Save.Suit ? Color.white : new Color(1, 1, 1, 0f);
        }

        // ================================================================ map
        void BuildMap()
        {
            mapUi = UI.Fill(UI.Root, "Map UI");
            mTitle = UI.Txt(mapUi, "Title", "", 64, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(60 + 500, -70), new Vector2(1000, 90), UI.Black);
            mHint = UI.Txt(mapUi, "Hint", "", 30, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(62 + 500, -135), new Vector2(1000, 44), UI.Bold);
            mScale = UI.Txt(mapUi, "Scale", "", 24, new Color(1, 1, 1, 0.55f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(60 + 500, 34), new Vector2(1000, 40), UI.Semi);
            // Back steps out one level: selected planet → whole system → title
            mBack = UI.Btn(mapUi, "Back", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(60 + 150, -230), new Vector2(300, 96), MapBack, "back", 32);
            mJournal = UI.Btn(mapUi, "Journal", null, new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(60 + 300 + 20 + 48, -230), new Vector2(96, 96), () => ShowJournal(), "book");

            // mission list: every world you can land on, one tap away (no hunting in 3D)
            int nw = Data.Worlds.Length;
            mMis = new Button[nw]; mMisFound = new Text[nw]; mMisStars = new Image[nw * 3];
            mMisHead = UI.Txt(mapUi, "Missions", "", 30, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(60 + 230, -322), new Vector2(460, 44), UI.Black);
            for (int i = 0; i < nw; i++)
            {
                string id = Data.Worlds[i].id;
                var b = UI.Btn(mapUi, "Mission", "", new Color(1, 1, 1, 0.1f), Color.white, new Vector2(0, 1), new Vector2(60 + 230, -394 - i * 100), new Vector2(460, 88), () => g.map.Select(id), "rocket", 30);
                mMis[i] = b;
                mMisFound[i] = UI.Txt(b.transform, "Found", "", 26, UI.Muted, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-165, 0), new Vector2(90, 40), UI.Bold);
                for (int k = 0; k < 3; k++) mMisStars[i * 3 + k] = UI.Icon(b.transform, "star", UI.Yellow, new Vector2(1, 0.5f), new Vector2(-88 + k * 30, 0), 28);
                var nv = b.navigation; nv.mode = Navigation.Mode.None; b.navigation = nv;   // ←/→ already cycles worlds
            }

            var ip = UI.Panel(mapUi, "Info", UI.PanelCol, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(660, 960), 1.4f, true);
            info = (RectTransform)ip.transform;
            iClose = UI.Btn(info, "Close", null, new Color(1, 1, 1, 0.16f), Color.white, new Vector2(1, 1), new Vector2(-56, -56), new Vector2(80, 80), () => g.map.Deselect(), "close");
            iName = UI.Txt(info, "Name", "", 62, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(290, -70), new Vector2(500, 80), UI.Black);
            iBlurb = UI.Txt(info, "Blurb", "", 28, new Color(0.88f, 0.91f, 1f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(330, -180), new Vector2(580, 130), UI.Bold);
            for (int i = 0; i < 5; i++)
            {
                float y = -300 - i * 58;
                UI.Img(info, "Row", UI.WhiteSprite, new Color(1, 1, 1, 0.06f), new Vector2(0, 1), new Vector2(330, y - 27), new Vector2(580, 2));
                fLbl[i] = UI.Txt(info, "Lbl", "", 26, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(190, y), new Vector2(300, 50), UI.Bold);
                fVal[i] = UI.Txt(info, "Val", "", 28, Color.white, TextAnchor.MiddleRight, new Vector2(0, 1), new Vector2(460, y), new Vector2(320, 50), UI.Black);
            }
            iWalkImg = UI.Panel(info, "Walk", UI.Green, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -600), new Vector2(580, 62), 1.2f, false);
            iWalk = UI.TxtOn(UI.Fill(iWalkImg.transform, "T", 16, 0, 16, 0), "", 28, UI.Ink, TextAnchor.MiddleCenter, UI.Black);
            iWhy = UI.Txt(info, "Why", "", 24, new Color(0.88f, 0.91f, 1f), TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(330, -780), new Vector2(580, 200), UI.Bold);
            iProgress = UI.Box(info, "Progress", new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 170), new Vector2(580, 60));
            iFound = UI.Txt(iProgress, "Found", "", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(140, 0), new Vector2(280, 50), UI.Black);
            for (int i = 0; i < 3; i++) iStars[i] = UI.Icon(iProgress, "star", UI.Yellow, new Vector2(0, 0.5f), new Vector2(400 + i * 60, 0), 52);
            mLaunch = UI.Btn(info, "Launch", "", UI.Cyan, UI.Ink, new Vector2(0.5f, 0), new Vector2(0, 86), new Vector2(580, 112), () => { if (selected != null && selected.worldId != null) g.Launch(selected.worldId); }, "rocket", 48);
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
            iWalkImg.color = open ? UI.Green : UI.Orange;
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
                for (int i = 0; i < 3; i++) iStars[i].color = i < s ? UI.Yellow : new Color(1, 1, 1, 0.2f);
                UI.SetLabel(mLaunch, Loc.T("launch"));
            }
        }

        // ================================================================ travel
        void BuildTravel()
        {
            travelUi = UI.Fill(UI.Root, "Travel UI");
            trRoute = UI.Txt(travelUi, "Route", "", 58, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(1400, 90), UI.Black);
            UI.Shade(trRoute);
            string[] icons = { "map", "rocket", "radio" };
            for (int i = 0; i < 3; i++)
            {
                var c = UI.Panel(travelUi, "Chip", new Color(0.05f, 0.08f, 0.2f, 0.9f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50, 190 - i * 165), new Vector2(800, 140), 1.2f, false);
                chips[i] = (RectTransform)c.transform;
                UI.Icon(chips[i], icons[i], UI.Cyan, new Vector2(0, 0.5f), new Vector2(64, 0), 64);
                chipLbl[i] = UI.Txt(chips[i], "Lbl", "", 26, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(440, 38), new Vector2(640, 36), UI.Bold);
                chipVal[i] = UI.Txt(chips[i], "Val", "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(440, -14), new Vector2(640, 60), UI.Black);
            }
            trCount = UI.Txt(travelUi, "Countdown", "", 170, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1200, 240), UI.Black);   // above the rocket
            UI.Shade(trCount, 0.7f, 6f);
            // mission-clock caption for each real launch event ("T+2:12 · Boosters separate")
            trCaption = UI.Txt(travelUi, "Caption", "", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(1500, 70), UI.Bold);
            UI.Shade(trCaption, 0.7f, 4f);
            trSkip = UI.Btn(travelUi, "Skip", "", new Color(1, 1, 1, 0.16f), Color.white, new Vector2(1, 0), new Vector2(-180, 80), new Vector2(280, 90), () => g.travel.Skip(), "next", 32);
            var bar = UI.Img(travelUi, "Bar", UI.WhiteSprite, new Color(1, 1, 1, 0.15f), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(900, 8));
            trBar = UI.Img(bar.transform, "Fill", UI.WhiteSprite, UI.Cyan, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(0, 8));
            trBar.rectTransform.pivot = new Vector2(0, 0.5f);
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
            trCount.color = text.Length > 1 ? UI.Yellow : Color.white;
        }

        public void TravelCaption(string text) { trCaption.text = text ?? ""; }

        public void TravelProgress(float k, int chipsShown)
        {
            if (trCount.gameObject.activeSelf)
            {
                float p = Mathf.Clamp01((Time.time - trCountAt) / 0.35f);
                trCount.rectTransform.localScale = Vector3.one * (1f + 0.6f * (1f - p) * (1f - p) * (1f - p));
            }
            trBar.rectTransform.sizeDelta = new Vector2(900f * Mathf.Clamp01(k), 8f);
            for (int i = 0; i < 3; i++) chips[i].gameObject.SetActive(i < chipsShown);
        }


        // ================================================================ pause
        void BuildPause()
        {
            pause = UI.Fill(UI.Root, "Pause");
            UI.Backdrop(pause, new Color(0.02f, 0.03f, 0.08f, 0.72f), true);
            var p = UI.Panel(pause, "Panel", UI.PanelCol, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 700), 1.4f, true);
            pTitle = UI.Txt(p.transform, "Title", "", 60, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(600, 80), UI.Black);
            pResume = UI.Btn(p.transform, "Resume", "", UI.Cyan, UI.Ink, new Vector2(0.5f, 1), new Vector2(0, -210), new Vector2(560, 110), () => g.ClosePause(), "play", 40);
            pMap = UI.Btn(p.transform, "Map", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0.5f, 1), new Vector2(0, -340), new Vector2(560, 100), () => { HidePause(); g.GoMap(); }, "map", 34);
            pTitleBtn = UI.Btn(p.transform, "Title", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0.5f, 1), new Vector2(0, -460), new Vector2(560, 100), () => { HidePause(); g.GoTitle(); }, "home", 34);
            pSound = UI.Btn(p.transform, "Sound", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0.5f, 1), new Vector2(0, -590), new Vector2(560, 96), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
        }

        public void ShowPause() { pause.gameObject.SetActive(true); pause.SetAsLastSibling(); Relabel(); UI.Focus(pResume); }
        public void HidePause() { pause.gameObject.SetActive(false); }

        // ================================================================ summary
        void BuildSummary()
        {
            summary = UI.Fill(UI.Root, "Summary");
            UI.Backdrop(summary, new Color(0.02f, 0.03f, 0.08f, 0.8f), true);
            var p = UI.Panel(summary, "Panel", UI.PanelCol, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 900), 1.4f, true);
            var pt = p.transform;
            sTitle = UI.Txt(pt, "Title", "", 58, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(60 + 400, -70), new Vector2(800, 80), UI.Black);
            sWorld = UI.Txt(pt, "World", "", 32, UI.Cyan, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(60 + 400, -130), new Vector2(800, 44), UI.Bold);
            sMsg = UI.Txt(pt, "Msg", "", 28, UI.Orange, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(60 + 680, -180), new Vector2(1360, 44), UI.Bold);
            int rows = Data.MaxDisc; sRows = new Text[rows]; sIcons = new Image[rows];
            for (int i = 0; i < rows; i++)
            {
                float y = -250 - i * (492f / rows);
                sIcons[i] = UI.Icon(pt, "check", UI.Green, new Vector2(0, 1), new Vector2(90, y), 44);
                sRows[i] = UI.Txt(pt, "Row", "", 30, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(130 + 300, y), new Vector2(600, 70), UI.Bold);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = -270 - i * 120;
                sStars[i] = UI.Icon(pt, "star", UI.Yellow, new Vector2(0, 1), new Vector2(880, y), 90);
                sStarTxt[i] = UI.Txt(pt, "Star", "", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(950 + 260, y), new Vector2(520, 90), UI.Bold);
            }
            sDose = UI.Txt(pt, "Dose", "", 28, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(860 + 300, -630), new Vector2(600, 40), UI.Bold);
            sRescue = UI.Txt(pt, "Rescue", "", 28, UI.Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(860 + 300, -672), new Vector2(600, 40), UI.Bold);
            sLesson = UI.Txt(pt, "Lesson", "", 26, UI.Yellow, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(860 + 320, -740), new Vector2(640, 90), UI.Bold);
            sMap = UI.Btn(pt, "Map", "", UI.Cyan, UI.Ink, new Vector2(1, 0), new Vector2(-60 - 230, 80), new Vector2(460, 104), () => g.GoMap(), "map", 36);
            sAgain = UI.Btn(pt, "Again", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(1, 0), new Vector2(-60 - 460 - 30 - 200, 80), new Vector2(400, 104), () => g.ReplayWorld(), "refresh", 32);
        }

        public void ShowSummary(WorldScene w, Mission m, bool[] got, string reason)
        {
            HideAll();
            summary.gameObject.SetActive(true); summary.SetAsLastSibling();
            sTitle.text = Loc.T("sum_title");
            sWorld.text = w.def.name + "  ·  " + w.def.site + (quizQs.Count > 0 ? "  ·  " + Loc.F("quiz_score", quizRight, quizQs.Count) : "");
            sMsg.text = reason != null ? Loc.T(reason) : (w.FoundCount() >= w.pois.Count ? Loc.T("sum_all") : "");
            sMsg.color = reason != null ? UI.Orange : UI.Green;
            for (int i = 0; i < sRows.Length; i++)
            {
                bool has = i < w.pois.Count;
                sIcons[i].gameObject.SetActive(has); sRows[i].gameObject.SetActive(has);
                if (!has) continue;
                var p = w.pois[i];
                sIcons[i].sprite = Icons.Get(p.found ? "check" : "question");
                sIcons[i].color = p.found ? UI.Green : new Color(1, 1, 1, 0.3f);
                sRows[i].text = p.found ? (string)p.def.title : Loc.T("locked_card");
                sRows[i].color = p.found ? Color.white : new Color(1, 1, 1, 0.4f);
            }
            string[] texts = { Loc.F("star1", w.pois.Count), Loc.T("star2"), w.def.starDose > 0f ? Loc.F("star3", Mathf.RoundToInt(w.def.starDose)) : Loc.T("star3_power") };
            for (int i = 0; i < 3; i++)
            {
                sStars[i].color = got[i] ? UI.Yellow : new Color(1, 1, 1, 0.18f);
                sStarTxt[i].text = texts[i];
                sStarTxt[i].color = got[i] ? Color.white : new Color(1, 1, 1, 0.5f);
            }
            sDose.text = Loc.F("sum_dose", Mathf.RoundToInt(m.dose));
            sRescue.text = Loc.F("sum_rescues", m.rescues);
            sLesson.text = w.def.lesson;
            UI.SetLabel(sMap, Loc.T("to_map")); UI.SetLabel(sAgain, Loc.T("again"));
            UI.Focus(sMap);
        }

        // ================================================================ quiz
        // Up to 3 hand-written questions (Quiz.cs) about discoveries found this run, before the report.
        void BuildQuiz()
        {
            quiz = UI.Fill(UI.Root, "Quiz");
            UI.Backdrop(quiz, new Color(0.02f, 0.03f, 0.08f, 0.85f), true);
            var p = UI.Panel(quiz, "Panel", UI.PanelCol, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 1000), 1.4f, true);
            var pt = p.transform;
            qTitle = UI.Txt(pt, "Title", "", 52, UI.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1100, 80), UI.Black);
            qText = UI.Txt(pt, "Question", "", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(1100, 140), UI.Bold);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                qOpts[i] = UI.Btn(pt, "Option", "", new Color(1, 1, 1, 0.12f), Color.white, new Vector2(0.5f, 1), new Vector2(0, -320 - i * 110), new Vector2(1000, 96), () => Answer(idx), null, 32);
            }
            qFeedback = UI.Txt(pt, "Feedback", "", 34, UI.Green, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -632), new Vector2(1100, 48), UI.Black);
            qWhy = UI.Txt(pt, "Why", "", 28, new Color(0.88f, 0.91f, 1f), TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -725), new Vector2(1060, 120), UI.Bold);
            qNext = UI.Btn(pt, "Next", "", UI.Cyan, UI.Ink, new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(420, 100), NextQuestion, "next", 36);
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
                ((Image)qOpts[i].targetGraphic).color = new Color(1, 1, 1, 0.12f);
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
                if (k == qRight) ((Image)qOpts[k].targetGraphic).color = UI.Green;
                else if (k == i) ((Image)qOpts[k].targetGraphic).color = UI.Red;
            }
            qFeedback.text = Loc.T(right ? "quiz_right" : "quiz_wrong");
            qFeedback.color = right ? UI.Green : UI.Orange;
            qWhy.text = quizQs[quizIndex].why;
            if (right) Sfx.Found(); else Sfx.Warn();
            qNext.gameObject.SetActive(true);
            UI.Focus(qNext);
        }

        // ================================================================ journal
        void BuildJournal()
        {
            journal = UI.Fill(UI.Root, "Journal");
            UI.Backdrop(journal, new Color(0.02f, 0.03f, 0.08f, 0.9f), true);
            jTitle = UI.Txt(journal, "Title", "", 60, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1200, 80), UI.Black);
            jClose = UI.Btn(journal, "Close", null, new Color(1, 1, 1, 0.16f), Color.white, new Vector2(1, 1), new Vector2(-80, -70), new Vector2(96, 96), () => { journal.gameObject.SetActive(false); FocusCurrent(); }, "close");
            jGrid = UI.Box(journal, "Grid", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1760, 860));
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
                UI.Txt(jGrid, "World", w.name, 40, w.accent, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(x, -30), new Vector2(420, 60), UI.Black);
                for (int i = 0; i < w.disc.Length; i++)
                {
                    bool f = Save.IsFound(w.id, i);
                    var d = w.disc[i]; int idx = i; var ww = w;
                    var b = UI.Btn(jGrid, "Card", f ? (string)d.title : "?", f ? new Color(1, 1, 1, 0.12f) : new Color(1, 1, 1, 0.04f), f ? Color.white : new Color(1, 1, 1, 0.35f),
                        new Vector2(0.5f, 1), new Vector2(x, -120 - i * 122), new Vector2(410, 108), f ? (System.Action)(() => g.card.Show(ww, d, idx, false, null)) : null, f ? "check" : "lock", 24);
                    b.interactable = f;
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
            UI.Backdrop(rotate, UI.Ink, true);
            UI.Icon(rotate, "refresh", UI.Cyan, new Vector2(0.5f, 0.5f), new Vector2(0, 80), 200);
            rotTxt = UI.Txt(rotate, "Text", "", 60, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 200), UI.Black);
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
                ((Image)mMis[i].targetGraphic).color = isNext ? new Color(0.16f, 0.45f, 0.3f, 0.95f) : new Color(0.1f, 0.12f, 0.24f, open ? 0.92f : 0.7f);   // opaque: planets pass behind
                mMis[i].interactable = true;   // a locked world still shows how to unlock it
                mMisFound[i].text = Save.FoundCount(w.id) + "/" + w.disc.Length;
                int st = Save.Stars(w.id);
                for (int k = 0; k < 3; k++) mMisStars[i * 3 + k].color = k < st ? UI.Yellow : new Color(1, 1, 1, 0.2f);
            }
        }

        public void Relabel()
        {
            tSub.text = Loc.T("subtitle");
            UI.SetLabel(tPlay, Loc.T("play")); UI.SetLabel(tJournal, Loc.T("journal"));
            UI.SetLabel(tSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            tSuit.text = Loc.T("suit"); tCredits.text = Loc.T("credits_ai") + "   ·   " + Loc.T("credits_event");
            mTitle.text = Loc.T("map_title"); mHint.text = Loc.T("map_hint"); mMisHead.text = Loc.T("missions"); mScale.text = Loc.T("map_scale");
            if (selected != null) ShowPlanet(selected);
            pTitle.text = Loc.T("paused");
            UI.SetLabel(pResume, Loc.T("resume")); UI.SetLabel(pMap, Loc.T("to_map")); UI.SetLabel(pTitleBtn, Loc.T("to_title"));
            UI.SetLabel(pSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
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
