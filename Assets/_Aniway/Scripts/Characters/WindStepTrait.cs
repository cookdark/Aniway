using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerDash), typeof(PlayerTraits))]
    public sealed class WindStepTrait : MonoBehaviour
    {
        private PlayerDash _dash;
        private PlayerTraits _traits;
        private PlayerMovement _movement;
        private PlayerStatCalculator _stats;
        private Collider2D _body;
        private readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        private readonly RaycastHit2D[] _sweep = new RaycastHit2D[32];
        private readonly Collider2D[] _overlap = new Collider2D[32];
        private Vector2 _previous;
        private bool _tracking;
        private int _damage;
        internal event System.Action<Vector2> HitConfirmed;
        private Vector2 BodyCenter => _movement.Position +
            (_body != null ? (Vector2)_body.transform.TransformVector(_body.offset) : Vector2.zero);
        private void Awake()
        { _dash = GetComponent<PlayerDash>(); _traits = GetComponent<PlayerTraits>(); _movement = GetComponent<PlayerMovement>(); _body = GetComponent<Collider2D>(); _stats = GetComponent<PlayerStatCalculator>(); }
        private void OnEnable() { _dash.DashStarted += Begin; _dash.DashEnded += End; }
        private void OnDisable()
        { if (_dash != null) { _dash.DashStarted -= Begin; _dash.DashEnded -= End; } _tracking = false; _hit.Clear(); }
        private void Begin()
        {
            _tracking = _traits.HasTrait(PlayerTraitKind.WindStep); _hit.Clear(); _previous = BodyCenter;
            if (!_tracking) return;
            _damage = _stats.CalculateDirectDamage(_traits.Data.DashBaseDamage * _traits.Data.DashDamageMultiplier);
            Scan();
        }
        private void FixedUpdate() { if (_tracking) Scan(); }
        private void End() { if (_tracking) Scan(); _tracking = false; }
        private void Scan()
        {
            Vector2 current = BodyCenter;
            Vector2 size = _body != null ? (Vector2)_body.bounds.size : new Vector2(0.8f, 0.8f);
            var filter = new ContactFilter2D(); filter.SetLayerMask(LayerMask.GetMask("Enemy")); filter.useTriggers = true;
            Vector2 offset = current - _previous;
            if (offset.sqrMagnitude > 0.000001f)
            {
                int count = Physics2D.BoxCast(_previous, size, 0f, offset.normalized, filter, _sweep, offset.magnitude);
                for (int i = 0; i < count; i++) Hit(_sweep[i].collider);
            }
            int n = Physics2D.OverlapBox(current, size, 0f, filter, _overlap);
            for (int i = 0; i < n; i++) Hit(_overlap[i]);
            _previous = current;
        }
        private void Hit(Collider2D collider)
        {
            var target = collider.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || !_hit.Add(target)) return;
            if (!target.TakeDamage(new DamageInfo { Amount = _damage, Element = Element.Wind, AttackName = "칼바람 걸음", Source = gameObject })) return;
            HitConfirmed?.Invoke(target.Position);
            if (!target.IsAlive) return;
            var receiver = collider.GetComponentInParent<IStatusReceiver>();
            if (receiver != null) receiver.ApplyStatus(new StatusRequest
            { Effect = StatusEffect.Knockback, Weak = true, Direction = _dash.LastDashDirection, Source = gameObject });
        }
    }
}
