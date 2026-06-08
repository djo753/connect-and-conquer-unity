using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CC.View.Editor
{
    /// <summary>
    /// Authors the editable HUD.prefab and Tray.prefab from code (run once by ProjectSetup),
    /// wiring each piece into the Hud/Tray component's serialized references. After this, the
    /// prefabs are normal assets — open them and drag things around; the runtime components
    /// only push values into them. Uses the baked SpriteBank sprites so they render in-Editor.
    /// </summary>
    public static class UiPrefabBuilder
    {
        const string PrefabDir = "Assets/Game/Prefabs";

        public static GameObject BuildHud(SpriteBank bank, ThemeAsset theme)
        {
            var root = new GameObject("HUD", typeof(RectTransform));
            ViewUtil.Stretch(root.transform, 0, 0, 0, 0);
            var hud = root.AddComponent<Hud>();

            var flash = ViewUtil.UIImage(root.transform, "Flash", bank.square, new Color(1, 1, 1, 0));
            ViewUtil.Stretch(flash, 0, 0, 0, 0); flash.raycastTarget = false;
            var freeze = ViewUtil.UIImage(root.transform, "Freeze", bank.square, new Color(0.59f, 0.86f, 1f, 0.10f));
            ViewUtil.Stretch(freeze, 0, 0, 0, 0); freeze.raycastTarget = false; freeze.gameObject.SetActive(false);

            var timeText = Pill(root.transform, bank, theme, "TimePill", new Vector2(0, 1), new Vector2(24, -24), new Vector2(220, 84), "5:00");
            var chainText = Pill(root.transform, bank, theme, "ChainPill", new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(240, 84), "0/2");

            var livesPill = ViewUtil.UIImage(root.transform, "LivesPill", bank.square, theme.panelBg);
            ViewUtil.Anchor(livesPill, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-24, -24), new Vector2(360, 84));
            var lives = new Image[9];
            for (int i = 0; i < lives.Length; i++)
            {
                var h = ViewUtil.UIImage(livesPill.transform, "Life" + i, bank.circle, new Color(1f, 0.31f, 0.40f));
                ViewUtil.Anchor(h, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18 - i * 38, 0), new Vector2(30, 30));
                h.raycastTarget = false;
                lives[i] = h;
            }

            var startOv = Panel(root.transform, bank, "StartOverlay", out var sContent);
            Txt(sContent, "Mark", "C&C", 110, theme.hudInk, TextAlignmentOptions.Center);
            var sTitle = Txt(sContent, "Title", "Connect & Chain", 64, theme.hudInk, TextAlignmentOptions.Center); sTitle.fontStyle = FontStyles.Bold;
            Txt(sContent, "Sub", "Prune the threats before they burst.\nSurvive five minutes.", 34, theme.hudInkSoft, TextAlignmentOptions.Center);
            Txt(sContent, "How",
                "• Press & hold a buddy, drag to chain more, release to fire.\n" +
                "• Your line slices threats it crosses. Close a loop or hit your cap to auto-fire.\n" +
                "• Drag a seed to plant; drop a power-up onto a buddy to arm it.",
                28, theme.hudInkSoft, TextAlignmentOptions.Center);
            var playBtn = Btn(sContent, bank, theme, "PlayBtn", "Play  >");
            VerticalStack(sContent, 28);

            var endOv = Panel(root.transform, bank, "EndOverlay", out var eContent);
            var endMark = Txt(eContent, "Mark", "WIN", 96, theme.hudInk, TextAlignmentOptions.Center);
            var endTitle = Txt(eContent, "Title", "You held it!", 60, theme.hudInk, TextAlignmentOptions.Center); endTitle.fontStyle = FontStyles.Bold;
            var endSub = Txt(eContent, "Sub", "The garden made it through.", 32, theme.hudInkSoft, TextAlignmentOptions.Center);
            var statTime = Txt(eContent, "StatTime", "Survived  5:00", 40, theme.hudInk, TextAlignmentOptions.Center);
            var statChain = Txt(eContent, "StatChain", "Max chain  2", 40, theme.hudInk, TextAlignmentOptions.Center);
            var againBtn = Btn(eContent, bank, theme, "AgainBtn", "Play again");
            VerticalStack(eContent, 24);
            endOv.SetActive(false);

            hud.timeText = timeText; hud.chainText = chainText; hud.lives = lives;
            hud.flash = flash; hud.freeze = freeze;
            hud.startOverlay = startOv; hud.endOverlay = endOv;
            hud.endMark = endMark; hud.endTitle = endTitle; hud.endSub = endSub;
            hud.statTime = statTime; hud.statChain = statChain;
            hud.playButton = playBtn; hud.againButton = againBtn;

            return Save(root, "HUD");
        }

        public static GameObject BuildTray(SpriteBank bank, ThemeAsset theme)
        {
            var root = new GameObject("Tray", typeof(RectTransform));
            ViewUtil.Stretch(root.transform, 0, 0, 0, 0);
            var tray = root.AddComponent<Tray>();

            var bar = ViewUtil.UIImage(root.transform, "TrayBar", bank.square, theme.panelBg);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(0.5f, 0);
            brt.offsetMin = new Vector2(16, 16); brt.offsetMax = new Vector2(-16, 246);

            var seedLbl = Txt(bar.transform, "SeedLbl", "Seeds", 26, theme.hudInk, TextAlignmentOptions.Left);
            ViewUtil.Anchor(seedLbl, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -12), new Vector2(160, 32));

            var seed = ViewUtil.UIImage(bar.transform, "SeedChip", bank.circle, theme.reward);
            ViewUtil.Anchor(seed, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, -10), new Vector2(132, 132));
            seed.raycastTarget = true;
            seed.gameObject.AddComponent<TrayChip>();
            var seedCount = Txt(seed.transform, "Count", "0", 56, new Color(0.32f, 0.2f, 0f), TextAlignmentOptions.Center);
            ViewUtil.Stretch(seedCount, 0, 0, 0, 0); seedCount.fontStyle = FontStyles.Bold;

            var puHint = Txt(bar.transform, "PuHint", "Power-ups · drag onto a buddy", 24, theme.hudInkSoft, TextAlignmentOptions.Left);
            var hrt = (RectTransform)puHint.transform;
            hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(1, 1); hrt.pivot = new Vector2(0, 1);
            hrt.offsetMin = new Vector2(212, -44); hrt.offsetMax = new Vector2(-8, -12);

            var rowGo = ViewUtil.UINode("PuRow", bar.transform);
            var rrt = (RectTransform)rowGo.transform;
            rrt.anchorMin = new Vector2(0, 0); rrt.anchorMax = new Vector2(1, 1);
            rrt.offsetMin = new Vector2(208, 20); rrt.offsetMax = new Vector2(-8, -58);
            var hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft; hlg.spacing = 12;
            hlg.childControlWidth = false; hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

            // power-up chip template (cloned at runtime per held power-up)
            var tmpl = ViewUtil.UIImage(root.transform, "ChipTemplate", bank.square, Color.white);
            ((RectTransform)tmpl.transform).sizeDelta = new Vector2(150, 120);
            tmpl.raycastTarget = true;
            tmpl.gameObject.AddComponent<TrayChip>();
            var tg = Txt(tmpl.transform, "Glyph", "*", 40, Color.white, TextAlignmentOptions.Center); tg.fontStyle = FontStyles.Bold;
            ViewUtil.Anchor(tg, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(140, 56));
            var tl = Txt(tmpl.transform, "Label", "Blast", 26, Color.white, TextAlignmentOptions.Center);
            ViewUtil.Anchor(tl, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(150, 34));
            tmpl.gameObject.SetActive(false);

            var ghost = ViewUtil.UIImage(root.transform, "DragGhost", bank.circle, theme.reward);
            ViewUtil.Anchor(ghost, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            ghost.raycastTarget = false;
            var ghostLbl = Txt(ghost.transform, "GhostLbl", "", 44, Color.white, TextAlignmentOptions.Center);
            ViewUtil.Stretch(ghostLbl, 0, 0, 0, 0); ghostLbl.fontStyle = FontStyles.Bold;
            ghost.gameObject.SetActive(false);

            tray.seedChip = seed; tray.seedCount = seedCount;
            tray.puRow = (RectTransform)rowGo.transform; tray.puHint = puHint;
            tray.chipTemplate = tmpl; tray.dragGhost = ghost; tray.ghostLabel = ghostLbl;

            return Save(root, "Tray");
        }

        // ---- layout helpers ----------------------------------------------------------
        static TextMeshProUGUI Txt(Transform p, string name, string text, float size, Color c, TextAlignmentOptions al)
        {
            var t = ViewUtil.UIText(p, name, text, size, c, al);
            t.font = TMP_Settings.defaultFontAsset; // pin so the prefab serializes a font ref
            t.enableWordWrapping = true;
            return t;
        }

        static TextMeshProUGUI Pill(Transform p, SpriteBank bank, ThemeAsset theme, string name,
            Vector2 anchor, Vector2 pos, Vector2 size, string text)
        {
            var pill = ViewUtil.UIImage(p, name, bank.square, theme.panelBg);
            ViewUtil.Anchor(pill, anchor, anchor, new Vector2(anchor.x, 1f), pos, size);
            var t = Txt(pill.transform, "Val", text, 42, theme.hudInk, TextAlignmentOptions.Center);
            ViewUtil.Stretch(t, 12, 12, 8, 8); t.fontStyle = FontStyles.Bold;
            return t;
        }

        static GameObject Panel(Transform p, SpriteBank bank, string name, out Transform content)
        {
            var panel = ViewUtil.UIImage(p, name, bank.square, new Color(0, 0, 0, 0.55f));
            ViewUtil.Stretch(panel, 0, 0, 0, 0); panel.raycastTarget = true;
            content = ViewUtil.UINode("Content", panel.transform).transform;
            ViewUtil.Anchor(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 1200));
            return panel.gameObject;
        }

        static Button Btn(Transform p, SpriteBank bank, ThemeAsset theme, string name, string label)
        {
            var im = ViewUtil.UIImage(p, name, bank.square, theme.dotBody);
            ((RectTransform)im.transform).sizeDelta = new Vector2(420, 96);
            var btn = im.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            var t = Txt(im.transform, "Label", label, 40, Color.white, TextAlignmentOptions.Center);
            ViewUtil.Stretch(t, 0, 0, 0, 0); t.fontStyle = FontStyles.Bold;
            return btn;
        }

        static void VerticalStack(Transform content, float gap)
        {
            float y = 520f;
            foreach (RectTransform child in content)
            {
                child.anchorMin = child.anchorMax = new Vector2(0.5f, 0.5f);
                child.pivot = new Vector2(0.5f, 1f);
                float h = child.sizeDelta.y > 1f ? child.sizeDelta.y : 90f;
                child.anchoredPosition = new Vector2(0f, y);
                y -= h + gap;
            }
        }

        static GameObject Save(GameObject root, string name)
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Game", "Prefabs");
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
