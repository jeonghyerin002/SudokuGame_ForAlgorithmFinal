using UnityEngine;
using System.Text;

namespace SudokuGame
{
    public sealed class SudokuSolverTest : MonoBehaviour
    {
        [TextArea(9, 12)]
        [SerializeField]
        private string puzzleText =
            "530070000\n" +
            "600195000\n" +
            "098000060\n" +
            "800060003\n" +
            "400803001\n" +
            "700020006\n" +
            "060000280\n" +
            "000419005\n" +
            "000080079";

        [SerializeField] private int printStepCount = 30;   // 콘솔에 출력할 탐색 단계 수

        private void Start()
        {
            SudokuPuzzle puzzle;
            try
            {
                puzzle = SudokuPuzzle.FromString(puzzleText);
            }
            catch (System.FormatException e)
            {
                Debug.LogError($"문제 형식 오류: {e.Message}");
                return;
            }

            Debug.Log($"[문제] 빈칸 {puzzle.EmptyCount}개\n{puzzle}");

            ISudokuSolver solver = new SudokuSolver(recordSteps: true);
            SudokuSolveResult result = solver.Solve(puzzle);

            if (result.isSolved)
            {
                Debug.Log($"[정답] Search 호출 {result.searchCount}회, 기록 단계 {result.steps.Count}개\n" +
                          SudokuPuzzle.ToBoardString(result.solution));
            }
            else
            {
                Debug.LogWarning($"[실패] {result.steps[result.steps.Count - 1].message}");
            }

            StringBuilder sb = new StringBuilder($"[탐색 과정 앞 {printStepCount}단계]\n");
            for (int i = 0; i < result.steps.Count && i < printStepCount; i++)
            {
                sb.AppendLine(result.steps[i].ToString());
            }
            Debug.Log(sb.ToString());
        }
    }
}
