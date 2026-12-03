using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AniWay
{
    internal sealed class EffectTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Func<(string title, string description)> _content;
        TMP_FontAsset _font;
        Canvas _rootCanvas;
        RectTransform _canvas, _panel;
        const float Padding = 14f;
        const float ScreenInset = 10f;
        const float DividerGap = 6f;
        const float IconGap = 8f;   // 아이콘과 상자 사이(캔버스 단위)

        TMP_Text _heading, _text;
        RectTransform _divider;
        float _measuredCanvasWidth;
        bool _hovered, _placed;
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

        // 마우스가 들어올 때 한 번 아이콘 기준으로 자리를 잡는다(커서를 따라다니지 않는다).
        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _placed = false;
            Refresh();
        }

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
            bool resized = contentChanged || !Mathf.Approximately(bounds.width, _measuredCanvasWidth);
            if (resized) Layout(bounds.width);
            // 자리는 들어올 때와 상자 크기가 바뀔 때만 다시 잡는다
            if (!_placed || resized)
            {
                if (!PlaceNearIcon(bounds))
                {
                    _panel.gameObject.SetActive(false);
                    return;
                }
                _placed = true;
            }

            if (!_panel.gameObject.activeSelf)
            {
                _panel.SetAsLastSibling();
                _panel.gameObject.SetActive(true);
            }
        }

        // 아이콘 위 → 아래 → 오른쪽 → 왼쪽 순으로 화면 안에 들어가는 자리. 다 안 되면 화면 안에서 아이콘 위쪽에 겹쳐 둔다.
        // 상자는 마우스를 받지 않아서(raycastTarget 끔) 아이콘을 덮어도 마우스가 빠진 것으로 보지 않는다.
        bool PlaceNearIcon(Rect bounds)
        {
            Rect icon = IconRect();
            Vector2 size = _panel.sizeDelta;
            float minX = bounds.xMin + ScreenInset, maxX = bounds.xMax - ScreenInset;
            float minY = bounds.yMin + ScreenInset, maxY = bounds.yMax - ScreenInset;
            if (maxX - minX < size.x || maxY - minY < size.y) return false;

            float centeredLeft = Mathf.Clamp(icon.center.x - size.x * .5f, minX, maxX - size.x);
            float sideTop = Mathf.Clamp(icon.center.y + size.y * .5f, minY + size.y, maxY);
            Vector2 topLeft;   // 상자의 왼쪽 위(피벗 0,1)
            if (icon.yMax + IconGap + size.y <= maxY) topLeft = new Vector2(centeredLeft, icon.yMax + IconGap + size.y);
            else if (icon.yMin - IconGap - size.y >= minY) topLeft = new Vector2(centeredLeft, icon.yMin - IconGap);
            else if (icon.xMax + IconGap + size.x <= maxX) topLeft = new Vector2(icon.xMax + IconGap, sideTop);
            else if (icon.xMin - IconGap - size.x >= minX) topLeft = new Vector2(icon.xMin - IconGap - size.x, sideTop);
            else topLeft = new Vector2(centeredLeft, Mathf.Clamp(icon.yMax + IconGap + size.y, minY + size.y, maxY));
            _panel.anchoredPosition = topLeft;
            return true;
        }

        // 툴팁이 붙은 그림(BindArea면 덮는 칸 = 원래 칸)의 네 모서리를 상자가 있는 캔버스 좌표로
        Rect IconRect()
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            Vector2 a = _canvas.InverseTransformPoint(corners[0]);
            Vector2 c = _canvas.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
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
