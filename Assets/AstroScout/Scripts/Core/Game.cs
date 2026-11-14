using System.Collections;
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
        string currentWorld;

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
            Loc.Lang = Save.Lang;
            Sfx.Init(gameObject);
            Sfx.SetOn(Save.Sound);
            Gfx.Init(); Mats.Init(); UI.Init(); GameInput.Init();
            SetupCamera();

            worldParent = new GameObject("Worlds").transform;
            astro = new GameObject("Astronaut").AddComponent<Astronaut>();
            astro.Build(Save.Suit);
            bip = new GameObject("Bip").AddComponent<Robot>();
            bip.Build();
            rig = new CameraRig(cam);
            mission = new Mission();

            hud = new HUD(); hud.Build(OpenPause, () => mission.ToggleVest(), FinishMission);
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
            Time.timeScale = 1f; paused = false;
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
            Time.timeScale = 1f; paused = false;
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
            if (world != null && currentWorld == id) return;
            if (world != null) Destroy(world.gameObject);
            world = WorldScene.Create(Data.Get(id), worldParent);
            currentWorld = id;
        }

        public void EnterWorld(string id)
        {
            Time.timeScale = 1f; paused = false;
            travel.Show(false); map.Show(false);
            if (world == null || currentWorld != id || world.def.id != id) LoadWorld(id);
            else { Destroy(world.gameObject); world = null; LoadWorld(id); }
            world.gameObject.SetActive(true);
            world.ApplyEnvironment(cam, sun);
            astro.gameObject.SetActive(true); bip.gameObject.SetActive(true);
            astro.vest = false; astro.frozen = false; astro.glideTime = 0f;
            astro.Place(world.spawn, world.spawnYaw);
            bip.Snap(astro.transform.position + new Vector3(1.2f, 2.1f, 0));
            rig.pitch = 16f; rig.dist = 7.5f; rig.Snap(astro, world.spawnYaw);
            mission = new Mission { w = world, a = astro, bip = bip, hud = hud };
            mission.OnDiscover = OpenCard;
            mission.OnDoseFull = () => ShowSummary(true);
            hud.Bind(world); hud.Show(true);
            screens.HideAll();
            mode = Mode.World;
            mission.Begin();
        }

        // ---------------------------------------------------------------- update
        void Update()
        {
            GameInput.Update();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            screens.Tick();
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
                    if (GameInput.PauseDown) GoTitle();
                    break;
                case Mode.Travel:
                    travel.Tick(dt, cam);
                    break;
                case Mode.World:
                    if (GameInput.PauseDown && !card.IsOpen) { if (paused) ClosePause(); else OpenPause(); }
                    if (paused || card.IsOpen) { hud.Tick(mission, astro, rig); break; }
                    astro.Tick(dt, rig.Forward, world, mission.power > 0f);
                    mission.Tick(dt);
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
        public void OpenCard(Poi p)
        {
            paused = true; Time.timeScale = 0f;
            card.Show(world.def, p.def, p.index, true, () =>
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

        public void FinishMission() { ShowSummary(false); }

        public void ShowSummary(bool doseFull)
        {
            if (mode != Mode.World) return;
            paused = true; Time.timeScale = 0f;
            int stars = 0;
            bool s1 = world.FoundCount() >= world.pois.Count, s2 = mission.rescues == 0 && world.FoundCount() > 0, s3 = mission.dose < 60f && world.FoundCount() > 0;
            if (s1) stars++; if (s2) stars++; if (s3) stars++;
            Save.SetStars(world.def.id, stars);
            hud.Show(false);
            screens.ShowSummary(world, mission, s1, s2, s3, doseFull);
            mode = Mode.Summary;
            Time.timeScale = 1f; paused = false;
        }

        public void ReplayWorld() { EnterWorld(world.def.id); }

        public void FadeRescue() { StartCoroutine(RescueRoutine()); }

        IEnumerator RescueRoutine()
        {
            mission.locked = true; astro.frozen = true;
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

        public void SetLanguage(string lang)
        {
            Loc.Lang = lang; Save.Lang = lang;
            hud.Relabel();
            screens.Relabel();
            card.Relabel();
        }

        public void SetSuit(int i) { Save.Suit = i; astro.SetSuit(i); }

        public void SetSound(bool on) { Save.Sound = on; Sfx.SetOn(on); if (on && world != null && mode == Mode.World) world.ApplyEnvironment(cam, sun); }
    }
}
