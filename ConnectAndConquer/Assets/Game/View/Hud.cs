using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// HUD logic on the HUD prefab root. Layout lives in HUD.prefab (editable in the Editor);
    /// this only updates values: Time/Chain/Lives pills, full-screen flash + freeze tint, and
    /// the Start/End overlays. Buttons raise <see cref="OnPlay"/> / <see cref="OnReplay"/>.
    /// All references are serialized and wired in the prefab by the editor UiPrefabBuilder.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        [Header("Top bar")]
        public TextMeshProUGUI timeText;
        public TextMeshProUGUI chainText;
        public Image[] lives;

        [Header("Screen FX")]
        public Image flash;
        public Image freeze;

        [Header("Overlays")]
        public GameObject startOverlay;
        public GameObject endOverlay;
        public TextMeshProUGUI endMark, endTitle, endSub, statTime, statChain;

        [Header("Buttons")]
        public Button playButton;
        public Button againButton;

        [NonSerialized] public Action OnPlay, OnReplay;

        static readonly Color HeartFull = new Color(1f, 0.31f, 0.40f);
        static readonly Color HeartEmpty = new Color(1f, 1f, 1f, 0.22f);

        void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(() => OnPlay?.Invoke());
            if (againButton != null) againButton.onClick.AddListener(() => OnReplay?.Invoke());
            if (flash != null) flash.raycastTarget = false;
            if (freeze != null) { freeze.raycastTarget = false; freeze.gameObject.SetActive(false); }
        }

        public void SetTime(float secs)
        {
            int m = Mathf.FloorToInt(secs / 60f), s = Mathf.FloorToInt(secs % 60f);
            timeText.text = m + ":" + s.ToString("00");
        }

        public void SetChain(int now, int max, bool frozen)
        {
            chainText.text = now + "/" + max + (frozen ? "  *" : "");
        }

        public void SetLives(int livesCount)
        {
            if (lives == null) return;
            for (int i = 0; i < lives.Length; i++)
            {
                if (lives[i] == null) continue;
                bool show = i < Mathf.Max(5, livesCount);
                lives[i].gameObject.SetActive(show);
                if (show) lives[i].color = i < livesCount ? HeartFull : HeartEmpty;
            }
        }

        public void SetFlash(Color c, float a) => flash.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));

        public void SetFreeze(bool on)
        {
            if (freeze != null && freeze.gameObject.activeSelf != on) freeze.gameObject.SetActive(on);
        }

        public void ShowStart() { startOverlay.SetActive(true); endOverlay.SetActive(false); }
        public void HideOverlays() { startOverlay.SetActive(false); endOverlay.SetActive(false); }

        public void ShowEnd(bool won, RunStats stats)
        {
            if (endMark != null) endMark.text = won ? "WIN" : "OUT";
            if (endTitle != null) endTitle.text = won ? "You held it!" : "Overwhelmed!";
            if (endSub != null) endSub.text = won
                ? "You kept the board alive for the full run."
                : "Too many threats burst. Plant earlier, chain bigger.";
            int m = Mathf.FloorToInt(stats.Elapsed / 60f), s = Mathf.FloorToInt(stats.Elapsed % 60f);
            if (statTime != null) statTime.text = "Survived  " + m + ":" + s.ToString("00");
            if (statChain != null) statChain.text = "Max chain  " + stats.MaxChain;
            endOverlay.SetActive(true);
        }
    }
}
