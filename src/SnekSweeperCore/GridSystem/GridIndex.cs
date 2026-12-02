namespace SnekSweeperCore.GridSystem;

public readonly record struct GridIndex(int I, int J);

public readonly record struct GridSize(int Rows, int Columns);

public static class GridIndexExtensions
{
    extension(GridIndex gridIndex)
    {
        public static GridIndex Zero => new(0, 0);
        
        public bool IsWithin(GridSize size)
        {
            var (i, j) = gridIndex;
            var (rows, columns) = size;
            return i >= 0 && i < rows && j >= 0 && j < columns;
        }

        /// <summary>相对移动一步的算术，越界与否由调用方决定（相对定位用 <see cref="ClampedTo"/> 钳制）。</summary>
        public GridIndex MovedBy((int deltaI, int deltaJ) delta)
        {
            var (i, j) = gridIndex;
            var (deltaI, deltaJ) = delta;
            return new GridIndex(i + deltaI, j + deltaJ);
        }

        /// <summary>钳到网格内。相对定位撞墙时停在边缘格，不是错误。</summary>
        public GridIndex ClampedTo(GridSize size)
        {
            var (i, j) = gridIndex;
            var (rows, columns) = size;
            return new GridIndex(Math.Clamp(i, 0, rows - 1), Math.Clamp(j, 0, columns - 1));
        }

        public IEnumerable<GridIndex> GetNeighborIndicesWithin(GridSize gridSize) => NeighborOffsets.Select(offset =>
        {
            var (i, j) = gridIndex;
            var (offsetI, offsetJ) = offset;
            return new GridIndex(i + offsetI, j + offsetJ);
        }).Where(neighborIndex => neighborIndex.IsWithin(gridSize));
    }

    extension(GridSize size)
    {
        /// <summary>正中间那格。奇数尺寸落在正中，偶数尺寸落在偏右下的一格。</summary>
        public GridIndex Center
        {
            get
            {
                var (rows, columns) = size;
                return new GridIndex(rows / 2, columns / 2);
            }
        }
    }

    static readonly (int offsetI, int offsetJ)[] NeighborOffsets =
    [
        (-1, -1),
        (0, -1),
        (1, -1),
        (-1, 0),
        (1, 0),
        (-1, 1),
        (0, 1),
        (1, 1),
    ];
}
