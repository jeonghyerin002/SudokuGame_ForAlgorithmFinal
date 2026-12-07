using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SudokuGame
{
    /// <summary>
    /// 키보드 입력을 받아 GameManager에 전달합니다. (마우스 클릭은 각 버튼이 직접 처리)
    ///  - 1~9 (숫자키, 키패드) : 숫자 입력
    ///  - Backspace / Delete / 0 : 지우기
    ///  - 방향키 : 선택 칸 이동
    /// 프로젝트 설정이 새 Input System이든 기존 Input Manager든 동작하도록 둘 다 지원합니다.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public sealed class InputController : MonoBehaviour
    {
        private GameManager gameManager;

#if ENABLE_INPUT_SYSTEM
        private static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private static readonly Key[] NumpadKeys =
        {
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5,
            Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };
#endif

        private void Awake()
        {
            gameManager = GetComponent<GameManager>();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            for (int i = 0; i < DigitKeys.Length; i++)
            {
                if (keyboard[DigitKeys[i]].wasPressedThisFrame || keyboard[NumpadKeys[i]].wasPressedThisFrame)
                {
                    gameManager.InputNumber(i + 1);
                    return;
                }
            }

            if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame
                || keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame)
            {
                gameManager.EraseSelected();
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame) gameManager.MoveSelection(-1, 0);
            else if (keyboard.downArrowKey.wasPressedThisFrame) gameManager.MoveSelection(1, 0);
            else if (keyboard.leftArrowKey.wasPressedThisFrame) gameManager.MoveSelection(0, -1);
            else if (keyboard.rightArrowKey.wasPressedThisFrame) gameManager.MoveSelection(0, 1);
#else
            for (int i = 0; i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    gameManager.InputNumber(i + 1);
                    return;
                }
            }

            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)
                || Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
            {
                gameManager.EraseSelected();
                return;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow)) gameManager.MoveSelection(-1, 0);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) gameManager.MoveSelection(1, 0);
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) gameManager.MoveSelection(0, -1);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) gameManager.MoveSelection(0, 1);
#endif
        }
    }
}
