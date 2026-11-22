using System;
using System.Collections.Generic;
using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement), typeof(PlayerHealth))]
    public sealed class PlatypusPulseSkill : PlayerSkillBehaviour
    {
        [SerializeField] private PlatypusPulseData _data;
        [SerializeField] private LayerMask _targetLayers;
        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        public PlatypusPulseData Data => _data;
        public override string SkillId => "PlatypusDetectionPulse";
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        public Vector2 LastCenter { get; private set; }
        public float LastRadius { get; private set; }
        public event Action Performed;
        internal event Action<Vector2> AttackCancelled;
        private void Awake() { _movement = GetComponent<PlayerMovement>(); _health = GetComponent<PlayerHealth>(); _stats = GetComponent<PlayerStatCalculator>(); }
        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && _data != null && _health.IsAlive &&
            _movement.isActiveAndEnabled && !_movement.IsPerformingAction && _targetLayers.value != 0;
        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            LastCenter = _movement.Position; LastRadius = Mathf.Max(0f, _data.Radius);
            // 벽 너머의 적도 원형 검색에 포함합니다.
            HitScan.Circle(LastCenter, LastRadius, _targetLayers, _targets);
            var info = new DamageInfo { Amount = _stats.CalculateSkillDamage(_data.BaseDamage * _data.DamageMultiplier),
                Element = Element.Electric, AttackName = "감지 파동", Source = gameObject };
            PlayerSkillHitContext context = HitContext;
            int cancelled = 0;
            foreach (var target in _targets)
            {
                if (target is UnityEngine.Object obj && obj == null) continue;
                if (!target.IsAlive) continue;
                var component = target as Component;
                var combat = component != null ? component.GetComponentInParent<ICombatState>() : null;
                // 피해로 약해짐 비틀거림이 발생해도, 적중 직전의 예고 상태를 기준으로 합니다.
                bool preparing = combat != null && combat.IsTelegraphing;
                bool boss = combat != null && combat.IsBoss;
                if (!PlayerSkillHitContext.Deal(context, target, info) || !target.IsAlive) continue;
                if (preparing && component != null)
                {
                    var receiver = component.GetComponentInParent<IStatusReceiver>();
                    if (receiver != null && receiver.ApplyStatus(new StatusRequest { Effect = StatusEffect.Paralyze,
                        DurationOverride = _data.ParalyzeDuration, BossGaugeOverride = boss ? _data.BossStaggerGauge : (float?)null,
                        Source = gameObject, FromDetectionPulse = true })
                        && !boss)
                    {
                        cancelled++;
                        AttackCancelled?.Invoke(target.Position);
                    }
                }
                if (context != null) context.Apply(target, LastCenter, preparing);
            }
            if (cancelled >= 2) AchievementRun.Record(gameObject, AchievementId.DetectionPulse);
            Performed?.Invoke(); return true;
        }
    }
}
