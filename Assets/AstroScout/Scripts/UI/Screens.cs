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
        Text tSub, tSuit, tCredits; Button tPlay, tJournal, tLang, tSound; readonly Image[] suitRings = new Image[6];
        // map
        Text mTitle, mHint, mScale, iName, iBlurb, iWalk, iWhy, iFound; readonly Text[] fLbl = new Text[5], fVal = new Text[5];
        RectTransform info; Image iWalkImg; Button mLaunch, mBack, mJournal; readonly Image[] iStars = new Image[3]; RectTransform iProgress;
        PlanetInfo selected;
        // travel
        Text trRoute; readonly RectTransform[] chips = new RectTransform[3]; readonly Text[] chipLbl = new Text[3], chipVal = new Text[3]; Button trSkip; Image trBar;
        // pause
        Text pTitle; Button pResume, pMap, pTitleBtn, pLang, pSound;
        // summary
        Text sTitle, sWorld, sMsg, sDose, sRescue, sLesson; readonly Text[] sRows = new Text[6]; readonly Image[] sIcons = new Image[6];
        readonly Image[] sStars = new Image[3]; readonly Text[] sStarTxt = new Text[3]; Button sMap, sAgain;
        // journal
        Text jTitle; Button jClose; RectTransform jGrid;
        Text rotTxt;

        public void Build(Game game)
        {
            g = game;
            BuildTitle(); BuildMap(); BuildTravel(); BuildPause(); BuildSummary(); BuildJournal(); BuildRotate();
            Relabel();
            HideAll();
        }

        // ================================================================ title
        void BuildTitle()
        {
            title = UI.Fill(UI.Root, "Title");
            var shade = UI.Img(title, "Shade", UI.Soft, new Color(0.02f, 0.03f, 0.1f, 0.85f), new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(1700, 1700));
            var t = UI.Txt(title, "Name", "ASTRO SCOUT", 132, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(120 + 600, -190), new Vector2(1200, 170), UI.Black);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = Gfx.A(UI.Cyan, 0.6f); sh.effectDistance = new Vector2(5, -5);
            tSub = UI.Txt(title, "Sub", "", 44, UI.Cyan, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(126 + 600, -305), new Vector2(1200, 60), UI.Bold);
            tPlay = UI.Btn(title, "Play", "", UI.Cyan, UI.Ink, new Vector2(0, 1), new Vector2(380, -455), new Vector2(520, 130), () => g.GoMap(), "play", 56);
            tJournal = UI.Btn(title, "Journal", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(380, -600), new Vector2(520, 100), () => ShowJournal(), "book", 36);
            tLang = UI.Btn(title, "Lang", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(252, -728), new Vector2(264, 92), () => g.SetLanguage(Loc.IsAz ? "en" : "az"), "globe", 28);
            tSound = UI.Btn(title, "Sound", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(510, -728), new Vector2(240, 92), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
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
            mBack = UI.Btn(mapUi, "Back", null, new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(60 + 48, -230), new Vector2(96, 96), () => g.GoTitle(), "back");
            mJournal = UI.Btn(mapUi, "Journal", null, new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0, 1), new Vector2(60 + 48 + 116, -230), new Vector2(96, 96), () => ShowJournal(), "book");

            var ip = UI.Panel(mapUi, "Info", UI.PanelCol, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(660, 960), 1.4f, true);
            info = (RectTransform)ip.transform;
            iName = UI.Txt(info, "Name", "", 62, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(330, -70), new Vector2(580, 80), UI.Black);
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
            iWalkImg.color = land ? UI.Green : UI.Orange;
            iWalk.text = land ? Loc.T("can_walk") : Loc.T("cant_walk");
            iWhy.text = land ? (string)Data.Get(p.worldId).site + " — " + (string)Data.Get(p.worldId).trip : (string)p.why;
            mLaunch.gameObject.SetActive(land);
            iProgress.gameObject.SetActive(land);
            if (land)
            {
                int f = Save.FoundCount(p.worldId), s = Save.Stars(p.worldId);
                iFound.text = Loc.T("f_found") + ": " + f + "/6";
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
            trRoute.text = T2("Yer", "Earth") + "  →  " + w.name;
            chipLbl[0].text = Loc.T("t_distance"); chipVal[0].text = w.distance;
            chipLbl[1].text = Loc.T("t_trip"); chipVal[1].text = w.trip;
            chipLbl[2].text = Loc.T("t_radio"); chipVal[2].text = w.radio;
            for (int i = 0; i < 3; i++) chips[i].gameObject.SetActive(false);
            UI.SetLabel(trSkip, Loc.T("skip"));
        }

        public void TravelProgress(float k, int chipsShown)
        {
            trBar.rectTransform.sizeDelta = new Vector2(900f * Mathf.Clamp01(k), 8f);
            for (int i = 0; i < 3; i++) chips[i].gameObject.SetActive(i < chipsShown);
        }

        static string T2(string az, string en) { return Loc.IsAz ? az : en; }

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
            pLang = UI.Btn(p.transform, "Lang", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0.5f, 1), new Vector2(-145, -590), new Vector2(270, 96), () => g.SetLanguage(Loc.IsAz ? "en" : "az"), "globe", 28);
            pSound = UI.Btn(p.transform, "Sound", "", new Color(1, 1, 1, 0.14f), Color.white, new Vector2(0.5f, 1), new Vector2(145, -590), new Vector2(270, 96), () => { g.SetSound(!Save.Sound); Relabel(); }, "sound", 28);
        }

        public void ShowPause() { pause.gameObject.SetActive(true); pause.SetAsLastSibling(); Relabel(); }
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
            for (int i = 0; i < 6; i++)
            {
                float y = -250 - i * 82;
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

        public void ShowSummary(WorldScene w, Mission m, bool s1, bool s2, bool s3, bool doseFull)
        {
            HideAll();
            summary.gameObject.SetActive(true); summary.SetAsLastSibling();
            sTitle.text = Loc.T("sum_title");
            sWorld.text = w.def.name + "  ·  " + w.def.site;
            sMsg.text = doseFull ? Loc.T("dose_full") : (w.FoundCount() >= 6 ? Loc.T("sum_all") : "");
            sMsg.color = doseFull ? UI.Orange : UI.Green;
            for (int i = 0; i < 6; i++)
            {
                var p = w.pois[i];
                sIcons[i].sprite = Icons.Get(p.found ? "check" : "question");
                sIcons[i].color = p.found ? UI.Green : new Color(1, 1, 1, 0.3f);
                sRows[i].text = p.found ? (string)p.def.title : Loc.T("locked_card");
                sRows[i].color = p.found ? Color.white : new Color(1, 1, 1, 0.4f);
            }
            bool[] got = { s1, s2, s3 };
            string[] keys = { "star1", "star2", "star3" };
            for (int i = 0; i < 3; i++)
            {
                sStars[i].color = got[i] ? UI.Yellow : new Color(1, 1, 1, 0.18f);
                sStarTxt[i].text = Loc.T(keys[i]);
                sStarTxt[i].color = got[i] ? Color.white : new Color(1, 1, 1, 0.5f);
            }
            sDose.text = Loc.F("sum_dose", Mathf.RoundToInt(m.dose));
            sRescue.text = Loc.F("sum_rescues", m.rescues);
            sLesson.text = Lesson(w.def.id);
            UI.SetLabel(sMap, Loc.T("to_map")); UI.SetLabel(sAgain, Loc.T("again"));
        }

        static string Lesson(string id)
        {
            switch (id)
            {
                case "moon": return T2("Dərs: fırtınada sığınacaq radiasiyanı sıfıra endirir, amma kəşf üçün vaxt itirirsən.", "Lesson: shelter stops radiation during a storm, but you lose exploring time.");
                case "mars": return T2("Dərs: toz fırtınası günəş enerjisini azaldır — enerjini planlaşdır.", "Lesson: dust storms cut solar power — plan your energy.");
                case "europa": return T2("Dərs: qalxan jileti radiasiyanı azaldır, amma ağırdır və oksigeni tez xərcləyir.", "Lesson: the shield vest cuts radiation, but it's heavy and uses oxygen faster.");
                default: return T2("Dərs: soyuq enerjini yeyir, amma sıx hava uçmağı pulsuz edir.", "Lesson: the cold drains power, but the thick air makes flying almost free.");
            }
        }

        // ================================================================ journal
        void BuildJournal()
        {
            journal = UI.Fill(UI.Root, "Journal");
            UI.Backdrop(journal, new Color(0.02f, 0.03f, 0.08f, 0.9f), true);
            jTitle = UI.Txt(journal, "Title", "", 60, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1200, 80), UI.Black);
            jClose = UI.Btn(journal, "Close", null, new Color(1, 1, 1, 0.16f), Color.white, new Vector2(1, 1), new Vector2(-80, -70), new Vector2(96, 96), () => journal.gameObject.SetActive(false), "close");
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
            pause.gameObject.SetActive(false); summary.gameObject.SetActive(false); journal.gameObject.SetActive(false);
        }

        public void ShowTitle() { HideAll(); title.gameObject.SetActive(true); Relabel(); RefreshSuit(); }

        public void ShowMap()
        {
            HideAll(); mapUi.gameObject.SetActive(true); Relabel();
            ShowPlanet(null);
        }

        public void Relabel()
        {
            tSub.text = Loc.T("subtitle");
            UI.SetLabel(tPlay, Loc.T("play")); UI.SetLabel(tJournal, Loc.T("journal"));
            UI.SetLabel(tLang, Loc.T("lang")); UI.SetLabel(tSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            tSuit.text = Loc.T("suit"); tCredits.text = Loc.T("credits_ai") + "   ·   NASA Space Apps Challenge 2026";
            mTitle.text = Loc.T("map_title"); mHint.text = Loc.T("map_hint"); mScale.text = Loc.T("map_scale");
            if (selected != null) ShowPlanet(selected);
            pTitle.text = Loc.T("paused");
            UI.SetLabel(pResume, Loc.T("resume")); UI.SetLabel(pMap, Loc.T("to_map")); UI.SetLabel(pTitleBtn, Loc.T("to_title"));
            UI.SetLabel(pLang, Loc.T("lang")); UI.SetLabel(pSound, Loc.T(Save.Sound ? "sound_on" : "sound_off"));
            rotTxt.text = Loc.T("rotate");
            if (journal.gameObject.activeSelf) ShowJournal();
        }

        public void Tick()
        {
            bool portrait = Screen.height > Screen.width * 1.05f;
            if (rotate.gameObject.activeSelf != portrait) { rotate.gameObject.SetActive(portrait); rotate.SetAsLastSibling(); }
        }
    }
}
