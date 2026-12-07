using NUnit.Framework;
using System;
using System.Drawing;
using System.Text;
using TMPro.EditorUtilities;
namespace SudokuGame
{
    //81칸을 0~80의 칸 id(row * 9 + col)로 관리함. 0은 빈칸
    public class SudokuPuzzle
    {
        public const int size = 9;
        public const int boxSize = 3;
        public const int cellCount = size * size;

        readonly int[] cells = new int[cellCount];
        readonly bool[] fixedCells = new bool[cellCount];

        public static int toCellId(int row, int col) => row * size + col;

        //3*3 박스 번호를 구함.
        public static int GetBoxIndex(int row, int col) => (row / boxSize) * boxSize + (col / boxSize);

        public int GetValue(int row, int col) => cells[toCellId(row, col)];
        public int GetValue(int cellId) => cells[cellId];

        //처음부터 주어진 칸인지 구분 (플레이어 수정 불가)
        public bool isFixed(int cellId) => fixedCells[cellId];

        public int EmptyCount
        {
            get
            {
                int count = 0;
                foreach (int value in cells)
                {
                    if (value == 0) count++;
                }
                return count;
            }
        }
        public static SudokuPuzzle FromValues(System.Collections.Generic.IReadOnlyList<int> values)
        {
            if (values == null ) throw new ArgumentNullException(nameof(values));
            if (values.Count != cellCount) throw new ArgumentException($"칸이 {values.Count}개입니다. 81개여야 합니다.");

            SudokuPuzzle puzzle = new SudokuPuzzle();
            for (int i = 0; i < cellCount; i++)
            {
                int value = values[i];
                if (value < 0 || value > size) throw new ArgumentException($"{i}번 칸의 값 {value}은(는) 0~9가 아닙니다.");

                puzzle.cells[i] = value;
                puzzle.fixedCells[i] = value != 0;
            }
            return puzzle;
        }
        public static SudokuPuzzle FromString(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            SudokuPuzzle puzzle = new SudokuPuzzle();
            int index = 0;

            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch)) continue;

                if (index >= cellCount) throw new FormatException("칸이 81개보다 많습니다.");

                if (ch == '0' || ch == '-')
                {
                    puzzle.cells[index] = 0;
                }
                else if (ch >= '1' && ch <= '9')
                {
                    puzzle.cells[index] = ch - '0';
                    puzzle.fixedCells[index] = true;
                }
                else
                {
                    throw new FormatException($"허용되지 않은 문자'{ch}'가 있습니다.");
                }
                index++;
            }
            if (index != cellCount) throw new FormatException($"칸이 {index}개입니다. 81개여야 합니다.");

            return puzzle;
        }
        public override string ToString()
        {
            return ToBoardString(cells);
        }

        //81칸 배열은 9줄 판 모양 문자열로 바꿈.
        public static string ToBoardString(System.Collections.Generic.IReadOnlyList<int> values)
        {
            StringBuilder sb = new StringBuilder();
            for (int row = 0; row < size; row++)
            {
                if (row > 0 && row % boxSize == 0) sb.AppendLine("------+-------+------");

                for (int col = 0; col < size; col++)
                {
                    if (col > 0 && col % boxSize == 0) sb.Append("| ");
                    int value = values[toCellId(row, col)];
                    sb.Append(value == 0 ? ". " : value.ToString());
                    sb.Append(' ');
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
