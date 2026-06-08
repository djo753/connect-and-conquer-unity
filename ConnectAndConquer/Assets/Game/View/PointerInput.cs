using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// Unifies editor mouse + device touch via the New Input System's Pointer.current,
    /// projects the screen point through the ortho camera to the play field, and exposes
    /// edge flags. GameRunner maps these onto the sim's pointer intents. (engine.js pointer
    /// handlers :185-222.) activeInputHandler=1 — never touch legacy Input.*.
    /// </summary>
    public sealed class PointerInput
    {
        readonly Camera _cam;
        readonly Field _field;

        public Vector3 World;
        public Vec2 Cell;
        public bool Down, Pressed, Released, OverUI;

        public PointerInput(Camera cam, Field field) { _cam = cam; _field = field; }

        public void Poll()
        {
            Pressed = Released = false;
            var p = Pointer.current;
            if (p == null) { if (Down) { Released = true; Down = false; } return; }

            Vector2 screen = p.position.ReadValue();
            float depth = -_cam.transform.position.z; // camera at z<0, field at z=0
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            w.z = 0f;
            World = w;
            Cell = _field.WorldToCell(w);

            OverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            bool nowDown = p.press.isPressed;
            if (nowDown && !Down) Pressed = true;
            if (!nowDown && Down) Released = true;
            Down = nowDown;
        }
    }
}
