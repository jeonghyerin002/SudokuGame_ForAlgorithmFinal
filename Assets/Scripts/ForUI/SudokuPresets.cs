using System.Collections.Generic;

namespace SudokuGame
{
    /// <summary>
    /// 난이도별 문제 목록입니다. 모든 문제는 해가 하나뿐인지 확인했습니다.
    /// (나중에 SudokuGenerator를 만들면 랜덤 생성 문제로 바꿀 수 있습니다.)
    ///
    /// 3강 Dictionary: Key = 난이도, Value = 그 난이도의 문제 문자열 배열
    /// </summary>
    public static class SudokuPresets
    {
        private static readonly Dictionary<SudokuDifficulty, string[]> puzzlesByDifficulty =
            new Dictionary<SudokuDifficulty, string[]>
            {
                {
                    SudokuDifficulty.Easy, new[]
                    {
                        "530070000600195000098000060800060003400803001700020006060000280000419005000080079",
                        "003020600900305001001806400008102900700000008006708200002609500800203009005010300"
                    }
                },
                {
                    SudokuDifficulty.Normal, new[]
                    {
                        "200080300060070084030500209000105408000000000402706000301007040720040060004010003",
                        "000000907000420180000705026100904000050000040000507009920108000034059000507000000"
                    }
                },
                {
                    SudokuDifficulty.Hard, new[]
                    {
                        "800000000003600000070090200050007000000045700000100030001000068008500010090000400",
                        "000075400000000008080190000300001060000000034000068170204000603900000020530200000"
                    }
                }
            };

        private static readonly Dictionary<SudokuDifficulty, string> displayNames =
            new Dictionary<SudokuDifficulty, string>
            {
                { SudokuDifficulty.Easy, "쉬움" },
                { SudokuDifficulty.Normal, "보통" },
                { SudokuDifficulty.Hard, "어려움" }
            };

        public static int GetCount(SudokuDifficulty difficulty)
        {
            return puzzlesByDifficulty.TryGetValue(difficulty, out string[] puzzles) ? puzzles.Length : 0;
        }

        public static SudokuPuzzle GetPuzzle(SudokuDifficulty difficulty, int index)
        {
            if (!puzzlesByDifficulty.TryGetValue(difficulty, out string[] puzzles) || puzzles.Length == 0)
                throw new KeyNotFoundException($"{difficulty} 난이도의 문제가 없습니다.");

            return SudokuPuzzle.FromString(puzzles[index % puzzles.Length]);
        }

        public static string GetDisplayName(SudokuDifficulty difficulty)
        {
            return displayNames.TryGetValue(difficulty, out string name) ? name : difficulty.ToString();
        }
    }
}
