namespace SudokuGame
{
    public interface ISudokuSolver
    {
        SudokuSolveResult Solve(SudokuPuzzle puzzle);
    }
}