using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerHealth), typeof(PlayerStatCalculator))]
    public sealed class TurtleShieldBurst : MonoBehaviour
    {
        private readonly List<TurtleShieldBurstCast> _pending = new List<TurtleShieldBurstCast>();
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private PlayerHealth _health;
        private PlayerStatCalculator _stats;
        private PlayerMovement _movement;
        public int PendingCount => _pending.Count;
        public float Remaining => _pending.Count > 0 ? Mathf.Max(0f, _pending[0].BurstAt - Time.time) : 0f;
        public Vector2 LastCenter { get; private set; }
        public float LastRadius { get; private set; }
        public float LastPreviewDuration { get; private set; }
        public event Action BurstPerformed;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _stats = GetComponent<PlayerStatCalculator>();
        }

        public bool Schedule(TurtleShieldData data, PlayerSkillHitContext context, LayerMask targets)
        {
            if (!isActiveAndEnabled || data == null || targets.value == 0 || !_health.IsAlive) return false;
            _pending.Add(new TurtleShieldBurstCast
            {
                BurstAt = Time.time + Mathf.Max(0f, data.BurstDelay),
                Radius = Mathf.Max(0f, data.BurstRadius),
                PreviewDuration = Mathf.Max(0f, data.PreviewDuration),
                TargetLayers = targets,
                Damage = new DamageInfo { Amount = _stats.CalculateSkillPower(data.BurstDamage),
                    Element = Element.Water, AttackName = "자기보호 폭발", Source = gameObject },
                HitContext = context,
            });
            return true;
        }

        private void Update()
        {
            if (!_health.IsAlive) { _pending.Clear(); return; }
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                TurtleShieldBurstCast cast = _pending[i];
                if (Time.time < cast.BurstAt) continue;
                _pending.RemoveAt(i);
                Explode(cast);
            }
        }

        private void Explode(TurtleShieldBurstCast cast)
        {
            LastCenter = _movement != null ? _movement.AttackOrigin : (Vector2)transform.position;
            LastRadius = cast.Radius;
            LastPreviewDuration = cast.PreviewDuration;
            HitScan.Circle(LastCenter, cast.Radius, cast.TargetLayers, _targets);
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object obj && obj == null) continue;
                if (!target.IsAlive) continue;
                bool preparing = PlayerSkillHitContext.IsTelegraphing(target);
                if (PlayerSkillHitContext.Deal(cast.HitContext, target, cast.Damage) && cast.HitContext != null)
                    cast.HitContext.Apply(target, LastCenter, preparing);
            }
            BurstPerformed?.Invoke();
        }

        // 동물 교대는 이 컴포넌트를 끄지 않으므로 이미 예약된 폭발은 유지됩니다.
        private void OnDisable() => _pending.Clear();
    }
}
