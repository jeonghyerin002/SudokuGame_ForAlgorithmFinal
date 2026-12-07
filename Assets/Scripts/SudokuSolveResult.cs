using System.Collections.Generic;

namespace SudokuGame
{
    public sealed class SudokuSolveResult
    {
        public IReadOnlyList<SudokuSearchStep> steps { get; }

        //정답칸. 풀지 못했다면 길이 0
        public IReadOnlyList<int> solution { get; }
        public int searchCount { get; }
        public bool isSolved => solution.Count == SudokuPuzzle.cellCount;

        public SudokuSolveResult(List<SudokuSearchStep> steps_, List<int> solution_, int searchCount_)
        {
            steps = steps_;
            solution = solution_;
            searchCount = searchCount_;

        }
        //힌트용
        public int GetAnswer(int row, int col)
        {
            if (!isSolved) return 0;
            return solution[SudokuPuzzle.toCellId(row, col)];
        }
    }
}
