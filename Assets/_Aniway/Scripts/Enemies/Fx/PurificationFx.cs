using UnityEngine;

namespace AniWay
{
    // 진행 중에는 대상을 따라가고, 성공한 자리에만 소멸 프레임이 남습니다.
    internal struct PurificationFx
    {
        private static FxSlot _channelArt, _fadeArt;
        private FrameFx _active;
        private Transform _target;
        private SpriteRenderer _body;

        internal void Begin(EnemyHealth target, SpriteRenderer body)
        {
            Stop();
            _target = target.transform;
            _body = body;
            Vector2 at = Position(_target, body);
            _active = FrameFx.Spawn(
                _channelArt ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/PurifyChannel") },
                at, follow: _target, followOffset: at - (Vector2)_target.position, scaleMultiplier: Scale(body));
        }

        internal void AlignToFeet()
        {
            if (_active != null && _active.IsFollowing(_target))
                _active.MoveFollowOffset(Position(_target, _body) - (Vector2)_target.position);
        }

        internal void Stop()
        {
            if (_active != null && _active.IsFollowing(_target)) _active.Stop();
            _active = null;
            _target = null;
            _body = null;
        }

        internal static void Finish(EnemyHealth target, SpriteRenderer body) =>
            FrameFx.Spawn(_fadeArt ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/PurifyFade") },
                Position(target.transform, body), scaleMultiplier: Scale(body));

        internal static SpriteRenderer BodyOf(EnemyHealth target) =>
            target.TryGetComponent(out EnemyBrain enemy) ? enemy.BodySprite : null;

        private static Vector2 Position(Transform target, SpriteRenderer body)
        {
            if (body == null || body.sprite == null) return target.position;
            Bounds bounds = body.bounds;
            return new Vector2(bounds.center.x, bounds.min.y + 0.02f);
        }

        private static float Scale(SpriteRenderer body)
        {
            const float ringDiameter = 1.45f;
            float width = body != null && body.sprite != null ? body.bounds.size.x : 0.9f;
            return Mathf.Clamp(width * 1.13f, 0.85f, 2.75f) / ringDiameter;
        }
    }
}
