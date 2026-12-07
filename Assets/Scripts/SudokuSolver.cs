using System.Collections.Generic;

namespace SudokuGame
{
    //백트래킹으로 스도쿠를 푸는 알고리즘
    //  Solve      : 상태 초기화 -> Search(0) 호출 -> 결과 반환
    //  Search     : depth번째 빈칸에 1~9를 차례로 시도
    //  CanChoose  : 행/열/박스 HashSet으로 중복 검사
    //  Choose     : 숫자를 넣고 HashSet에 등록
    //  Cancel     : 숫자를 빼고 HashSet에서 제거
    public class SudokuSolver : ISudokuSolver
    {
        private SudokuPuzzle puzzle;
        readonly int[] grid = new int[SudokuPuzzle.cellCount];

        //탐색할 빈칸의 id 목록.
        private readonly List<int> emptyCells = new List<int>();
        private readonly HashSet<int>[] rowSets = CreateSets();
        private readonly HashSet<int>[] colSets = CreateSets();
        private readonly HashSet<int>[] boxSets = CreateSets();

        private readonly List<SudokuSearchStep> steps = new List<SudokuSearchStep>();

        private readonly bool recordSteps;
        private readonly bool recordRejects;
        private readonly int searchLimit;
        private int searchCount;
        private bool aborted;


        public SudokuSolver(bool recordSteps = true, int searchLimit = 1000000, bool recordRejects = true)
        {
            this.recordSteps = recordSteps;
            this.searchLimit = searchLimit;
        }

        public SudokuSolveResult Solve(SudokuPuzzle targetPuzzle)
        {
            //선택 상태를 초기화.
            puzzle = targetPuzzle;
            emptyCells.Clear();
            steps.Clear();
            searchCount = 0;
            aborted = false;
            for (int i = 0; i < SudokuPuzzle.size; i++)
            {
                rowSets[i].Clear();
                colSets[i].Clear();
                boxSets[i].Clear();
            }

            // 문제에 주어진 숫자를 HashSet에 등록하고, 빈칸 목록을 모음.
            for (int cellId = 0; cellId < SudokuPuzzle.cellCount; cellId++)
            {
                int value = puzzle.GetValue(cellId);
                grid[cellId] = value;

                if (value == 0)
                {
                    emptyCells.Add(cellId);
                    continue;
                }

                // 예외 처리: 문제 자체에 중복 숫자가 있으면 탐색할 필요 없이 실패
                if (!CanChoose(cellId, value, out string reason))
                {
                    AddStep(SudokuSearchAction.Failed, cellId, value, 0, $"문제에 오류가 있습니다. {reason}");
                    return CreateResult(false);
                }
                Register(cellId, value);
            }

            //Search(0)을 호출
            bool solved = Search(0);

            if (!solved)
            {
                string message = aborted
                    ? $"탐색 횟수가 {searchLimit}회를 넘어 중단했습니다."
                    : "가능한 숫자 조합을 찾지 못했습니다.";
                AddStep(SudokuSearchAction.Failed, -1, 0, 0, message);
            }

            //탐색 단계와 정답을 반환
            return CreateResult(solved);
        }

        private bool Search(int depth)
        {
            searchCount++;
            if (searchLimit > 0 && searchCount > searchLimit)
            {
                aborted = true;
                return false;
            }

            //재귀 종료 조건 - 모든 빈칸을 채웠다면 성공
            if (depth == emptyCells.Count)
            {
                AddStep(SudokuSearchAction.Solved, -1, 0, depth, "모든 칸을 채웠습니다. 스도쿠 완성!");
                return true;
            }

            int cellId = emptyCells[depth];

            for (int num = 1; num <= SudokuPuzzle.size; num++)
            {
                //사용할 수 없는 숫자는 넣지 않고 다음 후보로 넘김
                if (!CanChoose(cellId, num, out string rejectReason))
                {
                    AddStep(SudokuSearchAction.Reject, cellId, num, depth, rejectReason);
                    continue;
                }

                //후보를 선택하고 다음 깊이를 호출
                Choose(cellId, num, depth);

                if (Search(depth + 1))
                {
                    return true;
                }

                if (aborted) return false;

                // 실패하면 선택을 정확히 취소하고 다른 후보를 시도
                Cancel(cellId, num, depth);
            }

            return false;
        }

        // 이 칸에 숫자를 넣을 수 있는지 검사. 플레이어 입력 검사에도 동일
        private bool CanChoose(int cellId, int num, out string reason)
        {
            int row = cellId / SudokuPuzzle.size;
            int col = cellId % SudokuPuzzle.size;

            if (rowSets[row].Contains(num))
            {
                reason = $"({row + 1},{col + 1}) {num}: {row + 1}행에 이미 {num}이(가) 있습니다.";
                return false;
            }

            if (colSets[col].Contains(num))
            {
                reason = $"({row + 1},{col + 1}) {num}: {col + 1}열에 이미 {num}이(가) 있습니다.";
                return false;
            }

            if (boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Contains(num))
            {
                reason = $"({row + 1},{col + 1}) {num}: 같은 3x3 박스에 이미 {num}이(가) 있습니다.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        private void Choose(int cellId, int num, int depth)
        {
            Register(cellId, num);
            AddStep(SudokuSearchAction.Choose, cellId, num, depth,
                $"빈칸 {depth + 1}번 ({cellId / 9 + 1},{cellId % 9 + 1})에 {num}을(를) 넣었습니다.");
        }

        private void Cancel(int cellId, int num, int depth)
        {
            Unregister(cellId, num);
            AddStep(SudokuSearchAction.Backtrack, cellId, num, depth,
                $"({cellId / 9 + 1},{cellId % 9 + 1})의 {num}(으)로는 풀 수 없어서 되돌아갑니다.");
        }

        private void Register(int cellId, int num)
        {
            int row = cellId / SudokuPuzzle.size;
            int col = cellId % SudokuPuzzle.size;
            grid[cellId] = num;
            rowSets[row].Add(num);
            colSets[col].Add(num);
            boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Add(num);
        }

        private void Unregister(int cellId, int num)
        {
            int row = cellId / SudokuPuzzle.size;
            int col = cellId % SudokuPuzzle.size;
            grid[cellId] = 0;
            rowSets[row].Remove(num);
            colSets[col].Remove(num);
            boxSets[SudokuPuzzle.GetBoxIndex(row, col)].Remove(num);
        }

        private void AddStep(SudokuSearchAction action, int cellId, int num, int depth, string message)
        {
            // 실패 결과는 기록 옵션과 상관없이 남겨서 원인 확인
            if (!recordRejects && action != SudokuSearchAction.Reject) return;
            steps.Add(new SudokuSearchStep(action, cellId, num, depth, message));
        }

        private SudokuSolveResult CreateResult(bool solved)
        {
            return new SudokuSolveResult(
                new List<SudokuSearchStep>(steps),
                solved ? new List<int>(grid) : new List<int>(),
                searchCount);
        }

        private static HashSet<int>[] CreateSets()
        {
            HashSet<int>[] sets = new HashSet<int>[SudokuPuzzle.size];
            for (int i = 0; i < sets.Length; i++)
            {
                sets[i] = new HashSet<int>();
            }
            return sets;
        }
    }
}
