using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class FoxFireProjectile : MonoBehaviour
    {
        private Rigidbody2D _body;
        private CircleCollider2D _collider;
        private FoxFirePool _pool;
        private IDamageable _target;
        private DamageInfo _damage;
        private float _speed, _startsAt, _expires;
        private bool _flying;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        public bool IsFlying => _flying;
        // 연출(이펙트)이 듣는 알림입니다: 날기 시작 / 끝남(무언가에 부딪혔으면 true). 판정은 이 알림을 모릅니다.
        internal static event System.Action<FoxFireProjectile> Launched;
        internal static event System.Action<FoxFireProjectile, bool> Ended;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() { Launched = null; Ended = null; }
        private void Awake() { _body = GetComponent<Rigidbody2D>(); _collider = GetComponent<CircleCollider2D>(); }
        public void Launch(FoxFirePool pool, IDamageable target, Vector2 position, GameObject source,
            PlayerTraitData data, float damageMultiplier, float launchDelay)
        {
            _pool = pool;
            _target = target;
            _speed = data.FoxSpeed;
            _startsAt = Time.time + launchDelay;
            _expires = _startsAt + data.FoxLifetime;
            _flying = true;
            var stats = source != null ? source.GetComponent<PlayerStatCalculator>() : null;
            float damage = data.FoxDamage * damageMultiplier;
            int amount = stats != null ? stats.CalculateDirectDamage(damage) : Mathf.Max(0, Mathf.RoundToInt(damage));
            _damage = new DamageInfo { Amount = amount, Element = Element.Fire, AttackName = "여우불", Source = source };
            _body.position = position;
            transform.position = position;
            Launched?.Invoke(this);
        }
        private void FixedUpdate()
        {
            if (!_flying) return;
            if ((_target is UnityEngine.Object obj && obj == null) || _target == null || !_target.IsAlive || Time.time >= _expires)
            { Finish(false); return; }
            // 같은 곳으로 가는 탄이 겹쳐 보이지 않게 추가탄은 잠깐 뒤에 움직입니다.
            if (Time.time < _startsAt) return;
            Vector2 offset = _target.Position - _body.position;
            Vector2 direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : Vector2.right;
            float distance = Mathf.Min(_speed * Time.fixedDeltaTime, offset.magnitude);
            float radius = _collider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            var filter = new ContactFilter2D(); filter.SetLayerMask(LayerMask.GetMask("Enemy", "Wall")); filter.useTriggers = true;
            int count = Physics2D.CircleCast(_body.position, radius, direction, filter, _hits, distance);
            Collider2D nearest = null; IDamageable victim = null; float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _hits[i].collider;
                bool wall = hit.gameObject.layer == LayerMask.NameToLayer("Wall");
                var target = wall ? null : hit.GetComponentInParent<IDamageable>();
                // 발사할 때 맡은 대상에만 피해를 줍니다. 벽에 맞으면 여우불은 사라집니다.
                if (!wall && !ReferenceEquals(target, _target)) continue;
                if (_hits[i].distance > nearestDistance || (_hits[i].distance == nearestDistance && !wall)) continue;
                nearest = hit; victim = target; nearestDistance = _hits[i].distance;
            }
            if (nearest != null)
            {
                // 습성 추가 공격이므로 기본 공격 적중 알림을 보내지 않습니다.
                if (victim != null && victim.TakeDamage(_damage) && victim.IsAlive && victim is Component hit)
                    hit.GetComponentInParent<IStatusReceiver>()?.ApplyStatus(new StatusRequest
                    {
                        Effect = StatusEffect.Burn,
                        Source = _damage.Source,
                    });
                Finish(true); return;
            }
            _body.MovePosition(_body.position + direction * distance);
        }
        private void Finish(bool collided)
        {
            if (!_flying) return; _flying = false;
            Ended?.Invoke(this, collided);
            if (_pool != null) _pool.Release(this); else gameObject.SetActive(false);
        }
        private void OnDisable() { _flying = false; _target = null; _damage = default; }
    }
}
