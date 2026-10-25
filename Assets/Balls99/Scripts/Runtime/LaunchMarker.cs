using TMPro;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>"● N" counter under the launch line. Shows the balls left to fire while shooting.</summary>
    public sealed class LaunchMarker : MonoBehaviour
    {
        [SerializeField] TextMeshPro label;
        [SerializeField] float followSpeed = 30f;

        float _targetX;
        int _shown = -1;

        public void SetCount(int count)
        {
            if (count == _shown) return;
            _shown = count;
            gameObject.SetActive(count > 0);
            if (count > 0) label.SetText("{0}", count);
        }

        public void SetX(float x, bool snap)
        {
            _targetX = x;
            if (snap) transform.localPosition = new Vector3(x, transform.localPosition.y, transform.localPosition.z);
        }

        void Update()
        {
            var p = transform.localPosition;
            if (p.x == _targetX) return;
            p.x = Mathf.MoveTowards(p.x, _targetX, followSpeed * Time.deltaTime);
            transform.localPosition = p;
        }
    }
}
