using TMPro;
using UnityEngine;

namespace AniWay
{
    // 적마다 중독 그림 한 쌍을 표시하고 상태가 끝나면 재생 풀에 돌려보냅니다.
    internal sealed class PoisonStatusVisual
    {
        const float BadgeSideGap = 0.22f;
        const float BadgeUpGap = 0.12f;
        const float NumberSize = 2.2f;

        readonly Transform _target;
        readonly SpriteRenderer _body;
        readonly AnimalFxData _data;
        FrameFx _dot, _badge;
        TextMeshPro _number;
        int _lastStacks;

        internal PoisonStatusVisual(Transform target, SpriteRenderer body)
        {
            _target = target;
            _body = body;
            _data = AnimalFxData.Load();
        }

        internal void Show(int stacks)
        {
            if (_data == null) return;
            if (_dot == null || !_dot.IsFollowing(_target))
                _dot = FrameFx.Spawn(_data.CobraPoisonDot, _target.position, follow: _target);

            if (_badge == null || !_badge.IsFollowing(_target))
            {
                // 체력바와 피해 숫자가 뜨는 가운데를 비우고 적의 왼쪽 위에 놓습니다.
                Vector3 origin = _target.position;
                Bounds bounds = _body != null ? _body.bounds : new Bounds(origin, Vector3.one);
                Vector2 at = new Vector2(bounds.min.x - BadgeSideGap, bounds.max.y + BadgeUpGap);
                _badge = FrameFx.Spawn(_data.CobraVenomStacks, at, follow: _target,
                    followOffset: at - (Vector2)origin);
                if (_badge == null) return;
                _number = _badge.GetComponentInChildren<TextMeshPro>(true) ?? CreateNumber(_badge.transform);
                _lastStacks = 0;
            }

            if (_lastStacks == stacks) return;
            _lastStacks = stacks;
            _badge.SetFixedFrame(stacks - 1);
            _number.SetText("{0}", stacks);
        }

        static TextMeshPro CreateNumber(Transform badge)
        {
            var number = new GameObject("PoisonStackCount", typeof(RectTransform)).AddComponent<TextMeshPro>();
            number.transform.SetParent(badge, false);
            number.transform.localPosition = Vector3.left * 0.24f;
            number.rectTransform.sizeDelta = new Vector2(0.32f, 0.32f);
            number.fontSize = NumberSize;
            number.fontStyle = FontStyles.Bold;
            number.alignment = TextAlignmentOptions.Center;
            number.color = new Color(0.83f, 1f, 0.51f);
            number.sortingOrder = 22;
            return number;
        }

        internal void Hide()
        {
            if (_dot != null && _dot.IsFollowing(_target)) _dot.Stop();
            if (_badge != null && _badge.IsFollowing(_target)) _badge.Stop();
            _dot = null;
            _badge = null;
            _number = null;
            _lastStacks = 0;
        }
    }
}
