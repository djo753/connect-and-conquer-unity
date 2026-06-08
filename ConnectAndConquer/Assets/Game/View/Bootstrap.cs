using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// Single entry point: builds the runtime scene on Play (camera, world root,
    /// background/grid, overlay canvas + EventSystem) and instantiates the editable
    /// HUD/Tray prefabs, then wires the deterministic sim + GameRunner. Serialized data
    /// (theme/config assets, sprite bank, UI prefabs) are wired by ProjectSetup.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        public ThemeAsset[] themes;
        public GameConfigAsset configAsset;
        public SpriteBank spriteBank;
        public GameObject hudPrefab;
        public GameObject trayPrefab;

        void Start()
        {
            GameConfig cfg = configAsset != null ? configAsset.ToConfig() : new GameConfig();
            ThemeAsset theme = PickTheme(configAsset != null ? configAsset.startTheme : "bloom");
            if (theme == null) { Debug.LogError("Bootstrap: no ThemeAsset assigned."); return; }
            if (hudPrefab == null || trayPrefab == null) { Debug.LogError("Bootstrap: HUD/Tray prefab not assigned — run Tools ▸ Connect & Chain ▸ Setup Project."); return; }

            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0.5f;
            Field field = Field.ForAspect(aspect, out float ortho);

            Camera cam = SetupCamera(theme, ortho);
            var art = new Art(spriteBank);

            var worldRoot = new GameObject("WorldRoot").transform;
            BuildBackground(worldRoot, theme, ortho, aspect);
            BuildGrid(worldRoot, theme, field);

            var dotsRoot = Child("Dots", worldRoot);
            var threatsRoot = Child("Threats", worldRoot);
            var chain = ChainView.Create(worldRoot, art, theme);
            var fx = Fx.Create(worldRoot, art);

            Transform canvas = BuildCanvas();
            EnsureEventSystem();

            var hud = Instantiate(hudPrefab, canvas).GetComponent<Hud>();
            var tray = Instantiate(trayPrefab, canvas).GetComponent<Tray>();

            var rng = new DeterministicRandom((uint)Environment.TickCount);
            var sim = new Simulation(cfg, field.Layout, rng);
            var input = new PointerInput(cam, field);
            tray.Init(cam, field, sim);

            var runner = new GameObject("GameRunner").AddComponent<GameRunner>();
            runner.Init(sim, field, art, theme, cfg, cam, dotsRoot, threatsRoot, chain, fx, hud, tray, input);
        }

        ThemeAsset PickTheme(string key)
        {
            if (themes == null || themes.Length == 0) return null;
            foreach (var t in themes) if (t != null && t.key == key) return t;
            return themes[0];
        }

        static Transform Child(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        Camera SetupCamera(ThemeAsset theme, float ortho)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                if (FindObjectOfType<AudioListener>() == null) go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = ortho;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.bgBot;
            return cam;
        }

        void BuildBackground(Transform parent, ThemeAsset theme, float ortho, float aspect)
        {
            var tex = ArtGen.Gradient(theme.bgTop, theme.bgBot);
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height);
            var sr = ViewUtil.Sprite(parent, "Background", spr, Color.white, Layers.Background, 0);
            Vector2 bs = spr.bounds.size;
            float w = 2f * ortho * aspect + 2f, h = 2f * ortho + 2f;
            sr.transform.localScale = new Vector3(w / bs.x, h / bs.y, 1f);
        }

        void BuildGrid(Transform parent, ThemeAsset theme, Field field)
        {
            var spr = ArtGen.GridCell(theme.grid);
            var sr = ViewUtil.Sprite(parent, "Grid", spr, Color.white, Layers.Grid, 0);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(field.Cols, field.Rows);
        }

        Transform BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080f, 1920f);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
