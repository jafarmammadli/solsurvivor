using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AstroScout
{
    public enum Mode { Boot, Title, Map, Travel, World, Summary }

    // Starts the game in any scene: press Play and it builds everything from code.
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<Game>() != null) return;
            new GameObject("ASTRO SCOUT").AddComponent<Game>();
        }
    }

    public class Game : MonoBehaviour
    {
        public static Game I;
        public Camera cam;
        public Light sun;
        public Mode mode = Mode.Boot;
        public WorldScene world;
        public Astronaut astro;
        public Robot bip;
        public CameraRig rig;
        public Mission mission;
        public HUD hud;
        public CardUI card;
        public Screens screens;
        public SolarMap map;
        public Travel travel;
        public bool paused;
        Transform worldParent;
        float orbitYaw;
        // ponytail: every visited world stays built (a few MB each). Fine for 4 worlds; unload old ones if many more are added.
        readonly Dictionary<string, WorldScene> worlds = new Dictionary<string, WorldScene>();

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            Application.runInBackground = true;
#endif
        }

        void Start()
        {
            Sfx.Init(gameObject);
            Sfx.SetOn(Save.Sound);
            Gfx.Init(); Mats.Init(); UI.Init(); GameInput.Init();
            SpaceWeather.Fetch(this); // real NASA flare for the Moon storm; never blocks
            SetupCamera();

            worldParent = new GameObject("Worlds").transform;
            astro = new GameObject("Astronaut").AddComponent<Astronaut>();
            astro.Build(Save.Suit);
            bip = new GameObject("Bip").AddComponent<Robot>();
            bip.Build();
            rig = new CameraRig(cam);
            mission = new Mission();

            hud = new HUD(); hud.Build(OpenPause, () => mission.ToggleVest(), FinishMission, () => mission.Action());
            card = new CardUI(); card.Build();
            map = new SolarMap(); map.Build();
            travel = new Travel(); travel.Build();
            screens = new Screens(); screens.Build(this);
#if UNITY_EDITOR
            gameObject.AddComponent<DevHooks>();
#endif
            GoTitle();
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera"); go.tag = "MainCamera";
                cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            }
            try
            {
                var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (data == null) data = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            }
            catch { }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional && sun == null) sun = l; else l.enabled = false;
            }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.useColorTemperature = false;
        }

        // ---------------------------------------------------------------- flow
        public void GoTitle()
        {
            Time.timeScale = 1f; paused = false; photoMode = false;
            mode = Mode.Title;
            map.Show(false); travel.Show(false); travel.ClearFade();
            LoadWorld("moon");
            world.gameObject.SetActive(true);
            world.ApplyEnvironment(cam, sun);
            astro.gameObject.SetActive(true); bip.gameObject.SetActive(true);
            astro.Place(world.Ground(4.5f, 4f), 200f);
            astro.gravity = world.def.gravity; astro.titanWings = false;
            bip.Snap(astro.transform.position + new Vector3(1.2f, 2.1f, 0));
            hud.Show(false);
            screens.ShowTitle();
            orbitYaw = 150f;
        }

        public void GoMap()
        {
            Time.timeScale = 1f; paused = false; photoMode = false;
            mode = Mode.Map;
            hud.Show(false); card.Hide();
            if (world != null) world.gameObject.SetActive(false);
            astro.gameObject.SetActive(false); bip.gameObject.SetActive(false);
            travel.Show(false); travel.ClearFade();
            Sfx.Ambient(null, 0);
            map.Show(true); map.Enter(cam, sun);
            screens.ShowMap();
        }

        public void Launch(string worldId)
        {
            if (mode != Mode.Map || !Data.Unlocked(worldId)) return;
            mode = Mode.Travel;
            map.Show(false);
            screens.ShowTravel(worldId);
            travel.Show(true);
            StartCoroutine(TravelThen(worldId));
        }

        IEnumerator TravelThen(string worldId)
        {
            yield return travel.Play(worldId, cam, sun);
            EnterWorld(worldId);
            yield return travel.FadeIn();
        }

        void LoadWorld(string id)
        {
            if (world != null) world.gameObject.SetActive(false);
            if (!worlds.TryGetValue(id, out world))
            {
                world = WorldScene.Create(Data.Get(id), worldParent);
                worlds[id] = world;
            }
        }

        public void EnterWorld(string id)
        {
            Time.timeScale = 1f; paused = false; photoMode = false; discovering = false;
            travel.Show(false); map.Show(false);
            LoadWorld(id);
            world.ResetRun();
            world.gameObject.SetActive(true);
            world.ApplyEnvironment(cam, sun);
            astro.gameObject.SetActive(true); bip.gameObject.SetActive(true);
            astro.vest = false; astro.frozen = false; astro.glideTime = 0f;
            astro.Place(world.spawn, world.spawnYaw);
            bip.Snap(astro.transform.position + new Vector3(1.2f, 2.1f, 0));
            rig.pitch = 16f; rig.dist = 7.5f; rig.Snap(astro, world.spawnYaw);
            mission = new Mission { w = world, a = astro, bip = bip, hud = hud };
            mission.OnDiscover = OpenCard;
            mission.OnDoseFull = () => ShowSummary("dose_full");
            mission.OnRescueLimit = () => ShowSummary("rescue_limit");
            hud.Bind(world); hud.Show(true);
            screens.HideAll();
            mode = Mode.World;
            forecastOpen = false;
            mission.Begin();
            // Forecaster: the game waits while the player predicts when the real CME arrives
            if (mission.forecastNeeded) { forecastOpen = true; paused = true; Time.timeScale = 0f; screens.ShowForecast(mission, CloseForecast); }
        }

        public bool forecastOpen;

        public void CloseForecast(float hours)
        {
            if (!forecastOpen) return;
            forecastOpen = false; paused = false; Time.timeScale = 1f;
            screens.HideAll();
            mission.SetForecast(hours);
        }

        // ---------------------------------------------------------------- update
        void Update()
        {
            GameInput.Update();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            screens.Tick();
            if (mode != Mode.World || paused || card.IsOpen) Sfx.StopJet();
            switch (mode)
            {
                case Mode.Title:
                    {
                        orbitYaw += dt * 6f;
                        Vector3 focus = astro.transform.position + Vector3.up * 1.2f;
                        Vector3 pos = focus + Quaternion.Euler(10f, orbitYaw, 0) * Vector3.back * 6.5f + Vector3.right * 0f;
                        cam.transform.position = pos;
                        cam.transform.rotation = Quaternion.LookRotation(focus + Vector3.up * 0.6f - pos);
                        cam.transform.position += cam.transform.right * -1.6f;
                        astro.frozen = true;
                        astro.Tick(dt, cam.transform.forward, world, false);
                        bip.Tick(dt, astro, cam.transform.position);
                        world.Tick(dt, cam, astro.transform.position);
                        break;
                    }
                case Mode.Map:
                    map.Tick(dt, cam);
                    if (GameInput.NavX != 0) map.Cycle(GameInput.NavX);
                    // Esc / back: first leave the selected planet, then the map
                    if (GameInput.PauseDown) { if (map.HasSelection) map.Deselect(); else GoTitle(); }
                    break;
                case Mode.Travel:
                    travel.Tick(dt, cam);
                    break;
                case Mode.World:
                    if (photoMode) { if (GameInput.PauseDown) { SetPhoto(false); break; } PhotoCam(Time.unscaledDeltaTime); bip.Tick(dt, astro, cam.transform.position); world.Tick(dt, cam, astro.transform.position); break; }
                    if (GameInput.PauseDown && !card.IsOpen && !forecastOpen) { if (paused) ClosePause(); else OpenPause(); }
                    if (paused || card.IsOpen) { hud.Tick(mission, astro, rig); break; }
                    astro.Tick(dt, rig.Forward, world, mission.power > 0f);
                    mission.Tick(dt);
                    world.refilling = mission.inBase && (mission.o2 < 99.5f || mission.power < 99.5f);
                    world.shield = mission.stormActive ? 1f : 0f;
                    rig.indoor = world.Indoors(astro.transform.position);
                    rig.Tick(dt, astro, world.land);
                    var nearPoi = world.NearestUnfound(astro.transform.position);
                    bip.lookTarget = nearPoi != null ? nearPoi.root : null;
                    bip.Tick(dt, astro, cam.transform.position);
                    world.Tick(dt, cam, astro.transform.position);
                    hud.Tick(mission, astro, rig);
                    if (GameInput.MapDown) OpenPause();
                    break;
                case Mode.Summary:
                    world.Tick(dt, cam, astro.transform.position);
                    break;
            }
        }

        // ---------------------------------------------------------------- overlays
        // A find: hit-stop, camera kick, burst, rising chime, "DISCOVERY 3/6" pop, then the card flies out of the site.
        public void OpenCard(Poi p)
        {
            if (mode == Mode.World && mission != null && !card.IsOpen) StartCoroutine(DiscoveryRoutine(p));
            else ShowCard(p);
        }

        bool discovering;

        IEnumerator DiscoveryRoutine(Poi p)
        {
            while (discovering || card.IsOpen) yield return null;   // two finds at once: one after the other
            if (mode != Mode.World || mission == null || mission.over) yield break;
            discovering = true; var m = mission;
            mission.locked = true; astro.frozen = true;
            int found = world.FoundCount();
            Time.timeScale = 0.05f;
            rig.Punch(0.6f);
            Burst.At(p.pos + Vector3.up * 0.8f, world.def.accent, world.def.gravity);
            Sfx.Found(1f + 0.08f * (found - 1));
            hud.FoundPop(found, world.pois.Count, mission.combo);
            yield return new WaitForSecondsRealtime(0.14f);
            if (!paused) Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.5f);
            while (paused) yield return null;
            discovering = false;
            if (mode != Mode.World || mission != m || m.over) yield break;
            mission.locked = false; astro.frozen = false;
            ShowCard(p);
        }

        void ShowCard(Poi p)
        {
            Vector3 sp = cam.WorldToScreenPoint(p.pos + Vector3.up);
            paused = true; Time.timeScale = 0f;
            card.Show(world.def, p.def, p.index, p.firstTime, sp.z > 0f ? (Vector2)sp : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), () =>
            {
                paused = false; Time.timeScale = 1f;
                mission.AfterCard(p);
            });
        }

        public void OpenPause()
        {
            if (mode != Mode.World || card.IsOpen) return;
            paused = true; Time.timeScale = 0f;
            screens.ShowPause();
        }

        public void ClosePause()
        {
            paused = false; Time.timeScale = 1f;
            screens.HidePause();
        }

        public void FinishMission() { ShowSummary(null); }

        // reason: a Loc key shown in the report when the mission ended early (null = finished at the base)
        public void ShowSummary(string reason)
        {
            if (mode != Mode.World) return;
            mission.Finish(reason != null);
            prevBest = Save.Best(world.def.id);
            Save.SetBest(world.def.id, mission.score);
            var st = Mission.Stars(world.FoundCount(), world.pois.Count, mission.rescues, mission.dose, mission.powerOuts, world.def.starDose);
            if (reason != null) { st[1] = false; st[2] = false; }   // a failed mission keeps only "found them all": no "clean run" stars
            int stars = 0; foreach (var b in st) if (b) stars++;
            Save.SetStars(world.def.id, stars);
            hud.Show(false); card.Hide();
            mode = Mode.Summary;
            screens.ShowQuizThenSummary(world, mission, st, reason);
        }

        public int prevBest;   // best score before this run, for "NEW BEST!" on the summary

        public void ReplayWorld() { EnterWorld(world.def.id); }

        public void FadeRescue() { StartCoroutine(RescueRoutine()); }

        IEnumerator RescueRoutine()
        {
            mission.locked = true; astro.frozen = true;
            hud.Say(Loc.F("sum_rescues", mission.rescues + "/" + Mission.MaxRescues), true);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime * 2.5f) { hud.fade.color = new Color(0, 0, 0, t); yield return null; }
            astro.Place(world.spawn, world.spawnYaw);
            bip.Snap(astro.transform.position + new Vector3(1.2f, 2.1f, 0));
            rig.Snap(astro, world.spawnYaw);
            hud.Say(Loc.T("rescued"), true);
            yield return new WaitForSecondsRealtime(0.4f);
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime * 2f) { hud.fade.color = new Color(0, 0, 0, t); yield return null; }
            hud.fade.color = new Color(0, 0, 0, 0);
            mission.locked = false; astro.frozen = false;
        }

        // ---------------------------------------------------------------- photo mode (screenshots)
        // Free camera, HUD hidden, mission frozen (no drain). WASD fly, Space/C up/down, Shift fast,
        // Q/R or right-drag to look, mouse wheel = speed. DevHooks: "photo on|off", "fly x y z yaw pitch".
        public bool photoMode;
        float photoYaw, photoPitch, photoSpeed = 8f;

        public void SetPhoto(bool on)
        {
            if (mode != Mode.World) return;
            photoMode = on;
            hud.Show(!on);
            astro.frozen = on;
            if (on) { var e = cam.transform.eulerAngles; photoYaw = e.y; photoPitch = e.x > 180f ? e.x - 360f : e.x; }
            else rig.Snap(astro, rig.yaw);
        }

        public void PhotoPlace(Vector3 pos, float yaw, float pitch)
        {
            photoYaw = yaw; photoPitch = pitch;
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f));
        }

        void PhotoCam(float dt)
        {
            photoYaw += GameInput.CamDelta.x; photoPitch = Mathf.Clamp(photoPitch - GameInput.CamDelta.y, -85f, 85f);
            photoSpeed = Mathf.Clamp(photoSpeed * (1f - GameInput.Zoom * 2f), 1f, 80f);
            var rot = Quaternion.Euler(photoPitch, photoYaw, 0f);
            Vector3 v = rot * new Vector3(GameInput.Move.x, 0f, GameInput.Move.y);
            if (GameInput.JumpHeld) v += Vector3.up;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.cKey.isPressed) v += Vector3.down;
#endif
            Vector3 p = cam.transform.position + v * photoSpeed * (GameInput.Run ? 3f : 1f) * dt;
            p.y = Mathf.Max(p.y, world.land.Height(p.x, p.z) + 0.3f);   // stay above the ground
            cam.transform.SetPositionAndRotation(p, rot);
        }

        public void SetSuit(int i) { Save.Suit = i; astro.SetSuit(i); }

        public void SetSound(bool on) { Save.Sound = on; Sfx.SetOn(on); if (on && world != null && mode == Mode.World) world.ApplyEnvironment(cam, sun); }
    }
}
