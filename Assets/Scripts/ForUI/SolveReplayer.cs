using System;
using System.Collections;
using UnityEngine;

namespace SudokuGame
{
    /// <summary>
    /// SudokuSolver가 기록한 탐색 단계(steps)를 순서대로 화면에 재생합니다.
    /// 7강에서 steps를 기록해 룬 금고 연출에 쓴 것과 같은 방식입니다.
    ///  - Choose    : 초록 배경 + 숫자 표시
    ///  - Backtrack : 주황 배경 + 숫자 지움 (되돌아가는 순간이 보입니다)
    /// </summary>
    public sealed class SolveReplayer : MonoBehaviour
    {
        [Tooltip("한 프레임에 재생할 최소 단계 수")]
        [SerializeField] private int minStepsPerFrame = 3;

        [Tooltip("단계가 많아도 이 프레임 수 안에 끝나도록 속도를 자동으로 올립니다. (60fps 기준 600 = 약 10초)")]
        [SerializeField] private int maxReplayFrames = 600;

        private Coroutine routine;
        private bool skipRequested;

        public bool IsPlaying => routine != null;

        /// <param name="onProgress">(재생한 단계 수, 전체 단계 수)</param>
        public void Play(SudokuSolveResult result, BoardView boardView, Action<int, int> onProgress, Action onFinished)
        {
            Stop();
            skipRequested = false;
            routine = StartCoroutine(Run(result, boardView, onProgress, onFinished));
        }

        /// <summary>남은 재생을 건너뛰고 바로 끝냅니다. (완료 콜백은 호출됩니다)</summary>
        public void Skip()
        {
            skipRequested = true;
        }

        /// <summary>재생을 즉시 멈춥니다. (완료 콜백은 호출되지 않습니다. 새 게임 시작 시 사용)</summary>
        public void Stop()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }

        private IEnumerator Run(SudokuSolveResult result, BoardView boardView, Action<int, int> onProgress,
            Action onFinished)
        {
            int total = 0;
            foreach (SudokuSearchStep step in result.steps)
            {
                if (IsVisible(step)) total++;
            }

            int stepsPerFrame = Mathf.Max(minStepsPerFrame, Mathf.CeilToInt(total / (float)maxReplayFrames));
            int shown = 0;
            int lastCellId = -1;

            foreach (SudokuSearchStep step in result.steps)
            {
                if (skipRequested) break;
                if (!IsVisible(step)) continue;

                if (lastCellId >= 0 && lastCellId != step.cellId)
                    boardView.ClearReplayHighlight(lastCellId);

                if (step.action == SudokuSearchAction.Choose)
                    boardView.ShowReplayChoose(step.cellId, step.number);
                else
                    boardView.ShowReplayBacktrack(step.cellId);

                lastCellId = step.cellId;
                shown++;

                if (shown % stepsPerFrame == 0)
                {
                    onProgress?.Invoke(shown, total);
                    yield return null;
                }
            }

            onProgress?.Invoke(total, total);
            routine = null;
            onFinished?.Invoke();
        }

        private static bool IsVisible(SudokuSearchStep step)
        {
            return step.action == SudokuSearchAction.Choose || step.action == SudokuSearchAction.Backtrack;
        }
    }
}
