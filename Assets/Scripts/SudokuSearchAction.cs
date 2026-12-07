namespace SudokuGame
{
    public enum SudokuSearchAction
    {
        Choose,     // 빈칸에 숫자를 넣음
        Reject,     // 규칙 위반으로 숫자를 넣지 않고 다음 후보로 넘어감
        Backtrack,  // 넣었던 숫자로는 풀 수 없어서 취소하고 되돌아감
        Solved,     // 모든 빈칸을 채움
        Failed      // 가능한 숫자 조합이 없음
    }
}
