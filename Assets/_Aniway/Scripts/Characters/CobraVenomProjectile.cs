using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CobraVenomProjectile : MonoBehaviour
    {
        private Rigidbody2D _body;
        private SpriteRenderer _visual;
        private CobraProjectilePool _pool;
        private CobraProjectileShot _shot;
        private Vector2 _direction;
        private LayerMask _targets, _walls;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        private float _traveled;
        public bool IsFlying { get; private set; }
        public Vector2 Direction => _direction;
        public float Traveled => _traveled;
        internal bool IsFangShot => _shot.IsFangShot;
        internal Element CastElement => _shot.SkillHit?.CastElement ?? Element.None;

        internal void HideBaseVisual()
        {
            if (_visual != null) _visual.enabled = false;
        }
        // 연출(이펙트)이 듣는 알림입니다: 날기 시작 / 끝남(적이나 벽에 부딪혔으면 true). 판정은 이 알림을 모릅니다.
        internal static event System.Action<CobraVenomProjectile> Launched;
        internal static event System.Action<CobraVenomProjectile, bool> Ended;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() { Launched = null; Ended = null; }
        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _visual = GetComponentInChildren<SpriteRenderer>();
        }

        public void Launch(CobraProjectilePool pool, CobraProjectileShot shot, Vector2 position,
            Vector2 direction, LayerMask targets, LayerMask walls)
        {
            _pool = pool; _shot = shot; _direction = direction.normalized;
            _targets = targets; _walls = walls; _traveled = 0f; IsFlying = true;
            _body.position = position; transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            if (_visual != null) _visual.enabled = true;
            Launched?.Invoke(this);
        }

        private void FixedUpdate()
        {
            if (!IsFlying) return;
            float step = Mathf.Min(_shot.Speed * Time.fixedDeltaTime, _shot.Range - _traveled);
            if (step <= 0f) { Finish(false); return; }
            var filter = new ContactFilter2D(); filter.SetLayerMask(_targets.value | _walls.value); filter.useTriggers = true;
            int count = Physics2D.CircleCast(_body.position, _shot.Radius, _direction, filter, _hits, step);
            Collider2D nearest = null; IDamageable victim = null; float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = _hits[i].collider;
                bool wall = (_walls.value & (1 << collider.gameObject.layer)) != 0;
                var target = wall ? null : collider.GetComponentInParent<IDamageable>();
                if (!wall && (target == null || !target.IsAlive || ReferenceEquals(target, _shot.IgnoreTarget))) continue;
                // 같은 거리면 벽을 우선하여 벽 뒤 적을 맞히지 않습니다.
                if (_hits[i].distance > distance || (_hits[i].distance == distance && !wall)) continue;
                nearest = collider; victim = target; distance = _hits[i].distance;
            }
            if (nearest != null)
            {
                bool preparing = PlayerSkillHitContext.IsTelegraphing(victim);
                bool isOriginal = _shot.Damage.IsBasicAttack;
                bool accepted = victim != null && (_shot.SkillHit != null
                    ? PlayerSkillHitContext.Deal(_shot.SkillHit, victim, _shot.Damage)
                    : PlayerBasicAttackContext.ApplyDamage(_shot.BasicAttack, victim, _shot.Damage,
                        direct: isOriginal, projectileDistance: _traveled + distance));
                if (accepted && isOriginal) TryRicochet(victim, _body.position + _direction * distance);
                // 기본 공격 습성과 독니 사격의 중독을 구분해 한 번씩만 처리합니다.
                if (accepted && victim.IsAlive && _shot.PoisonStacks > 0)
                {
                    var receiver = nearest.GetComponentInParent<IStatusReceiver>();
                    if (receiver != null) receiver.ApplyStatus(new StatusRequest
                    { Effect = StatusEffect.Poison, PoisonStacks = _shot.PoisonStacks, Source = _shot.Damage.Source });
                }
                if (accepted && _shot.SkillHit != null) _shot.SkillHit.Apply(victim, _body.position, preparing);
                Finish(true); return;
            }
            _body.MovePosition(_body.position + _direction * step); _traveled += step;
            if (_traveled >= _shot.Range) Finish(false);
        }

        private void TryRicochet(IDamageable victim, Vector2 impact)
        {
            if (_pool == null || _shot.BasicAttack == null) return;

            // 독침 풀에서 다시 발사해 기본 독침과 같은 비행 연출을 씁니다.
            var bounce = _shot;
            if (!bounce.BasicAttack.TryPrepareRicochet(victim, impact, _targets, _walls,
                ref bounce.Damage, out Vector2 direction, out bounce.Range)) return;
            bounce.IgnoreTarget = victim;
            _pool.Fire(bounce, impact, direction);
        }

        private void Finish(bool collided)
        {
            if (!IsFlying) return;
            IsFlying = false;
            Ended?.Invoke(this, collided);
            if (_pool != null) _pool.Release(this);
            else gameObject.SetActive(false);
        }
        private void OnDisable() { IsFlying = false; _shot = default; }
    }
}
