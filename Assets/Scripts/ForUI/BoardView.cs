using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SudokuGame
{
    /// <summary>
    /// 9x9 판 전체를 그립니다.
    /// 3강 Dictionary: Key = 칸 id(row * 9 + col), Value = 그 칸의 CellView
    /// → 칸 id만 알면 TryGetValue로 화면의 칸을 바로 찾을 수 있습니다.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float CellSize = 84f;
        private const float ThinGap = 2f;    // 칸 사이 얇은 선
        private const float ThickGap = 6f;   // 3x3 박스 사이 굵은 선

        /// <summary>판 전체의 한 변 길이 (굵은 선 4개 + 칸 9개 + 얇은 선 6개)</summary>
        public const float BoardPixelSize = ThickGap * 4 + CellSize * SudokuPuzzle.size + ThinGap * 6;

        // 칸 색
        private static readonly Color CellNormal = Color.white;
        private static readonly Color CellRelated = SudokuUIFactory.Rgb(226, 235, 246);     // 같은 행/열/박스
        private static readonly Color CellSameNumber = SudokuUIFactory.Rgb(196, 214, 240);  // 같은 숫자
        private static readonly Color CellSelected = SudokuUIFactory.Rgb(150, 188, 238);    // 선택한 칸
        private static readonly Color CellConflict = SudokuUIFactory.Rgb(245, 150, 150);    // 충돌한 칸
        private static readonly Color ReplayChoose = SudokuUIFactory.Rgb(196, 238, 196);    // 자동 풀이: 넣기
        private static readonly Color ReplayBacktrack = SudokuUIFactory.Rgb(250, 208, 160); // 자동 풀이: 되돌리기

        // 글자 색
        private static readonly Color TextFixed = SudokuUIFactory.Rgb(30, 30, 30);
        private static readonly Color TextPlayer = SudokuUIFactory.Rgb(40, 90, 200);
        private static readonly Color TextHint = SudokuUIFactory.Rgb(30, 150, 80);
        private static readonly Color TextReplay = SudokuUIFactory.Rgb(130, 60, 170);

        private readonly Dictionary<int, CellView> cellViews = new Dictionary<int, CellView>();

        public void Build(Font font, Action<int> onCellClicked)
        {
            cellViews.Clear();

            for (int cellId = 0; cellId < SudokuPuzzle.cellCount; cellId++)
            {
                int row = cellId / SudokuPuzzle.size;
                int col = cellId % SudokuPuzzle.size;
                Vector2 position = new Vector2(GetCenterOffset(col), -GetCenterOffset(row));

                CellView view = CellView.Create(transform, cellId, font, CellSize, position, onCellClicked);
                cellViews.Add(cellId, view);
            }
        }

        /// <summary>
        /// 판의 현재 상태를 화면에 반영합니다.
        /// 색 우선순위: 충돌 > 선택 > 같은 숫자 > 같은 행/열/박스 > 기본
        /// </summary>
        public void Refresh(SudokuBoard board, int selectedCellId, int conflictCellId)
        {
            int selectedValue = selectedCellId >= 0 ? board.GetValue(selectedCellId) : 0;

            foreach (KeyValuePair<int, CellView> pair in cellViews)
            {
                int cellId = pair.Key;
                int value = board.GetValue(cellId);

                Color background = CellNormal;
                if (selectedCellId >= 0 && SudokuBoard.IsRelated(cellId, selectedCellId)) background = CellRelated;
                if (selectedValue != 0 && value == selectedValue) background = CellSameNumber;
                if (cellId == selectedCellId) background = CellSelected;
                if (cellId == conflictCellId) background = CellConflict;

                Color textColor;
                FontStyle fontStyle = FontStyle.Normal;
                if (board.IsFixed(cellId))
                {
                    textColor = TextFixed;
                    fontStyle = FontStyle.Bold;
                }
                else if (board.IsHinted(cellId))
                {
                    textColor = TextHint;
                }
                else
                {
                    textColor = TextPlayer;
                }

                pair.Value.SetView(value, textColor, fontStyle, background);
            }
        }

        /// <summary>자동 풀이 재생: 숫자를 넣은 단계(Choose)를 표시합니다.</summary>
        public void ShowReplayChoose(int cellId, int num)
        {
            if (cellViews.TryGetValue(cellId, out CellView view))
                view.SetView(num, TextReplay, FontStyle.Normal, ReplayChoose);
        }

        /// <summary>자동 풀이 재생: 숫자를 취소한 단계(Backtrack)를 표시합니다.</summary>
        public void ShowReplayBacktrack(int cellId)
        {
            if (cellViews.TryGetValue(cellId, out CellView view))
                view.SetView(0, TextReplay, FontStyle.Normal, ReplayBacktrack);
        }

        /// <summary>자동 풀이 재생: 지나간 칸의 배경을 원래대로 돌립니다. (숫자는 유지)</summary>
        public void ClearReplayHighlight(int cellId)
        {
            if (cellViews.TryGetValue(cellId, out CellView view))
                view.SetBackground(CellNormal);
        }

        // col(또는 row)번째 칸의 중심이 판 중심에서 얼마나 떨어져 있는지 계산합니다.
        private static float GetCenterOffset(int index)
        {
            float start = ThickGap
                          + index * (CellSize + ThinGap)
                          + (index / SudokuPuzzle.boxSize) * (ThickGap - ThinGap);
            return start + CellSize * 0.5f - BoardPixelSize * 0.5f;
        }
    }
}
