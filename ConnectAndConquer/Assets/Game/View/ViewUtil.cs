using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CC.View
{
    /// <summary>Small spawn helpers shared by the presenters (keeps them terse).</summary>
    public static class ViewUtil
    {
        public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite,
            Color color, string layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            Layers.Apply(sr, layer, order);
            return sr;
        }

        public static void Place(Component c, Vector2 localPos, Vector2 localScale)
        {
            c.transform.localPosition = localPos;
            c.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);
        }

        public static void Place(Component c, Vector2 localPos, float uniform)
        {
            Place(c, localPos, new Vector2(uniform, uniform));
        }

        /// <summary>World-space TMP (floating text / combo words / face mouths if needed).</summary>
        public static TextMeshPro WorldText(Transform parent, string name, string layer, int order,
            float fontSize = 4f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            var mr = tmp.GetComponent<MeshRenderer>();
            if (mr != null) Layers.Apply(mr, layer, order);
            return tmp;
        }

        // ---- UGUI builders (shared by Hud-style screens / Tray) ---------------------
        public static GameObject UINode(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        public static Image UIImage(Transform p, string name, Sprite sprite, Color color)
        {
            var go = UINode(name, p);
            var im = go.AddComponent<Image>();
            im.sprite = sprite; im.color = color; im.type = Image.Type.Simple;
            return im;
        }

        public static TextMeshProUGUI UIText(Transform p, string name, string text, float size,
            Color color, TextAlignmentOptions align)
        {
            var go = UINode(name, p);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        public static RectTransform Anchor(Component c, Vector2 min, Vector2 max, Vector2 pivot,
            Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(Component c, float l, float r, float t, float b)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }
    }
}
