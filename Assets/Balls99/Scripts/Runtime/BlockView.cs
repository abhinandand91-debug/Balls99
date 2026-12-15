using Balls99.Core;
using TMPro;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>
    /// The number on a block. The puck itself is drawn instanced by <see cref="BoardView"/>; this pooled view only
    /// holds the label (all labels share one material, so URP dynamic batching merges them) and its hit pop.
    /// </summary>
    public sealed class BlockView : CellView
    {
        [SerializeField] TextMeshPro label;

        const float PunchDuration = 0.14f;
        Vector3 _scale;
        float _punch;

        public override CellKind Kind => CellKind.Block;

        //--------- Unity Methods ------
        void Awake()
        {
            _scale = label.transform.localScale;
            enabled = false;
        }

        void Update()
        {
            _punch -= Time.deltaTime;
            if (_punch <= 0f)
            {
                label.transform.localScale = _scale;
                enabled = false;
                return;
            }
            float punchProgress = _punch / PunchDuration;
            label.transform.localScale = _scale * (1f + 0.18f * Mathf.Sin(punchProgress * Mathf.PI));
        }

        //--------- Unity Methods ------
        public override void Bind(in Cell cell, TierLook look)
        {
            _punch = 0f;
            label.transform.localScale = _scale;
            SetHp(cell.hp);
            enabled = false;
        }

        public void SetHp(int hp) => label.SetText("{0}", hp);

        public void Punch()
        {
            _punch = PunchDuration;
            enabled = true;
        }
    }
}
