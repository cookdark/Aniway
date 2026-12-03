using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AniWay
{
    internal sealed class EffectTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        Func<(string title, string description)> _content;
        TMP_FontAsset _font;
        Canvas _rootCanvas;
        RectTransform _canvas, _panel;
        const float Padding = 14f;
        const float ScreenInset = 10f;
        const float DividerGap = 6f;
        const float PointerGapPixels = 24f;
        const float RepositionBufferPixels = 16f;

        TMP_Text _heading, _text;
        RectTransform _divider;
        float _measuredCanvasWidth;
        Vector2 _pointer;
        Camera _camera;
        bool _hovered;
        string _title, _description;

        internal static void Bind(Graphic target, TMP_FontAsset font, Func<(string title, string description)> content)
        {
            if (target == null) return;
            Canvas canvas = target.GetComponentInParent<Canvas>(true);
            if (canvas == null) return;
            if (!canvas.TryGetComponent<GraphicRaycaster>(out _))
                canvas.gameObject.AddComponent<GraphicRaycaster>();

            target.raycastTarget = true;
            var tooltip = target.gameObject.AddComponent<EffectTooltip>();
            tooltip._rootCanvas = canvas.rootCanvas;
            tooltip._canvas = (RectTransform)tooltip._rootCanvas.transform;
            tooltip._content = content;
            tooltip._font = font;
        }

        internal static void BindArea(RectTransform owner, TMP_FontAsset font,
            Func<(string title, string description)> content)
        {
            var area = new GameObject("Effect tooltip hover area", typeof(RectTransform), typeof(Image));
            var image = area.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(owner, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.color = Color.clear;
            Bind(image, font, content);
        }

        internal static (string, string) ElementInfo(Element element, ElementPalette palette)
        {
            var entry = palette != null ? palette.Find(element) : null;
            return entry == null ? default : (entry.DisplayName, FieldGuideEntries.ElementDescription(element));
        }

        // 파티 칸 속성: 속성 설명 아래에 '포식 스킬 사용 시' 한 줄(그 동물이 조작 중일 때 포식 스킬에 붙는 효과)
        internal static (string, string) PartyElementInfo(Element element, ElementPalette palette, bool withDevour, int poisonStacks)
        {
            var (name, description) = ElementInfo(element, palette);
            if (!withDevour || string.IsNullOrEmpty(description)) return (name, description);
            string line = FieldGuideEntries.DevourLine(element, poisonStacks);
            return line.Length == 0 ? (name, description) : (name, $"{description}\n{line}");
        }

        // 포식 스킬에 붙는 추가 효과. 피해는 더하지 않고 맞은 적마다 한 번 건다.
        internal static (string, string) DevourInfo(Element element, ElementPalette palette, int poisonStacks)
        {
            var entry = palette != null ? palette.Find(element) : null;
            string effect = FieldGuideEntries.DevourDescription(element, poisonStacks);
            return entry == null || effect.Length == 0 ? default
                : (entry.DisplayName, $"포식 스킬 추가 효과 · 피해 없이 맞은 적마다 한 번\n{effect}");
        }

        internal static (string, string) BlessingInfo(PlayerBlessings blessings, PlayerAnimalState animal)
        {
            if (blessings == null || blessings.Maximum <= 0) return default;

            int recoveryHp = blessings.RecoveryHp;
            string recovery = $"HP {recoveryHp}까지 회복";
            if (animal != null)
            {
                int maxHp = animal.MaxHp;
                recoveryHp = Mathf.Clamp(recoveryHp, 1, maxHp);
                float percent = 100f * recoveryHp / maxHp;
                recovery = $"HP {recoveryHp}까지 회복 (현재 동물 최대 HP의 {percent:0.#}%)";
            }

            return ($"축복 {blessings.Count}/{blessings.Maximum}",
                $"쓰러질 만큼 피해를 받으면 축복 1개를 써서 버팀\n{recovery}\n{blessings.ProtectionDuration:0.##}초간 무적");
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _pointer = eventData.position;
            _camera = eventData.enterEventCamera;
            Refresh();
        }

        public void OnPointerMove(PointerEventData eventData) => _pointer = eventData.position;
        public void OnPointerExit(PointerEventData eventData) => Hide();
        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (_panel != null) Destroy(_panel.gameObject);
        }

        void LateUpdate()
        {
            if (_hovered) Refresh();
        }

        void Refresh()
        {
            var (title, description) = _content();
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
            {
                if (_panel != null) _panel.gameObject.SetActive(false);
                return;
            }

            if (_panel == null) CreatePanel();
            bool contentChanged = _title != title || _description != description;
            if (contentChanged)
            {
                _title = title;
                _description = description;
                _heading.text = title;
                _text.text = description;
            }

            Rect bounds = _canvas.rect;
            if (contentChanged || !Mathf.Approximately(bounds.width, _measuredCanvasWidth))
                Layout(bounds.width);

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, _pointer, _camera, out var at))
            {
                _panel.gameObject.SetActive(false);
                return;
            }

            float scale = Mathf.Max(0.01f, _rootCanvas.scaleFactor);
            float gap = PointerGapPixels / scale;
            Vector2 size = _panel.sizeDelta;
            if (_panel.gameObject.activeSelf && CanKeepPosition(bounds, at, size, gap)) return;

            // Give the pointer room to move before the panel needs to change position again.
            if (!TryPlacePanel(bounds, at, size, gap + RepositionBufferPixels / scale, out var position) &&
                !TryPlacePanel(bounds, at, size, gap, out position))
            {
                _panel.gameObject.SetActive(false);
                return;
            }

            _panel.anchoredPosition = position;
            if (!_panel.gameObject.activeSelf)
            {
                _panel.SetAsLastSibling();
                _panel.gameObject.SetActive(true);
            }
        }

        bool CanKeepPosition(Rect bounds, Vector2 pointer, Vector2 size, float gap)
        {
            Vector2 topLeft = _panel.anchoredPosition;
            float right = topLeft.x + size.x;
            float bottom = topLeft.y - size.y;
            if (topLeft.x < bounds.xMin + ScreenInset || right > bounds.xMax - ScreenInset ||
                bottom < bounds.yMin + ScreenInset || topLeft.y > bounds.yMax - ScreenInset)
                return false;

            return pointer.x <= topLeft.x - gap || pointer.x >= right + gap ||
                pointer.y <= bottom - gap || pointer.y >= topLeft.y + gap;
        }

        static bool TryPlacePanel(Rect bounds, Vector2 pointer, Vector2 size, float gap, out Vector2 position)
        {
            float minX = bounds.xMin + ScreenInset;
            float maxX = bounds.xMax - ScreenInset - size.x;
            float minY = bounds.yMin + ScreenInset + size.y;
            float maxY = bounds.yMax - ScreenInset;
            position = default;
            if (minX > maxX || minY > maxY) return false;

            float right = Mathf.Max(minX, pointer.x + gap);
            float left = Mathf.Min(maxX, pointer.x - gap - size.x);
            float top = Mathf.Clamp(pointer.y - gap, minY, maxY);
            if (right <= maxX) position = new Vector2(right, top);
            else if (left >= minX) position = new Vector2(left, top);
            else
            {
                float below = Mathf.Min(maxY, pointer.y - gap);
                float above = Mathf.Max(minY, pointer.y + gap + size.y);
                float x = Mathf.Clamp(pointer.x + gap, minX, maxX);
                if (below >= minY) position = new Vector2(x, below);
                else if (above <= maxY) position = new Vector2(x, above);
                else return false;
            }
            return true;
        }

        void Layout(float canvasWidth)
        {
            _measuredCanvasWidth = canvasWidth;
            float maxWidth = Mathf.Min(360f, Mathf.Max(1f, canvasWidth - ScreenInset * 2f));
            float preferredWidth = Mathf.Max(_heading.GetPreferredValues().x, _text.GetPreferredValues().x);
            float width = Mathf.Min(maxWidth, Mathf.Max(220f, preferredWidth + Padding * 2f));
            float contentWidth = Mathf.Max(1f, width - Padding * 2f);

            float headingHeight = _heading.GetPreferredValues(_heading.text, contentWidth, 0f).y;
            float textHeight = _text.GetPreferredValues(_text.text, contentWidth, 0f).y;
            float dividerTop = Padding + headingHeight + DividerGap;
            PositionRow(_heading.rectTransform, Padding, headingHeight);
            PositionRow(_divider, dividerTop, 1f);
            PositionRow(_text.rectTransform, dividerTop + 1f + DividerGap, textHeight);
            _panel.sizeDelta = new Vector2(width, dividerTop + 1f + DividerGap + textHeight + Padding);
        }

        static void PositionRow(RectTransform row, float top, float height)
        {
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = Vector2.one;
            row.offsetMin = new Vector2(Padding, -top - height);
            row.offsetMax = new Vector2(-Padding, -top);
        }

        void Hide()
        {
            _hovered = false;
            if (_panel != null) _panel.gameObject.SetActive(false);
        }

        void CreatePanel()
        {
            var box = new GameObject("Effect tooltip", typeof(RectTransform), typeof(Image));
            box.SetActive(false);
            var background = box.GetComponent<Image>();
            _panel = background.rectTransform;
            _panel.SetParent(_canvas, false);
            _panel.anchorMin = _panel.anchorMax = _canvas.pivot;
            _panel.pivot = new Vector2(0f, 1f);
            background.sprite = Resources.Load<Sprite>("FieldGuide/Plate");
            background.type = background.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            background.color = background.sprite != null ? Color.white : new Color32(31, 21, 21, 255);
            background.raycastTarget = false;

            _heading = CreateLabel("Title", 21f, new Color32(255, 210, 138, 255));
            _heading.fontStyle = FontStyles.Bold;

            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _divider = divider.rectTransform;
            _divider.SetParent(_panel, false);
            divider.color = new Color32(111, 75, 52, 255);
            divider.raycastTarget = false;

            _text = CreateLabel("Description", 18f, new Color32(250, 232, 208, 255));
        }

        TMP_Text CreateLabel(string objectName, float size, Color color)
        {
            var label = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(_panel, false);
            if (_font != null) label.font = _font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            return label;
        }
    }
}
