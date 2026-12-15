using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>Turns a world label or sprite to face the camera. Re-applied only when the view changes, never per frame.</summary>
    public sealed class CameraFacing : MonoBehaviour
    {
        //--------- Unity Methods ------
        void OnEnable()
        {
            Apply();
            CameraRig.ViewChanged += Apply;
        }

        void OnDisable()
        {
            CameraRig.ViewChanged -= Apply;
        }

        //--------- Unity Methods ------
        void Apply() => transform.rotation = CameraRig.Facing;
    }
}
