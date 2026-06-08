using UnityEngine;
using UnityEngine.EventSystems;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// A draggable tray chip (a seed or a held power-up). Uses UGUI drag events (fed by the
    /// InputSystemUIInputModule), so a drag that starts here is owned by the EventSystem and
    /// never starts a chain — GameRunner gates chain-start on IsPointerOverGameObject().
    /// On release it hands the screen point to the Tray, which maps it to the field and calls
    /// TryPlant / TryArm (engine.js startCarry/dropCarry :318-351).
    /// </summary>
    public sealed class TrayChip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Tray tray;
        public bool isSeed;
        public PowerUpType type;

        public void OnBeginDrag(PointerEventData e) => tray.BeginCarry(this, e.position);
        public void OnDrag(PointerEventData e) => tray.MoveGhost(e.position);
        public void OnEndDrag(PointerEventData e) => tray.EndCarry(this, e.position);
    }
}
