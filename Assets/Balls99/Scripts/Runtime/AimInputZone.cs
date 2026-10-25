using UnityEngine;
using UnityEngine.EventSystems;

namespace Balls99.Runtime
{
    /// <summary>Full-screen transparent UI graphic behind the HUD that feeds pointer events to the aim controller.</summary>
    public sealed class AimInputZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] AimController aim;

        public void OnPointerDown(PointerEventData e) => aim.PointerDown(e.pointerId, e.position);
        public void OnDrag(PointerEventData e) => aim.PointerDrag(e.pointerId, e.position);
        public void OnPointerUp(PointerEventData e) => aim.PointerUp(e.pointerId);
    }
}
