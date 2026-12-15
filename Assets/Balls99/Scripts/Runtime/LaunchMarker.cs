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

        //--------- Unity Methods ------
        void Update()
        {
            var position = transform.localPosition;
            if (position.x == _targetX)
            {
                return;
            }

            position.x = Mathf.MoveTowards(position.x, _targetX, followSpeed * Time.deltaTime);
            transform.localPosition = position;
        }

        //--------- Unity Methods ------
        public void SetCount(int count)
        {
            if (count == _shown)
            {
                return;
            }

            _shown = count;
            gameObject.SetActive(count > 0);
            if (count > 0)
            {
                label.SetText("{0}", count);
            }
        }

        public void SetX(float xPosition, bool snap)
        {
            _targetX = xPosition;
            if (snap)
            {
                transform.localPosition = new Vector3(xPosition, transform.localPosition.y, transform.localPosition.z);
            }
        }
    }
}
