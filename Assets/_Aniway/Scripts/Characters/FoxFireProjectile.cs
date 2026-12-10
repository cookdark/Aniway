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
        // 연출에 비행 시작과 종료를 알립니다. 배정된 적에 닿았으면 true를 보냅니다.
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
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(LayerMask.GetMask("Enemy"));
            int count = Physics2D.CircleCast(_body.position, radius, direction, filter, _hits, distance);
            for (int i = 0; i < count; i++)
            {
                // 벽과 장애물은 통과하고, 발사할 때 배정된 적에만 맞습니다.
                if (!ReferenceEquals(_hits[i].collider.GetComponentInParent<IDamageable>(), _target)) continue;

                // 습성 추가 공격이므로 기본 공격 적중 알림을 보내지 않습니다.
                if (_target.TakeDamage(_damage) && _target.IsAlive && _target is Component hit)
                    hit.GetComponentInParent<IStatusReceiver>()?.ApplyStatus(new StatusRequest
                    {
                        Effect = StatusEffect.Burn,
                        Source = _damage.Source,
                    });
                Finish(true);
                return;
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
