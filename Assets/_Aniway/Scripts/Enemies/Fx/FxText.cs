using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>잠깐 떠올랐다 흐려지는 글자 하나(약해짐!·처치·정화 완료). 따라갈 대상이 있으면 그 위에 붙어 다니고,
    /// 대상이 사라지면 그 자리에 남는다. 다 흐려지면 스스로 지워진다.</summary>
    public class FxText : MonoBehaviour
    {
        TextMeshPro _text;
        Transform _follow;
        Vector3 _anchor;   // 따라갈 대상이 없을 때의 자리
        float _height;
        float _rise;
        float _seconds;
        float _age;
        Color _color;

        public static void Spawn(BossFxData fx, string text, Vector2 at, Color color, float height, Transform follow = null)
        {
            if (fx == null || fx.Font == null || string.IsNullOrEmpty(text)) return;
            var go = new GameObject("FxText", typeof(RectTransform));
            var label = go.AddComponent<TextMeshPro>();
            label.font = fx.Font;
            label.text = text;
            label.fontSize = fx.TextSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.sortingOrder = 50;   // 몸·고리보다 위
            var popup = go.AddComponent<FxText>();
            popup._text = label;
            popup._follow = follow;
            popup._anchor = at;
            popup._height = height;
            popup._rise = fx.PopupRise;
            popup._seconds = Mathf.Max(0.01f, fx.PopupSeconds);
            popup._color = color;
            popup.Place(0f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = _age / _seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Place(t);
        }

        // 위로 떠오르고, 뒤쪽 절반 동안 흐려진다
        void Place(float t)
        {
            if (_follow != null) _anchor = _follow.position;
            transform.position = _anchor + Vector3.up * (_height + _rise * t);
            Color c = _color;
            c.a *= Mathf.Clamp01(2f - 2f * t);
            _text.color = c;
        }
    }
}
