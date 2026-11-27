#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    // 기존 개발자 창의 일시정지와 입력 잠금을 유지한 채 버프 목록만 보여 줍니다.
    internal sealed class StageDeveloperBuffPicker
    {
        private const int Columns = 4;
        private static readonly Vector2 TopCenter = new Vector2(.5f, 1f);
        private readonly RectTransform _main;
        private readonly RectTransform _panel;
        private readonly RectTransform _content;
        private readonly PlayerBuffs _buffs;
        private readonly ScrollRect _scroll;
        private readonly TMP_Text _status;
        private readonly List<(BuffData Buff, Button Button)> _rows = new();

        internal bool HasCandidates => _rows.Count > 0;

        internal StageDeveloperBuffPicker(StageDeveloperPanel view, RectTransform main, PlayerBuffs buffs)
        {
            _main = main;
            _buffs = buffs;
            _panel = StageDeveloperPanel.Box(main.parent, "Developer buff picker", Vector2.zero, main.sizeDelta,
                new Color(.08f, .11f, .16f)).rectTransform;
            _panel.gameObject.SetActive(false);
            view.Text(_panel, "버프 직접 선택", 371f, 56f, 42f);
            _status = view.Text(_panel, "", 302f, 60f, 26f);
            view.AddButton(_panel, "개발자 메뉴로", 0f, -332f, () => { Close(); view.Refresh(); });

            var viewport = StageDeveloperPanel.Box(_panel, "Buff list", new Vector2(0f, -9f),
                new Vector2(1020f, 532f), new Color(.05f, .075f, .11f)).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            _content = StageDeveloperPanel.Rect(viewport, "Buff candidates", Vector2.zero, new Vector2(1000f, 0f));
            _content.anchorMin = _content.anchorMax = _content.pivot = TopCenter;
            _content.anchoredPosition = Vector2.zero;

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 55f;

            float top = 10f;
            for (int stage = 1; stage <= StageLabFlow.StageCount; stage++)
            {
                StageBuffPool pool = _buffs != null ? _buffs.FindPool(stage) : null;
                if (pool != null) top = AddStage(view, pool, top);
            }
            _content.sizeDelta = new Vector2(_content.sizeDelta.x, top);
        }

        private float AddStage(StageDeveloperPanel view, StageBuffPool pool, float top)
        {
            var candidates = new HashSet<BuffData>();
            int count = 0;
            PlaceFromTop(view.Text(_content, $"{pool.Stage}스테이지", 0f, 38f, 26f).rectTransform, 0f, top + 19f);
            foreach (BuffData buff in pool.Candidates)
            {
                if (buff == null || !PlayerBuffs.IsConnected(buff.Stat) || !candidates.Add(buff)) continue;
                var button = view.AddButton(_content, buff.DisplayName, 0f, 0f, () => Apply(buff));
                PlaceFromTop((RectTransform)button.transform, 250f * (count % Columns - 1.5f), top + 73f + 72f * (count / Columns));
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                label.fontSizeMin = 17f;
                label.fontSizeMax = label.fontSize;
                label.enableAutoSizing = true;
                count++;
                _rows.Add((buff, button));
            }
            return top + 42f + 72f * Mathf.CeilToInt(count / (float)Columns);
        }

        private static void PlaceFromTop(RectTransform rect, float x, float distance)
        {
            rect.anchorMin = rect.anchorMax = TopCenter;
            rect.anchoredPosition = new Vector2(x, -distance);
        }

        internal void Open()
        {
            _main.gameObject.SetActive(false);
            _panel.gameObject.SetActive(true);
            _scroll.StopMovement();
            _content.anchoredPosition = Vector2.zero;
            _status.text = $"보유 버프 {_buffs.Owned.Count}개";
            RefreshRows();
        }

        internal void Close()
        {
            _panel.gameObject.SetActive(false);
            _main.gameObject.SetActive(true);
        }

        private void Apply(BuffData buff)
        {
            if (!_panel.gameObject.activeInHierarchy || _buffs.Owned.Contains(buff) || !_buffs.Add(buff)) return;
            _status.text = $"{buff.DisplayName} 적용 · {buff.Description}";
            RefreshRows();
        }

        private void RefreshRows()
        {
            foreach (var row in _rows)
            {
                bool owned = _buffs.Owned.Contains(row.Buff);
                row.Button.interactable = !owned;
                row.Button.GetComponentInChildren<TMP_Text>().text = owned
                    ? $"{row.Buff.DisplayName} · 보유" : row.Buff.DisplayName;
            }
        }
    }
}
#endif
