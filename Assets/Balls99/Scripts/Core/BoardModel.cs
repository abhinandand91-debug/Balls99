using System;

namespace Balls99.Core
{
    public enum CellKind : byte { Empty, Block, BallPickup, Star }

    public struct Cell
    {
        public CellKind kind;
        public int hp;

        public static Cell Block(int hp) => new Cell { kind = CellKind.Block, hp = hp };
        public static Cell Of(CellKind kind) => new Cell { kind = kind };
        public bool IsEmpty => kind == CellKind.Empty;
    }

    public struct ShiftResult
    {
        /// <summary>Ball pickups pushed past the launch line (they count as collected).</summary>
        public int ballsCollected;
        public int starsLost;
    }

    /// <summary>Row-major grid of cells. Row 0 is the top, row Rows-1 sits just above the launch line.</summary>
    public sealed class BoardModel
    {
        public readonly int Rows;
        public readonly int Columns;
        readonly Cell[] _cells;

        public BoardModel(int rows, int columns)
        {
            Rows = rows;
            Columns = columns;
            _cells = new Cell[rows * columns];
        }

        public ref Cell this[int row, int col] => ref _cells[row * Columns + col];

        public bool InBounds(int row, int col) => (uint)row < (uint)Rows && (uint)col < (uint)Columns;

        public void Clear() => Array.Clear(_cells, 0, _cells.Length);

        public void SetRow(int row, Cell[] cells)
        {
            if (cells.Length != Columns)
            {
                throw new ArgumentException("Row length must equal column count", nameof(cells));
            }

            Array.Copy(cells, 0, _cells, row * Columns, Columns);
        }

        public void ClearRow(int row) => Array.Clear(_cells, row * Columns, Columns);

        public bool HasBlockInRow(int row)
        {
            int start = row * Columns;
            for (int index = start; index < start + Columns; index++)
            {
                if (_cells[index].kind == CellKind.Block)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the next shift would push a block across the launch line.</summary>
        public bool WillCrossLine => HasBlockInRow(Rows - 1);

        public int CountBlocks()
        {
            int count = 0;
            for (int cellIndex = 0; cellIndex < _cells.Length; cellIndex++)
            {
                if (_cells[cellIndex].kind == CellKind.Block)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Moves every row down by one and empties row 0. Pickups in the last row are resolved.</summary>
        public ShiftResult ShiftDown()
        {
            var result = new ShiftResult();
            int last = (Rows - 1) * Columns;
            for (int index = last; index < last + Columns; index++)
            {
                if (_cells[index].kind == CellKind.BallPickup)
                {
                    result.ballsCollected++;
                }
                else if (_cells[index].kind == CellKind.Star)
                {
                    result.starsLost++;
                }
            }
            Array.Copy(_cells, 0, _cells, Columns, last);
            Array.Clear(_cells, 0, Columns);
            return result;
        }
    }
}
