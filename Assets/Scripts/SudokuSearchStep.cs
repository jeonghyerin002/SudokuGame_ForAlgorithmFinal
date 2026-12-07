namespace SudokuGame
{
    //풀이 과정을 화면에 재생할 때 이 기록을 순서대로 사용.
    public class SudokuSearchStep
    {
        public SudokuSearchAction action { get; }
        public int cellId { get; }
        public int number { get; }
        public int depth { get; }
        public string message { get; }

        public int row => cellId < 0 ? -1 : cellId / SudokuPuzzle.size;
        public int col => cellId < 0 ? -1 : cellId % SudokuPuzzle.size;

        public SudokuSearchStep(SudokuSearchAction action_, int cellId_, int number_, int depth_, string message_)
        {
            action = action_;
            cellId = cellId_;
            number = number_;
            depth = depth_;
            message = message_;
        }
        public override string ToString()
        {
            return $"[{action}] dp = {depth} {message}";
        }
    }
}