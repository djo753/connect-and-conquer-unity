using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CC.View.Editor
{
    /// <summary>
    /// One-shot project wiring that is unsafe to hand-author as raw YAML (plan: "Setup
    /// Project"). Imports TMP essentials, creates the sorting layers, bakes the 3 ThemeAssets
    /// + GameConfigAsset (palettes straight from themes.js / main.js), and builds + saves
    /// Game.unity with a Bootstrap wired to those assets. Idempotent: re-running reuses
    /// existing assets so scene references stay stable.
    /// </summary>
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Game/Settings";
        const string ThemesDir = "Assets/Game/Settings/Themes";
        const string ScenesDir = "Assets/Game/Scenes";
        const string ScenePath = "Assets/Game/Scenes/Game.unity";
        const string ArtDir = "Assets/Game/Art";
        const string BankPath = SettingsDir + "/SpriteBank.asset";

        [MenuItem("Tools/Connect & Chain/Setup Project")]
        public static void SetupProject()
        {
            ImportTMPEssentials();
            EnsureSortingLayers(Layers.Ordered);
            EnsureFolders();

            var bloom = CreateBloom();
            var tide = CreateTide();
            var glow = CreateGlow();
            var cfg = CreateConfig();
            var bank = BakeSprites();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(); // sprite assets must be imported before the prefabs reference them

            var hudPrefab = UiPrefabBuilder.BuildHud(bank, bloom);
            var trayPrefab = UiPrefabBuilder.BuildTray(bank, bloom);
            AssetDatabase.SaveAssets();

            BuildScene(new[] { bloom, tide, glow }, cfg, bank, hudPrefab, trayPrefab);
            AddSceneToBuild();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Connect & Chain] Setup complete — sprites, themes, config, sorting layers, prefabs, " + ScenePath);
        }

        // ---- TMP ---------------------------------------------------------------------
        static void ImportTMPEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
        }

        // ---- sorting layers ----------------------------------------------------------
        static void EnsureSortingLayers(string[] names)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("m_SortingLayers");
            if (layers == null) return;

            foreach (var name in names)
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name)
                    { exists = true; break; }
                if (exists) continue;

                layers.InsertArrayElementAtIndex(layers.arraySize);
                var e = layers.GetArrayElementAtIndex(layers.arraySize - 1);
                e.FindPropertyRelative("name").stringValue = name;
                e.FindPropertyRelative("uniqueID").intValue = StableId(name);
                var locked = e.FindPropertyRelative("locked");
                if (locked != null) locked.boolValue = false;
            }
            so.ApplyModifiedProperties();
        }

        static int StableId(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s) h = h * 31 + c;
                return h & 0x7fffffff; // positive, nonzero (Default keeps 0)
            }
        }

        // ---- folders -----------------------------------------------------------------
        static void EnsureFolders()
        {
            EnsureFolder("Assets/Game", "Settings");
            EnsureFolder(SettingsDir, "Themes");
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game", "Art");
            EnsureFolder("Assets/Game", "Prefabs");
        }

        // ---- sprite baking -----------------------------------------------------------
        static SpriteBank BakeSprites()
        {
            var bank = LoadOrCreate<SpriteBank>(BankPath);
            bank.circle = BakeOne("cc_circle", ArtGen.CircleTex());
            bank.ring = BakeOne("cc_ring", ArtGen.RingTex());
            bank.star = BakeOne("cc_star", ArtGen.StarTex());
            bank.mouth = BakeOne("cc_mouth", ArtGen.MouthTex());
            bank.square = BakeOne("cc_square", ArtGen.WhiteTex(8));
            EditorUtility.SetDirty(bank);
            return bank;
        }

        static Sprite BakeOne(string name, Texture2D tex)
        {
            string path = ArtDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = tex.width;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        // ---- assets ------------------------------------------------------------------
        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
            }
            return a;
        }

        static ThemeAsset CreateBloom()
        {
            var t = LoadOrCreate<ThemeAsset>(ThemesDir + "/Bloom.asset");
            t.key = "bloom"; t.label = "Bloom · garden"; t.dotStyle = DotStyle.Sprout;
            t.starfield = false; t.dark = false;
            t.bgTop = Hex("#bfe9ff"); t.bgBot = Hex("#d8f3c9"); t.grid = Rgba(255, 255, 255, 0.40f);
            t.dotBody = Hex("#67C266"); t.dotBodyDark = Hex("#3f9a46"); t.dotShine = Hex("#a8e6a0");
            t.dotEye = Hex("#143b18"); t.leaf = Hex("#56b85a");
            t.threatBody = Hex("#FF4F8B"); t.threatBodyDark = Hex("#D62E72"); t.threatEye = Hex("#3a0f24");
            t.reward = Hex("#FFD24C"); t.rewardDark = Hex("#ffae00"); t.rewardCore = Hex("#7a4a00");
            t.lineGlow = Hex("#3f9a46"); t.lineCore = Hex("#bdf4a8");
            t.pip = Hex("#FFD24C"); t.pipEmpty = Rgba(255, 255, 255, 0.45f);
            t.flash = Rgba(255, 255, 255, 0.55f);
            t.threatParticles = new[] { Hex("#FF4F8B"), Hex("#ff9ec4"), Hex("#FFD24C"), Color.white };
            t.plantParticles = new[] { Hex("#67C266"), Hex("#a8e6a0"), Hex("#FFD24C") };
            t.hudInk = Hex("#2f6b3a"); t.hudInkSoft = Rgba(47, 107, 58, 0.6f);
            t.panelBg = Rgba(255, 255, 255, 0.82f); t.panelBorder = Rgba(47, 107, 58, 0.18f);
            EditorUtility.SetDirty(t);
            return t;
        }

        static ThemeAsset CreateTide()
        {
            var t = LoadOrCreate<ThemeAsset>(ThemesDir + "/Tide.asset");
            t.key = "tide"; t.label = "Tide · reef"; t.dotStyle = DotStyle.Pearl;
            t.starfield = false; t.dark = true;
            t.bgTop = Hex("#3fd6e6"); t.bgBot = Hex("#0a5965"); t.grid = Rgba(255, 255, 255, 0.18f);
            t.dotBody = Hex("#cdf3f9"); t.dotBodyDark = Hex("#7fc9d6"); t.dotShine = Hex("#ffffff");
            t.dotEye = Hex("#0e6e7e"); t.leaf = Hex("#bdf6ff");
            t.threatBody = Hex("#9A5BF0"); t.threatBodyDark = Hex("#6A33C4"); t.threatEye = Hex("#26104a");
            t.reward = Hex("#FF8A5B"); t.rewardDark = Hex("#e06636"); t.rewardCore = Hex("#ffe08a");
            t.lineGlow = Hex("#0a4d59"); t.lineCore = Hex("#bdf6ff");
            t.pip = Hex("#bdf6ff"); t.pipEmpty = Rgba(255, 255, 255, 0.35f);
            t.flash = Rgba(189, 246, 255, 0.5f);
            t.threatParticles = new[] { Hex("#9A5BF0"), Hex("#bdf6ff"), Hex("#FF8A5B"), Color.white };
            t.plantParticles = new[] { Hex("#bdf6ff"), Hex("#cdf3f9"), Hex("#FF8A5B") };
            t.hudInk = Hex("#eafbff"); t.hudInkSoft = Rgba(234, 251, 255, 0.65f);
            t.panelBg = Rgba(8, 70, 80, 0.55f); t.panelBorder = Rgba(255, 255, 255, 0.18f);
            EditorUtility.SetDirty(t);
            return t;
        }

        static ThemeAsset CreateGlow()
        {
            var t = LoadOrCreate<ThemeAsset>(ThemesDir + "/Glow.asset");
            t.key = "glow"; t.label = "Glow · cosmos"; t.dotStyle = DotStyle.Star;
            t.starfield = true; t.dark = true;
            t.bgTop = Hex("#2a1a6b"); t.bgBot = Hex("#120a2c"); t.grid = Rgba(255, 255, 255, 0.08f);
            t.dotBody = Hex("#FFE14C"); t.dotBodyDark = Hex("#e0b41f"); t.dotShine = Hex("#fff7cf");
            t.dotEye = Hex("#7a4a00"); t.leaf = Hex("#38E1FF");
            t.threatBody = Hex("#C026A3"); t.threatBodyDark = Hex("#6a1b66"); t.threatEye = Hex("#2a0a26");
            t.reward = Hex("#FF54C8"); t.rewardDark = Hex("#c0249b"); t.rewardCore = Hex("#ffffff");
            t.lineGlow = Hex("#38E1FF"); t.lineCore = Hex("#dffaff");
            t.pip = Hex("#38E1FF"); t.pipEmpty = Rgba(255, 255, 255, 0.22f);
            t.flash = Rgba(120, 225, 255, 0.5f);
            t.threatParticles = new[] { Hex("#C026A3"), Hex("#FF54C8"), Hex("#B6FF4C"), Hex("#38E1FF") };
            t.plantParticles = new[] { Hex("#FFE14C"), Hex("#38E1FF"), Hex("#fff7cf") };
            t.hudInk = Hex("#dffaff"); t.hudInkSoft = Rgba(223, 250, 255, 0.6f);
            t.panelBg = Rgba(26, 17, 69, 0.62f); t.panelBorder = Rgba(120, 90, 224, 0.4f);
            EditorUtility.SetDirty(t);
            return t;
        }

        static GameConfigAsset CreateConfig()
        {
            var c = LoadOrCreate<GameConfigAsset>(SettingsDir + "/GameConfig.asset");
            // defaults already match main.js CONFIG/TWEAK_DEFAULTS; ensure the start theme.
            c.startTheme = "bloom";
            EditorUtility.SetDirty(c);
            return c;
        }

        // ---- scene -------------------------------------------------------------------
        static void BuildScene(ThemeAsset[] themes, GameConfigAsset cfg, SpriteBank bank,
            GameObject hudPrefab, GameObject trayPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var go = new GameObject("Bootstrap");
            var boot = go.AddComponent<Bootstrap>();
            boot.themes = themes;
            boot.configAsset = cfg;
            boot.spriteBank = bank;
            boot.hudPrefab = hudPrefab;
            boot.trayPrefab = trayPrefab;
            EditorUtility.SetDirty(boot);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static void AddSceneToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---- color helpers -----------------------------------------------------------
        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        static Color Rgba(int r, int g, int b, float a) => new Color(r / 255f, g / 255f, b / 255f, a);
    }
}
