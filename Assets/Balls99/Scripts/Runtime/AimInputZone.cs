using UnityEngine;
using UnityEngine.EventSystems;

namespace Balls99.Runtime
{
    /// <summary>Full-screen transparent UI graphic behind the HUD that feeds pointer events to the aim controller.</summary>
    public sealed class AimInputZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] AimController aim;

        public void OnPointerDown(PointerEventData eventData) => aim.PointerDown(eventData.pointerId, eventData.position);
        public void OnDrag(PointerEventData eventData) => aim.PointerDrag(eventData.pointerId, eventData.position);
        public void OnPointerUp(PointerEventData eventData) => aim.PointerUp(eventData.pointerId);
    }
}
