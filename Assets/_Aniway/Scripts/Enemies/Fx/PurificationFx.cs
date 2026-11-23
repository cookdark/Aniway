using UnityEngine;

namespace AniWay
{
    // 진행 중에는 대상을 따라가고, 성공한 자리에만 소멸 프레임이 남습니다.
    internal struct PurificationFx
    {
        private static FxSlot _channelArt, _fadeArt;
        private FrameFx _active;
        private Transform _target;

        internal void Begin(EnemyHealth target, SpriteRenderer body)
        {
            Stop();
            _target = target.transform;
            Vector2 at = Position(target, body);
            _active = FrameFx.Spawn(
                _channelArt ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/PurifyChannel") },
                at, follow: _target, followOffset: at - (Vector2)_target.position, scaleMultiplier: Scale(body));
        }

        internal void Stop()
        {
            if (_active != null && _active.IsFollowing(_target)) _active.Stop();
            _active = null;
            _target = null;
        }

        internal static void Finish(EnemyHealth target, SpriteRenderer body) =>
            FrameFx.Spawn(_fadeArt ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/PurifyFade") },
                Position(target, body), scaleMultiplier: Scale(body));

        internal static SpriteRenderer BodyOf(EnemyHealth target) =>
            target.TryGetComponent(out EnemyBrain enemy) ? enemy.BodySprite : null;

        private static Vector2 Position(EnemyHealth target, SpriteRenderer body)
        {
            Vector2 at = target.transform.position;
            if (body != null && body.sprite != null) at.x = body.bounds.center.x;
            return at;
        }

        private static float Scale(SpriteRenderer body)
        {
            const float ringDiameter = 1.45f;
            float width = body != null && body.sprite != null ? body.bounds.size.x : 0.9f;
            return Mathf.Clamp(width * 1.13f, 0.85f, 2.75f) / ringDiameter;
        }
    }
}
