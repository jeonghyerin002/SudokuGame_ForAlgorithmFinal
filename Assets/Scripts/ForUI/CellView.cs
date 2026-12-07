using System;
using UnityEngine;
using UnityEngine.UI;

namespace SudokuGame
{
    /// <summary>
    /// 스도쿠 칸 하나의 화면 표시를 담당합니다.
    /// 숫자와 색만 바꾸고, 게임 규칙은 알지 못합니다. (규칙은 SudokuBoard, 판단은 GameManager)
    /// </summary>
    public sealed class CellView : MonoBehaviour
    {
        private Image background;
        private Text label;

        public int CellId { get; private set; }

        public static CellView Create(Transform parent, int cellId, Font font, float size, Vector2 position,
            Action<int> onClick)
        {
            int row = cellId / SudokuPuzzle.size;
            int col = cellId % SudokuPuzzle.size;

            Image image = SudokuUIFactory.CreateImage(parent, $"Cell_{row}_{col}", position,
                new Vector2(size, size), Color.white);

            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;   // 칸 색은 BoardView가 직접 정합니다.
            SudokuUIFactory.DisableKeyboardNavigation(button);

            Text text = SudokuUIFactory.CreateText(image.transform, "Number", string.Empty, font,
                Mathf.RoundToInt(size * 0.55f), Color.black, Vector2.zero, new Vector2(size, size));

            CellView view = image.gameObject.AddComponent<CellView>();
            view.background = image;
            view.label = text;
            view.CellId = cellId;

            button.onClick.AddListener(() => onClick(cellId));
            return view;
        }

        /// <param name="value">표시할 숫자. 0이면 빈칸</param>
        public void SetView(int value, Color textColor, FontStyle fontStyle, Color backgroundColor)
        {
            label.text = value == 0 ? string.Empty : value.ToString();
            label.color = textColor;
            label.fontStyle = fontStyle;
            background.color = backgroundColor;
        }

        public void SetBackground(Color backgroundColor)
        {
            background.color = backgroundColor;
        }
    }
}
