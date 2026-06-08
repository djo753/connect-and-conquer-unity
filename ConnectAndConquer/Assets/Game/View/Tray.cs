using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// Tray logic on the Tray prefab root. Layout lives in Tray.prefab; this updates the seed
    /// count, rebuilds the power-up row by cloning <see cref="chipTemplate"/>, and handles the
    /// drag → field drop (TryPlant / TryArm). References are wired in the prefab; the camera,
    /// field, and sim are injected at runtime via <see cref="Init"/>.
    /// </summary>
    public sealed class Tray : MonoBehaviour
    {
        [Header("Seeds")]
        public Image seedChip;
        public TextMeshProUGUI seedCount;

        [Header("Power-ups")]
        public RectTransform puRow;
        public TextMeshProUGUI puHint;
        public Image chipTemplate;   // disabled template, cloned per held power-up

        [Header("Drag ghost")]
        public Image dragGhost;
        public TextMeshProUGUI ghostLabel;

        Camera _cam;
        Field _field;
        Simulation _sim;
        string _sig = "~";
        int _lastSeeds = -1;

        public void Init(Camera cam, Field field, Simulation sim)
        {
            _cam = cam; _field = field; _sim = sim;

            var tc = seedChip.GetComponent<TrayChip>();
            if (tc == null) tc = seedChip.gameObject.AddComponent<TrayChip>();
            tc.tray = this; tc.isSeed = true;

            if (chipTemplate != null) chipTemplate.gameObject.SetActive(false);

            // ghost floats above all UI; pull it up to the canvas root
            if (dragGhost != null)
            {
                dragGhost.transform.SetParent(transform.root, false);
                dragGhost.transform.SetAsLastSibling();
                dragGhost.raycastTarget = false;
                dragGhost.gameObject.SetActive(false);
            }
        }

        public void Refresh(int seeds, IReadOnlyList<PowerUpType> powerups)
        {
            if (seeds != _lastSeeds) { _lastSeeds = seeds; if (seedCount != null) seedCount.text = seeds.ToString(); }

            var sb = new StringBuilder().Append(seeds).Append('|');
            for (int i = 0; i < powerups.Count; i++) sb.Append((int)powerups[i]).Append(',');
            string sig = sb.ToString();
            if (sig == _sig) return;
            _sig = sig;

            for (int i = puRow.childCount - 1; i >= 0; i--) Destroy(puRow.GetChild(i).gameObject);
            if (puHint != null)
                puHint.text = powerups.Count == 0 ? "— earning more —" : "Power-ups · drag onto a buddy";

            for (int i = 0; i < powerups.Count; i++) MakeChip(powerups[i]);
        }

        void MakeChip(PowerUpType type)
        {
            var go = Instantiate(chipTemplate.gameObject, puRow);
            go.name = "Pu_" + type;
            go.SetActive(true);

            var img = go.GetComponent<Image>();
            if (img != null) img.color = PowerUpVisuals.Color(type);
            var tc = go.GetComponent<TrayChip>();
            if (tc == null) tc = go.AddComponent<TrayChip>();
            tc.tray = this; tc.isSeed = false; tc.type = type;

            SetChildText(go.transform, "Glyph", PowerUpVisuals.Letter(type));
            SetChildText(go.transform, "Label", PowerUpVisuals.Label(type));
        }

        static void SetChildText(Transform parent, string child, string text)
        {
            var t = parent.Find(child);
            if (t != null) { var tmp = t.GetComponent<TextMeshProUGUI>(); if (tmp != null) tmp.text = text; }
        }

        // ---- carry (called by TrayChip drag events) ---------------------------------
        public void BeginCarry(TrayChip chip, Vector2 screen)
        {
            if (chip.isSeed && !_sim.CanCarrySeed()) return;
            if (!chip.isSeed && !_sim.CanCarryPowerup(chip.type)) return;
            dragGhost.color = chip.isSeed ? seedChip.color : PowerUpVisuals.Color(chip.type);
            if (ghostLabel != null) ghostLabel.text = chip.isSeed ? _sim.Seeds.ToString() : PowerUpVisuals.Letter(chip.type);
            dragGhost.gameObject.SetActive(true);
            MoveGhost(screen);
        }

        public void MoveGhost(Vector2 screen)
        {
            if (dragGhost.gameObject.activeSelf) dragGhost.transform.position = new Vector3(screen.x, screen.y, 0f);
        }

        public void EndCarry(TrayChip chip, Vector2 screen)
        {
            dragGhost.gameObject.SetActive(false);
            float depth = -_cam.transform.position.z;
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            w.z = 0f;
            Vec2 cell = _field.WorldToCell(w);
            if (chip.isSeed) _sim.TryPlant(cell);
            else _sim.TryArm(cell, chip.type);
        }
    }
}
