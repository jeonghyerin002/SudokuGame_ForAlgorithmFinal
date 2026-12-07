using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SudokuGame
{
    /// <summary>
    /// UI 오브젝트를 코드로 만드는 도우미 함수 모음입니다.
    /// 씬에 Canvas나 버튼을 직접 배치하지 않아도 GameManager가 실행될 때 화면을 만들어 줍니다.
    /// 모든 UI는 부모의 가운데를 기준(앵커)으로 배치합니다.
    /// </summary>
    public static class SudokuUIFactory
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        /// <summary>
        /// Unity 기본 폰트를 불러옵니다. Unity 2022.2 이상은 LegacyRuntime.ttf, 이전 버전은 Arial.ttf입니다.
        /// 한글은 OS 글꼴(맑은 고딕 등)로 자동 대체되어 표시됩니다.
        /// </summary>
        public static Font LoadBuiltinFont()
        {
            string[] fontNames = { "LegacyRuntime.ttf", "Arial.ttf" };
            foreach (string fontName in fontNames)
            {
                try
                {
                    Font font = Resources.GetBuiltinResource<Font>(fontName);
                    if (font != null) return font;
                }
                catch (System.ArgumentException)
                {
                    // 이 Unity 버전에는 없는 폰트 → 다음 이름으로 시도
                }
            }

            Debug.LogWarning("기본 폰트를 찾지 못했습니다. GameManager의 Custom Font에 폰트를 지정하세요.");
            return null;
        }

        public static Canvas CreateCanvas(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// 버튼 클릭을 받으려면 씬에 EventSystem이 하나 있어야 합니다. 없을 때만 만듭니다.
        /// 프로젝트의 입력 설정(새 Input System / 기존 Input Manager)에 맞는 입력 모듈을 붙입니다.
        /// </summary>
        public static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
#else
            EventSystem existing = Object.FindObjectOfType<EventSystem>();
#endif
            if (existing != null) return;

            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform CreateRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>부모를 꽉 채우는 RectTransform을 만듭니다. (화면 전체 배경용)</summary>
        public static RectTransform CreateStretchRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image CreateImage(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = CreateRect(parent, name, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string content, Font font, int fontSize,
            Color color, Vector2 position, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rect = CreateRect(parent, name, position, size);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;   // 글자가 버튼 클릭을 가로채지 않도록
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize,
            Vector2 position, Vector2 size, Color background, UnityAction onClick)
        {
            Image image = CreateImage(parent, name, position, size, background);

            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DisableKeyboardNavigation(button);

            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            button.colors = colors;

            CreateText(image.transform, "Label", label, font, fontSize, Color.white, Vector2.zero, size);

            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>
        /// 방향키가 UI 버튼 사이를 이동하지 않게 합니다. (방향키는 스도쿠 칸 이동에 사용)
        /// </summary>
        public static void DisableKeyboardNavigation(Selectable selectable)
        {
            Navigation navigation = selectable.navigation;
            navigation.mode = Navigation.Mode.None;
            selectable.navigation = navigation;
        }

        public static Color Rgb(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f);
        }
    }
}
