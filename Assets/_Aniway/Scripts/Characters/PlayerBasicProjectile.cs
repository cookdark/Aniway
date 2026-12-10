using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerBasicProjectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual;
        [SerializeField] private LineRenderer _splashOutline;
        private Rigidbody2D _body;
        private CircleCollider2D _collider;
        private PlayerBasicProjectilePool _pool;
        private PlayerBasicProjectileShot _shot;
        private Vector2 _direction;
        private LayerMask _targets, _walls;
        private float _traveled, _hideAt;
        private bool _showingSplash;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        private readonly List<IDamageable> _splashTargets = new List<IDamageable>();
        public bool IsFlying { get; private set; }
        public Vector2 Direction => _direction;
        public float Traveled => _traveled;
        internal Element VisualElement => _shot.VisualElement;
        internal static event System.Action<PlayerBasicProjectile> Launched, FlightEnded;
        internal static event System.Action<Element, Vector2, Vector2, bool> Impacted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetVisualEvents() { Launched = null; FlightEnded = null; Impacted = null; }

        internal void HideBaseVisual() { if (_visual != null) _visual.enabled = false; }

        private void Awake() { _body = GetComponent<Rigidbody2D>(); _collider = GetComponent<CircleCollider2D>(); }

        public void Launch(PlayerBasicProjectilePool pool, PlayerBasicProjectileShot shot, Vector2 position,
            Vector2 direction, LayerMask targets, LayerMask walls)
        {
            _pool = pool; _shot = shot; _direction = direction.normalized; _targets = targets; _walls = walls;
            _traveled = 0f; _showingSplash = false; IsFlying = true;
            _body.position = position; transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            _collider.radius = shot.Radius; _collider.enabled = true;
            if (_visual != null) { _visual.enabled = true; _visual.color = shot.Color; }
            if (_splashOutline != null) _splashOutline.enabled = false;
            Launched?.Invoke(this);
        }

        private void FixedUpdate()
        {
            if (!IsFlying) return;
            float step = Mathf.Min(_shot.Speed * Time.fixedDeltaTime, _shot.Range - _traveled);
            if (step <= 0f) { Finish(); return; }
            var filter = new ContactFilter2D(); filter.SetLayerMask(_targets.value | _walls.value); filter.useTriggers = true;
            int count = Physics2D.CircleCast(_body.position, _shot.Radius, _direction, filter, _hits, step);
            Collider2D nearest = null; IDamageable victim = null; float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _hits[i].collider;
                bool wall = (_walls.value & (1 << hit.gameObject.layer)) != 0;
                var target = wall ? null : hit.GetComponentInParent<IDamageable>();
                if (!wall && (target == null || !target.IsAlive || ReferenceEquals(target, _shot.IgnoreTarget))) continue;
                if (_hits[i].distance > distance || (_hits[i].distance == distance && !wall)) continue;
                nearest = hit; victim = target; distance = _hits[i].distance;
            }
            if (nearest != null)
            {
                Vector2 impact = _body.position + _direction * distance;
                EndFlight(); _collider.enabled = false;
                Impacted?.Invoke(VisualElement, impact, _direction, victim != null);
                if (victim != null)
                {
                    bool isOriginal = _shot.Damage.IsBasicAttack;
                    if (DealDamage(victim, direct: isOriginal, projectileDistance: _traveled + distance) && isOriginal)
                        TryRicochet(victim, impact);
                    if (_shot.SplashRadius > 0f)
                    {
                        // 폭발은 직격을 제외합니다. 다중 콜라이더도 같은 대상은 한 번만 처리합니다.
                        HitScan.Circle(impact, _shot.SplashRadius, _targets, _splashTargets);
                        foreach (IDamageable target in _splashTargets)
                        {
                            if (ReferenceEquals(target, victim) || ReferenceEquals(target, _shot.IgnoreTarget)) continue;
                            if (DealDamage(target, direct: false))
                                Impacted?.Invoke(VisualElement, target.Position, Vector2.right, true);
                        }
                        ShowSplash(impact);
                        return;
                    }
                }
                Finish(); return;
            }
            _body.MovePosition(_body.position + _direction * step); _traveled += step;
            if (_traveled >= _shot.Range) Finish();
        }

        private void TryRicochet(IDamageable victim, Vector2 impact)
        {
            if (_pool == null || _shot.BasicAttack == null) return;

            // 원본의 외형과 폭발, 공격 당시의 습성을 그대로 이어 받습니다.
            var bounce = _shot;
            if (!bounce.BasicAttack.TryPrepareRicochet(victim, impact, _targets, _walls,
                ref bounce.Damage, out Vector2 direction, out bounce.Range)) return;
            bounce.IgnoreTarget = victim;
            _pool.Fire(bounce, impact, direction);
        }

        private bool DealDamage(IDamageable target, bool direct, float? projectileDistance = null)
        {
            if (target is Object obj && obj == null) return false;
            return target.IsAlive &&
                PlayerBasicAttackContext.ApplyDamage(_shot.BasicAttack, target, _shot.Damage, direct, projectileDistance);
        }

        private void ShowSplash(Vector2 center)
        {
            if (_splashOutline == null) { Finish(); return; }
            _body.position = center; transform.position = center;
            if (_visual != null) _visual.enabled = false;
            _splashOutline.useWorldSpace = true; _splashOutline.loop = true; _splashOutline.positionCount = 48;
            _splashOutline.startColor = _splashOutline.endColor = _shot.Color;
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI * 2f / 48f;
                _splashOutline.SetPosition(i, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _shot.SplashRadius);
            }
            _splashOutline.enabled = true; _showingSplash = true;
            _hideAt = Time.time + Mathf.Max(0.01f, _shot.SplashPreviewDuration);
        }

        private void Update() { if (_showingSplash && Time.time >= _hideAt) Finish(); }

        private void Finish()
        {
            EndFlight(); _showingSplash = false;
            if (_splashOutline != null) _splashOutline.enabled = false;
            if (_pool != null) _pool.Release(this); else gameObject.SetActive(false);
        }

        private void EndFlight()
        {
            if (!IsFlying) return;
            IsFlying = false;
            FlightEnded?.Invoke(this);
        }

        private void OnDisable()
        {
            EndFlight(); _showingSplash = false; _shot = default; _splashTargets.Clear();
            if (_splashOutline != null) _splashOutline.enabled = false;
        }
    }
}
