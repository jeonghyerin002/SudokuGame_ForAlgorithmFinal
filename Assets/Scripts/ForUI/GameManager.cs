using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SudokuGame
{
    /// <summary>
    /// 게임 진행을 담당합니다. 빈 GameObject에 이 스크립트 하나만 붙이면
    /// 화면(UI)을 코드로 만들고, InputController와 SolveReplayer도 자동으로 붙입니다.
    ///
    ///  - 숫자 입력 : SudokuBoard.TryPlace (3강 HashSet 중복 검사) → 실패하면 실수 +1
    ///  - 힌트      : SudokuSolver로 현재 판을 풀어 선택 칸의 답을 채움 (7강 백트래킹)
    ///  - 자동 풀이 : SudokuSolver의 steps를 SolveReplayer로 재생
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        private enum GameState
        {
            Playing,
            Replaying,
            Cleared,
            GameOver
        }

        [Header("화면")]
        [Tooltip("비워 두면 Unity 기본 폰트를 씁니다. 한글이 깨지면 한글 폰트(.ttf)를 넣으세요.")]
        [SerializeField] private Font customFont;

        [Header("규칙")]
        [SerializeField] private SudokuDifficulty startDifficulty = SudokuDifficulty.Easy;
        [Min(1)] [SerializeField] private int maxMistakes = 3;
        [Tooltip("틀린 숫자를 넣었을 때 충돌한 칸을 빨갛게 표시하는 시간(초)")]
        [SerializeField] private float conflictHighlightTime = 0.8f;

        [Header("풀이기")]
        [Tooltip("힌트/자동 풀이에서 Search 호출 상한. 너무 오래 걸려 게임이 멈추는 것을 막습니다.")]
        [SerializeField] private int searchLimit = 300000;

        // 레이아웃 (기준 해상도 1920x1080, 화면 중심이 (0,0))
        private static readonly Vector2 BoardPosition = new Vector2(-330f, 10f);
        private const float PanelX = 470f;

        // 색
        private static readonly Color BackgroundColor = SudokuUIFactory.Rgb(238, 240, 244);
        private static readonly Color BoardLineColor = SudokuUIFactory.Rgb(40, 48, 64);
        private static readonly Color DifficultyColor = SudokuUIFactory.Rgb(140, 148, 165);
        private static readonly Color DifficultySelectedColor = SudokuUIFactory.Rgb(60, 100, 185);
        private static readonly Color NumberPadColor = SudokuUIFactory.Rgb(60, 80, 120);
        private static readonly Color ActionColor = SudokuUIFactory.Rgb(95, 105, 125);
        private static readonly Color HintColor = SudokuUIFactory.Rgb(40, 150, 90);
        private static readonly Color AutoSolveColor = SudokuUIFactory.Rgb(130, 70, 170);
        private static readonly Color SkipColor = SudokuUIFactory.Rgb(190, 120, 50);
        private static readonly Color TitleColor = SudokuUIFactory.Rgb(35, 40, 55);
        private static readonly Color InfoTextColor = SudokuUIFactory.Rgb(70, 75, 90);
        private static readonly Color ErrorTextColor = SudokuUIFactory.Rgb(200, 50, 50);
        private static readonly Color SuccessTextColor = SudokuUIFactory.Rgb(30, 140, 70);

        // UI 참조 (3강 Dictionary: 숫자/난이도로 버튼을 바로 찾기)
        private readonly Dictionary<int, Button> numberButtons = new Dictionary<int, Button>();
        private readonly Dictionary<int, Text> numberCountTexts = new Dictionary<int, Text>();
        private readonly Dictionary<SudokuDifficulty, Image> difficultyImages = new Dictionary<SudokuDifficulty, Image>();
        private BoardView boardView;
        private SolveReplayer replayer;
        private Text statusText;
        private Text messageText;
        private Button eraseButton;
        private Button hintButton;
        private Button autoSolveButton;
        private Button skipButton;
        private Font font;

        // 게임 상태
        private readonly System.Random random = new System.Random();
        private SudokuBoard board;
        private GameState state;
        private SudokuDifficulty difficulty;
        private int puzzleIndex = -1;
        private int selectedCellId = -1;
        private int conflictCellId = -1;
        private float conflictEndTime;
        private int mistakes;
        private int hintCount;
        private float elapsedTime;
        private int lastShownSecond = -1;

        private void Awake()
        {
            font = customFont != null ? customFont : SudokuUIFactory.LoadBuiltinFont();
            replayer = GetOrAddComponent<SolveReplayer>();
            GetOrAddComponent<InputController>();
            BuildUI();
        }

        private void Start()
        {
            StartNewGame(startDifficulty);
        }

        private void Update()
        {
            if (state == GameState.Playing)
            {
                elapsedTime += Time.deltaTime;
                if ((int)elapsedTime != lastShownSecond) UpdateStatus();
            }

            if (conflictCellId >= 0 && Time.time >= conflictEndTime)
            {
                conflictCellId = -1;
                if (state != GameState.Replaying) RefreshBoard();
            }
        }

        // ───────────────────────── 게임 진행 ─────────────────────────

        public void StartNewGame(SudokuDifficulty newDifficulty)
        {
            replayer.Stop();

            int count = SudokuPresets.GetCount(newDifficulty);
            int index = random.Next(count);
            // 같은 난이도로 다시 시작하면 방금 한 문제와 다른 문제를 고릅니다.
            if (newDifficulty == difficulty && puzzleIndex >= 0 && count > 1)
                index = (puzzleIndex + 1 + random.Next(count - 1)) % count;

            try
            {
                board = new SudokuBoard(SudokuPresets.GetPuzzle(newDifficulty, index));
            }
            catch (System.Exception e)
            {
                ShowMessage($"문제를 불러오지 못했습니다: {e.Message}", ErrorTextColor);
                if (board == null) state = GameState.GameOver;   // 판이 없으면 입력을 받지 않도록
                return;
            }

            difficulty = newDifficulty;
            puzzleIndex = index;
            state = GameState.Playing;
            selectedCellId = -1;
            conflictCellId = -1;
            mistakes = 0;
            hintCount = 0;
            elapsedTime = 0f;

            ShowMessage("칸을 선택하고 숫자를 입력하세요.", InfoTextColor);
            RefreshAll();
        }

        public void SelectCell(int cellId)
        {
            if (state != GameState.Playing) return;

            selectedCellId = cellId;
            RefreshBoard();
        }

        public void MoveSelection(int rowDelta, int colDelta)
        {
            if (state != GameState.Playing) return;

            if (selectedCellId < 0)
            {
                selectedCellId = 0;
            }
            else
            {
                int size = SudokuPuzzle.size;
                int row = (selectedCellId / size + rowDelta + size) % size;
                int col = (selectedCellId % size + colDelta + size) % size;
                selectedCellId = SudokuPuzzle.toCellId(row, col);
            }
            RefreshBoard();
        }

        public void InputNumber(int num)
        {
            if (state != GameState.Playing) return;

            if (selectedCellId < 0)
            {
                ShowMessage("먼저 칸을 선택하세요.", InfoTextColor);
                return;
            }

            if (board.IsFixed(selectedCellId))
            {
                ShowMessage("처음부터 주어진 숫자는 바꿀 수 없습니다.", InfoTextColor);
                return;
            }

            if (board.GetValue(selectedCellId) == num) return;

            if (!board.TryPlace(selectedCellId, num, false, out string reason, out int conflictId))
            {
                mistakes++;
                conflictCellId = conflictId;
                conflictEndTime = Time.time + conflictHighlightTime;

                if (mistakes >= maxMistakes)
                {
                    state = GameState.GameOver;
                    ShowMessage($"{reason}\n실수 {maxMistakes}번! 게임 오버. '새 게임'을 눌러 다시 시작하세요.", ErrorTextColor);
                }
                else
                {
                    ShowMessage($"{reason} (실수 {mistakes}/{maxMistakes})", ErrorTextColor);
                }

                RefreshAll();
                return;
            }

            ShowMessage(string.Empty, InfoTextColor);
            RefreshAll();
            CheckClear();
        }

        public void EraseSelected()
        {
            if (state != GameState.Playing || selectedCellId < 0) return;

            if (board.IsFixed(selectedCellId))
            {
                ShowMessage("처음부터 주어진 숫자는 지울 수 없습니다.", InfoTextColor);
                return;
            }

            if (board.Erase(selectedCellId)) RefreshAll();
        }

        /// <summary>현재 판을 백트래킹으로 풀어서 선택한 칸(없으면 첫 빈칸)의 답을 채웁니다.</summary>
        public void UseHint()
        {
            if (state != GameState.Playing) return;

            int target = selectedCellId >= 0 && board.IsEmpty(selectedCellId)
                ? selectedCellId
                : board.FindFirstEmpty();
            if (target < 0) return;

            SudokuSolveResult result = new SudokuSolver(recordSteps: false, searchLimit: searchLimit)
                .Solve(board.ToPuzzle());

            if (!result.isSolved)
            {
                ShowMessage(GetUnsolvableMessage(result), ErrorTextColor);
                return;
            }

            int answer = result.solution[target];
            board.TryPlace(target, answer, true, out _, out _);
            hintCount++;
            selectedCellId = target;

            ShowMessage($"힌트: ({target / 9 + 1}행, {target % 9 + 1}열)의 답은 {answer}입니다. " +
                        $"(백트래킹 Search {result.searchCount}회)", SuccessTextColor);
            RefreshAll();
            CheckClear();
        }

        /// <summary>현재 판을 백트래킹으로 풀고, 그 탐색 과정을 화면에 재생합니다.</summary>
        public void StartAutoSolve()
        {
            if (state != GameState.Playing) return;

            SudokuSolveResult result = new SudokuSolver(recordSteps: true, searchLimit: searchLimit, recordRejects: false)
                .Solve(board.ToPuzzle());

            if (!result.isSolved)
            {
                ShowMessage(GetUnsolvableMessage(result), ErrorTextColor);
                return;
            }

            state = GameState.Replaying;
            selectedCellId = -1;
            conflictCellId = -1;
            RefreshAll();

            replayer.Play(result, boardView,
                (shown, total) => ShowMessage(
                    $"자동 풀이 재생 중... {shown} / {total} 단계\n초록: 숫자 넣기   주황: 되돌리기(백트래킹)",
                    InfoTextColor),
                () => OnReplayFinished(result));
        }

        public void SkipReplay()
        {
            if (state == GameState.Replaying) replayer.Skip();
        }

        private void OnReplayFinished(SudokuSolveResult result)
        {
            int backtrackCount = 0;
            foreach (SudokuSearchStep step in result.steps)
            {
                if (step.action == SudokuSearchAction.Backtrack) backtrackCount++;
            }

            for (int cellId = 0; cellId < SudokuPuzzle.cellCount; cellId++)
            {
                if (board.IsEmpty(cellId))
                    board.TryPlace(cellId, result.solution[cellId], true, out _, out _);
            }

            state = GameState.Cleared;
            ShowMessage($"자동 풀이 완료! Search {result.searchCount}회, 되돌리기 {backtrackCount}회",
                SuccessTextColor);
            RefreshAll();
        }

        private void CheckClear()
        {
            if (!board.IsComplete) return;

            state = GameState.Cleared;
            ShowMessage($"클리어! 시간 {FormatTime(elapsedTime)}   실수 {mistakes}회   힌트 {hintCount}회",
                SuccessTextColor);
            RefreshAll();
        }

        private string GetUnsolvableMessage(SudokuSolveResult result)
        {
            if (result.searchCount > searchLimit)
                return "탐색이 너무 오래 걸려 중단했습니다. 숫자를 몇 개 더 채운 뒤 다시 시도하세요.";

            return "지금 판으로는 풀 수 없습니다. 넣은 숫자 중 틀린 것이 있으니 지우고 다시 시도하세요.";
        }

        // ───────────────────────── 화면 갱신 ─────────────────────────

        private void RefreshAll()
        {
            RefreshBoard();
            RefreshButtons();
            UpdateStatus();
        }

        private void RefreshBoard()
        {
            if (board == null) return;
            boardView.Refresh(board, selectedCellId, conflictCellId);
        }

        private void RefreshButtons()
        {
            bool playing = state == GameState.Playing;

            foreach (KeyValuePair<int, Button> pair in numberButtons)
            {
                int remaining = board.GetRemainingCount(pair.Key);
                pair.Value.interactable = playing && remaining > 0;
                numberCountTexts[pair.Key].text = remaining > 0 ? $"남은 {remaining}" : "완료";
            }

            foreach (KeyValuePair<SudokuDifficulty, Image> pair in difficultyImages)
            {
                pair.Value.color = pair.Key == difficulty ? DifficultySelectedColor : DifficultyColor;
            }

            eraseButton.interactable = playing;
            hintButton.interactable = playing;
            autoSolveButton.interactable = playing;
            skipButton.interactable = state == GameState.Replaying;
        }

        private void UpdateStatus()
        {
            lastShownSecond = (int)elapsedTime;
            statusText.text = $"난이도 {SudokuPresets.GetDisplayName(difficulty)}    " +
                              $"실수 {mistakes}/{maxMistakes}    힌트 {hintCount}    " +
                              $"시간 {FormatTime(elapsedTime)}";
        }

        private void ShowMessage(string message, Color color)
        {
            messageText.text = message;
            messageText.color = color;
        }

        private static string FormatTime(float seconds)
        {
            int total = (int)seconds;
            return $"{total / 60:00}:{total % 60:00}";
        }

        // ───────────────────────── UI 생성 ─────────────────────────

        private void BuildUI()
        {
            SudokuUIFactory.EnsureEventSystem();
            Canvas canvas = SudokuUIFactory.CreateCanvas("SudokuCanvas");
            Transform root = canvas.transform;

            SudokuUIFactory.CreateStretchRect(root, "Background").gameObject
                .AddComponent<Image>().color = BackgroundColor;

            // 판: 어두운 배경 위에 흰 칸을 간격을 두고 놓으면 간격이 격자선처럼 보입니다.
            Image boardBackground = SudokuUIFactory.CreateImage(root, "Board", BoardPosition,
                new Vector2(BoardView.BoardPixelSize, BoardView.BoardPixelSize), BoardLineColor);
            boardView = boardBackground.gameObject.AddComponent<BoardView>();
            boardView.Build(font, SelectCell);

            SudokuUIFactory.CreateText(root, "Help",
                "클릭 / 방향키: 칸 선택    1~9: 숫자 입력    Backspace: 지우기",
                font, 22, InfoTextColor,
                new Vector2(BoardPosition.x, BoardPosition.y - BoardView.BoardPixelSize * 0.5f - 40f),
                new Vector2(900f, 40f));

            BuildSidePanel(root);
        }

        private void BuildSidePanel(Transform root)
        {
            SudokuUIFactory.CreateText(root, "Title", "SUDOKU", font, 72, TitleColor,
                new Vector2(PanelX, 430f), new Vector2(600f, 90f)).fontStyle = FontStyle.Bold;
            SudokuUIFactory.CreateText(root, "Subtitle", "Hash로 규칙 검사 · Backtracking으로 풀이", font, 24,
                InfoTextColor, new Vector2(PanelX, 370f), new Vector2(600f, 40f));

            // 난이도 버튼
            SudokuDifficulty[] difficulties = { SudokuDifficulty.Easy, SudokuDifficulty.Normal, SudokuDifficulty.Hard };
            for (int i = 0; i < difficulties.Length; i++)
            {
                SudokuDifficulty target = difficulties[i];
                Button button = SudokuUIFactory.CreateButton(root, $"Difficulty_{target}",
                    SudokuPresets.GetDisplayName(target), font, 28,
                    new Vector2(PanelX + (i - 1) * 175f, 295f), new Vector2(160f, 64f), DifficultyColor,
                    () => StartNewGame(target));
                difficultyImages.Add(target, (Image)button.targetGraphic);
            }

            statusText = SudokuUIFactory.CreateText(root, "Status", string.Empty, font, 26, TitleColor,
                new Vector2(PanelX, 220f), new Vector2(620f, 40f));

            // 숫자 패드 (3x3)
            for (int num = 1; num <= 9; num++)
            {
                int value = num;
                int row = (num - 1) / 3;
                int col = (num - 1) % 3;
                Vector2 position = new Vector2(PanelX + (col - 1) * 135f, 115f - row * 112f);

                Button button = SudokuUIFactory.CreateButton(root, $"Number_{num}", string.Empty, font, 44,
                    position, new Vector2(125f, 102f), NumberPadColor, () => InputNumber(value));

                Text label = button.GetComponentInChildren<Text>();
                label.text = num.ToString();
                label.fontStyle = FontStyle.Bold;
                label.rectTransform.anchoredPosition = new Vector2(0f, 10f);

                Text countText = SudokuUIFactory.CreateText(button.transform, "Remaining", string.Empty, font, 18,
                    new Color(1f, 1f, 1f, 0.8f), new Vector2(0f, -32f), new Vector2(120f, 28f));

                numberButtons.Add(num, button);
                numberCountTexts.Add(num, countText);
            }

            // 기능 버튼
            Vector2 smallButton = new Vector2(125f, 64f);
            eraseButton = SudokuUIFactory.CreateButton(root, "Erase", "지우기", font, 26,
                new Vector2(PanelX - 135f, -235f), smallButton, ActionColor, EraseSelected);
            hintButton = SudokuUIFactory.CreateButton(root, "Hint", "힌트", font, 26,
                new Vector2(PanelX, -235f), smallButton, HintColor, UseHint);
            SudokuUIFactory.CreateButton(root, "NewGame", "새 게임", font, 26,
                new Vector2(PanelX + 135f, -235f), smallButton, ActionColor, () => StartNewGame(difficulty));

            autoSolveButton = SudokuUIFactory.CreateButton(root, "AutoSolve", "자동 풀이 보기", font, 26,
                new Vector2(PanelX - 68f, -312f), new Vector2(260f, 64f), AutoSolveColor, StartAutoSolve);
            skipButton = SudokuUIFactory.CreateButton(root, "Skip", "건너뛰기", font, 26,
                new Vector2(PanelX + 135f, -312f), smallButton, SkipColor, SkipReplay);

            messageText = SudokuUIFactory.CreateText(root, "Message", string.Empty, font, 24, InfoTextColor,
                new Vector2(PanelX, -420f), new Vector2(620f, 110f), TextAnchor.UpperCenter);
        }

        private T GetOrAddComponent<T>() where T : Component
        {
            T component = GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }
    }
}
