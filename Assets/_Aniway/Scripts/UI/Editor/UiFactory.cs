using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>에디터 메뉴가 임시 화면을 만들 때 쓰는 도구: 상자·글자·테두리·막대. 자리는 1920×1080 기준(가운데가 0, 0)이다.
    /// 여기서 만든 값은 처음 한 번 넣는 값이다. 그 뒤로는 씬·프리팹에서 바꾼다.</summary>
    static class UiFactory
    {
        public static readonly Color Text = new Color(0.95f, 0.95f, 0.97f);
        public static readonly Color SubText = new Color(0.68f, 0.71f, 0.78f);
        public static readonly Color Highlight = new Color(1f, 0.84f, 0.2f);       // 노란 테두리
        public static readonly Color Panel = new Color(0.15f, 0.17f, 0.22f);
        public static readonly Color ButtonFace = new Color(0.22f, 0.25f, 0.32f);

        public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>부모를 꽉 채우는 칸.</summary>
        public static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform rect = Rect(parent, name, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        public static Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, TMP_FontAsset font, float fontSize,
            Vector2 position, Vector2 size, TextAlignmentOptions align, Color color, bool bold = false)
        {
            var label = Rect(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = align;
            label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.raycastTarget = false;       // 글자가 마우스를 가로채지 않게
            return label;
        }

        /// <summary>부모 둘레의 테두리(9칸 자르기 그림). multiplier가 작을수록 굵다. 예: 1이면 3px, 0.375면 8px.</summary>
        public static GameObject Frame(Transform parent, string name, Sprite frame, float multiplier, Color color)
        {
            var image = Stretch(parent, name).gameObject.AddComponent<Image>();
            image.sprite = frame;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = color;
            image.raycastTarget = false;
            return image.gameObject;
        }

        /// <summary>음량 막대. Unity 기본 막대를 만들어 크기·색만 바꾼다.</summary>
        public static Slider Slider(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = name;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            go.transform.Find("Background").GetComponent<Image>().color = ButtonFace;
            go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Highlight;
            var handle = (RectTransform)go.transform.Find("Handle Slide Area/Handle");
            handle.sizeDelta = new Vector2(size.y, 0f);
            handle.GetComponent<Image>().color = Text;
            return slider;
        }
    }
}
