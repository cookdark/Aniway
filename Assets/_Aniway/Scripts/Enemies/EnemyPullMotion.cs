using UnityEngine;

namespace AniWay
{
    // 속도 계산만 제공합니다. Rigidbody2D 속도는 기존 EnemyBrain만 적용합니다.
    public sealed class EnemyPullMotion
    {
        private readonly EnemyBrain _brain;
        private readonly Rigidbody2D _body;
        private readonly Collider2D _collider;
        private readonly EnemyHealth _health;
        private readonly EnemyStatus _status;
        private readonly RaycastHit2D[] _walls = new RaycastHit2D[8];
        private Vector2 _center;
        private float _remaining, _speed;

        public EnemyPullMotion(EnemyBrain brain, Rigidbody2D body, Collider2D collider,
            EnemyHealth health, EnemyStatus status)
        {
            _brain = brain; _body = body; _collider = collider; _health = health; _status = status;
        }

        public bool TryStart(Vector2 center, float duration, GameObject source)
        {
            if (!_brain.isActiveAndEnabled || _health == null || !_health.IsAlive || duration <= 0f) return false;
            if (_brain.Data.IsBoss)
                return _status != null && _status.ApplyStatus(new StatusRequest
                { Effect = StatusEffect.Knockback, Source = source, Direction = center - _body.position });
            if (_brain.IsSuperArmor) return false;
            _center = center; _remaining = duration;
            _speed = Vector2.Distance(_body.position, center) / duration;
            return true;
        }

        public bool TryGetVelocity(out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (_remaining <= 0f) return false;
            if (_health == null || !_health.IsAlive || _brain.IsSuperArmor)
            { _remaining = 0f; return false; }
            Vector2 offset = _center - _body.position;
            float distance = Mathf.Min(offset.magnitude, _speed * Mathf.Min(Time.fixedDeltaTime, _remaining));
            Vector2 direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : Vector2.zero;
            if (_collider != null && distance > 0f)
            {
                var filter = new ContactFilter2D(); filter.SetLayerMask(_brain.WallLayers); filter.useTriggers = false;
                int count = _collider.Cast(direction, filter, _walls, distance + 0.01f);
                for (int i = 0; i < count; i++) distance = Mathf.Min(distance, Mathf.Max(0f, _walls[i].distance - 0.01f));
            }
            _remaining = Mathf.Max(0f, _remaining - Time.fixedDeltaTime);
            if (distance <= 0.00001f) _remaining = 0f;
            velocity = direction * (distance / Time.fixedDeltaTime);
            return true;
        }
    }
}
