using System;

namespace Balls99.Core
{
    [Serializable]
    public sealed class RowRules
    {
        public int minBlocks = 1;
        public int maxBlocksAtStart = 3;
        [UnityEngine.Tooltip("Every N levels the max block count per row grows by one.")]
        public int levelsPerExtraBlock = 6;
        public int doubleHpFromLevel = 6;
        [UnityEngine.Range(0f, 1f)] public float doubleHpChance = 0.25f;
        [UnityEngine.Range(0f, 1f)] public float starChance = 0.3f;
    }

    /// <summary>Builds new top rows. Each row has exactly one +1 ball pickup, some blocks worth the level and maybe a star.</summary>
    public sealed class RowGenerator
    {
        readonly RowRules _rules;
        readonly Random _rng;
        int[] _order = Array.Empty<int>();

        public RowGenerator(RowRules rules, int seed)
        {
            _rules = rules;
            _rng = new Random(seed);
        }

        public void Generate(int level, Cell[] row)
        {
            int cols = row.Length;
            Array.Clear(row, 0, cols);
            if (_order.Length != cols)
            {
                _order = new int[cols];
            }

            for (int column = 0; column < cols; column++)
            {
                _order[column] = column;
            }

            Shuffle(_order);

            int next = 0;
            row[_order[next++]] = Cell.Of(CellKind.BallPickup);

            int max = Math.Min(cols - 1, _rules.maxBlocksAtStart + level / Math.Max(1, _rules.levelsPerExtraBlock));
            int min = Math.Min(_rules.minBlocks, max);
            // max of two rolls biases rows towards being fuller, like the original
            int count = Math.Max(_rng.Next(min, max + 1), _rng.Next(min, max + 1));
            for (int index = 0; index < count; index++)
            {
                int hp = level;
                if (level >= _rules.doubleHpFromLevel && _rng.NextDouble() < _rules.doubleHpChance)
                {
                    hp *= 2;
                }

                row[_order[next++]] = Cell.Block(hp);
            }

            if (next < cols && _rng.NextDouble() < _rules.starChance)
            {
                row[_order[next]] = Cell.Of(CellKind.Star);
            }
        }

        void Shuffle(int[] values)
        {
            for (int index = values.Length - 1; index > 0; index--)
            {
                int swapIndex = _rng.Next(index + 1);
                (values[index], values[swapIndex]) = (values[swapIndex], values[index]);
            }
        }
    }
}
