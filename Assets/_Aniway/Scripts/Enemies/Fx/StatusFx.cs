using UnityEngine;

namespace AniWay
{
    internal enum StatusFxKind { Heal, SlowMud, SlowCorruption, Burn, Wet, Stun, Knockback, AttackDown, SatietyDepleted, ElectricParalysis }

    internal static class StatusFx
    {
        private static readonly FxSlot[] Slots = new FxSlot[(int)StatusFxKind.ElectricParalysis + 1];

        internal static FxSlot Get(StatusFxKind kind)
        {
            int index = (int)kind;
            return Slots[index] ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/" + kind) };
        }

        internal static FrameFx Play(StatusFxKind kind, Vector2 at, float size, float opacity = 1f,
            Transform follow = null, bool unscaledTime = false)
        {
            Vector2 offset = follow != null ? at - (Vector2)follow.position : Vector2.zero;
            return FrameFx.Spawn(Get(kind), at, follow: follow, scaleMultiplier: size, followOffset: offset,
                colorOverride: new Color(1f, 1f, 1f, opacity), unscaledTime: unscaledTime);
        }
    }

    // 유지 효과는 같은 풀 인스턴스를 쓰고 상태가 끝나면 짧게 흐려집니다.
    internal struct StatusFxLoop
    {
        private FrameFx _current;
        private float _visibility;
        internal bool IsVisible => _current != null;

        internal void Refresh(StatusFxKind kind, bool active, Transform owner, Vector2 at, float size,
            float opacity, float fadeOut = 0.16f, SpriteRenderer sortRelativeTo = null, bool behind = false)
        {
            if (_current == null || !_current.IsFollowing(owner))
            {
                if (!active) return;
                _current = FrameFx.Spawn(StatusFx.Get(kind), at, follow: owner, scaleMultiplier: size,
                    followOffset: at - (Vector2)owner.position, colorOverride: new Color(1f, 1f, 1f, 0f));
                if (_current == null) return;
                _visibility = 0f;
            }
            float seconds = active ? 0.08f : fadeOut;
            _visibility = Mathf.MoveTowards(_visibility, active ? 1f : 0f, Time.deltaTime / seconds);
            if (!active && _visibility <= 0f)
            {
                Stop(owner);
                return;
            }
            _current.MoveFollowOffset(at - (Vector2)owner.position);
            _current.SetOpacity(opacity * _visibility);
            if (sortRelativeTo != null)
                _current.SortRelativeTo(sortRelativeTo, behind ? -1 : 1, behind ? owner : null);
        }

        internal void Stop(Transform owner)
        {
            if (_current != null && _current.IsFollowing(owner)) _current.Stop();
            _current = null;
            _visibility = 0f;
        }
    }
}
