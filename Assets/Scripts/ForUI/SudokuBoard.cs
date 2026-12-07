using System;
using System.Collections.Generic;

namespace SudokuGame
{
    /// <summary>
    /// 플레이어가 게임 중에 숫자를 넣고 지우는 판입니다.
    /// (SudokuSolver는 탐색 전용, SudokuBoard는 플레이 전용으로 역할을 나눴습니다.)
    ///
    /// 3강 Dictionary & Hash 적용:
    ///  - rowSets / colSets / boxSets : 행·열·박스마다 사용 중인 숫자 (HashSet)
    ///  - numberCounts                : 숫자 → 판에 놓인 개수 (Dictionary), 숫자 패드의 "남은 개수" 표시용
    ///
    /// 규칙에 맞지 않는 숫자는 판에 들어가지 않습니다. (3강 Register가 중복 Key를 거부한 것과 같은 방식)
    /// 그래서 81칸이 모두 채워지면 항상 올바른 정답입니다.
    /// </summary>
    public sealed class SudokuBoard
    {
        private const int Size = SudokuPuzzle.size;

        private readonly int[] values = new int[SudokuPuzzle.cellCount];
        private readonly bool[] fixedCells = new bool[SudokuPuzzle.cellCount];
        private readonly bool[] hintedCells = new bool[SudokuPuzzle.cellCount];

        private readonly HashSet<int>[] rowSets = CreateSets();
        private readonly HashSet<int>[] colSets = CreateSets();
        private readonly HashSet<int>[] boxSets = CreateSets();
        private readonly Dictionary<int, int> numberCounts = new Dictionary<int, int>();

        public int FilledCount { get; private set; }
        public bool IsComplete => FilledCount == SudokuPuzzle.cellCount;

        public SudokuBoard(SudokuPuzzle puzzle)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));

            for (int cellId = 0; cellId < SudokuPuzzle.cellCount; cellId++)
            {
                int value = puzzle.GetValue(cellId);
                if (value == 0) continue;

                if (!CanPlace(cellId, value, out string reason, out _))
                    throw new ArgumentException($"문제에 오류가 있습니다. {reason}");

                Register(cellId, value);
                fixedCells[cellId] = true;
            }
        }

        public int GetValue(int cellId) => values[cellId];
        public bool IsFixed(int cellId) => fixedCells[cellId];
        public bool IsHinted(int cellId) => hintedCells[cellId];
        public bool IsEmpty(int cellId) => values[cellId] == 0;

        /// <summary>이 숫자를 앞으로 몇 개 더 놓을 수 있는지 (9 - 판에 놓인 개수)</summary>
        public int GetRemainingCount(int num)
        {
            return numberCounts.TryGetValue(num, out int count) ? Size - count : Size;
        }

        /// <summary>
        /// 이 칸에 숫자를 넣을 수 있는지 검사합니다.
        /// 넣을 수 없으면 이유와, 충돌한 칸의 id(화면에 빨갛게 표시할 칸)를 돌려줍니다.
        /// </summary>
        public bool CanPlace(int cellId, int num, out string reason, out int conflictCellId)
        {
            int row = cellId / Size;
            int col = cellId % Size;
            conflictCellId = -1;

            if (values[cellId] == num)
            {
                reason = string.Empty;
                return true;
            }

            if (rowSets[row].Contains(num))
            {
                conflictCellId = FindCell(cellId, num, sameRow: true, sameCol: false);
                reason = $"{row + 1}행에 이미 {num}이(가) 있습니다.";
                return false;
            }

            if (colSets[col].Contains(num))
            {
                conflictCellId = FindCell(cellId, num, sameRow: false, sameCol: true);
                reason = $"{col + 1}열에 이미 {num}이(가) 있습니다.";
                return false;
            }

            if (boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Contains(num))
            {
                conflictCellId = FindCell(cellId, num, sameRow: false, sameCol: false);
                reason = $"같은 3x3 박스에 이미 {num}이(가) 있습니다.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>
        /// 숫자를 넣습니다. 규칙에 맞지 않으면 넣지 않고 false를 돌려줍니다.
        /// 이미 다른 숫자가 있는 칸이면 기존 숫자를 지우고 바꿉니다.
        /// </summary>
        public bool TryPlace(int cellId, int num, bool isHint, out string reason, out int conflictCellId)
        {
            if (fixedCells[cellId])
            {
                reason = "처음부터 주어진 숫자는 바꿀 수 없습니다.";
                conflictCellId = -1;
                return false;
            }

            if (num < 1 || num > Size)
            {
                reason = $"{num}은(는) 넣을 수 없는 숫자입니다.";
                conflictCellId = -1;
                return false;
            }

            if (!CanPlace(cellId, num, out reason, out conflictCellId))
                return false;

            if (values[cellId] != 0)
                Unregister(cellId, values[cellId]);

            Register(cellId, num);
            hintedCells[cellId] = isHint;
            return true;
        }

        /// <summary>플레이어가 넣은 숫자를 지웁니다. 주어진 칸이나 빈칸이면 false입니다.</summary>
        public bool Erase(int cellId)
        {
            if (fixedCells[cellId] || values[cellId] == 0) return false;

            Unregister(cellId, values[cellId]);
            hintedCells[cellId] = false;
            return true;
        }

        /// <summary>현재 판을 풀이기에 넘길 문제로 바꿉니다. (힌트, 자동 풀이용)</summary>
        public SudokuPuzzle ToPuzzle()
        {
            return SudokuPuzzle.FromValues(values);
        }

        public int FindFirstEmpty()
        {
            for (int cellId = 0; cellId < SudokuPuzzle.cellCount; cellId++)
            {
                if (values[cellId] == 0) return cellId;
            }
            return -1;
        }

        /// <summary>두 칸이 같은 행, 열, 박스 중 하나에 속하는지 (선택 칸 주변 강조 표시용)</summary>
        public static bool IsRelated(int cellA, int cellB)
        {
            int rowA = cellA / Size, colA = cellA % Size;
            int rowB = cellB / Size, colB = cellB % Size;
            return rowA == rowB
                || colA == colB
                || SudokuPuzzle.GetBoxIndex(rowA, colA) == SudokuPuzzle.GetBoxIndex(rowB, colB);
        }

        private void Register(int cellId, int num)
        {
            int row = cellId / Size;
            int col = cellId % Size;
            values[cellId] = num;
            rowSets[row].Add(num);
            colSets[col].Add(num);
            boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Add(num);

            numberCounts.TryGetValue(num, out int count);
            numberCounts[num] = count + 1;
            FilledCount++;
        }

        private void Unregister(int cellId, int num)
        {
            int row = cellId / Size;
            int col = cellId % Size;
            values[cellId] = 0;
            rowSets[row].Remove(num);
            colSets[col].Remove(num);
            boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Remove(num);

            numberCounts[num]--;
            FilledCount--;
        }

        // 충돌한 숫자가 실제로 어느 칸에 있는지 찾습니다. (HashSet은 "있다/없다"만 알려주므로)
        private int FindCell(int cellId, int num, bool sameRow, bool sameCol)
        {
            int row = cellId / Size;
            int col = cellId % Size;
            int box = SudokuPuzzle.GetBoxIndex(row, col);

            for (int other = 0; other < SudokuPuzzle.cellCount; other++)
            {
                if (other == cellId || values[other] != num) continue;

                int otherRow = other / Size;
                int otherCol = other % Size;

                if (sameRow && otherRow == row) return other;
                if (sameCol && otherCol == col) return other;
                if (!sameRow && !sameCol && SudokuPuzzle.GetBoxIndex(otherRow, otherCol) == box) return other;
            }
            return -1;
        }

        private static HashSet<int>[] CreateSets()
        {
            HashSet<int>[] sets = new HashSet<int>[Size];
            for (int i = 0; i < sets.Length; i++)
            {
                sets[i] = new HashSet<int>();
            }
            return sets;
        }
    }
}
