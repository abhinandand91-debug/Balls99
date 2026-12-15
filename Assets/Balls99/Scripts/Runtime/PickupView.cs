using Balls99.Core;
using UnityEngine;

namespace Balls99.Runtime
{
    public sealed class PickupView : CellView
    {
        [SerializeField] CellKind kind = CellKind.BallPickup;
        [SerializeField] Transform spin;
        [SerializeField] Transform pulse;
        [SerializeField] float spinSpeed = 120f;

        float _phase;

        public override CellKind Kind => kind;

        //--------- Unity Methods ------
        void Update()
        {
            _phase += Time.deltaTime;
            // spin in the screen plane so the star reads the same in the flat and tilted views
            if (spin != null)
            {
                spin.rotation = CameraRig.Facing * Quaternion.Euler(0f, 0f, _phase * spinSpeed);
            }

            if (pulse != null)
            {
                pulse.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(_phase * 6f));
            }
        }

        //--------- Unity Methods ------
        public override void Bind(in Cell cell, TierLook look) => _phase = Random.value * 6.28f;
    }
}
