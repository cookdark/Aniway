using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerAim))]
    public sealed class WindGatherSkill : PlayerSkillBehaviour
    {
        [SerializeField] private WindGatherData _data;
        [SerializeField] private LayerMask _targetLayers;
        private PlayerMovement _movement;
        private PlayerAim _aim;
        private PlayerHealth _health;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        public WindGatherData Data => _data;
        public override string SkillId => "RoadrunnerWindGather";
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public Vector2 LastCenter { get; private set; }
        public float LastRadius { get; private set; }
        public event Action Performed;
        internal event Action<Vector2> HitConfirmed;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>(); _aim = GetComponent<PlayerAim>(); _health = GetComponent<PlayerHealth>();
            _stats = GetComponent<PlayerStatCalculator>();
        }

        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && _data != null &&
            _targetLayers.value != 0 && _movement.isActiveAndEnabled && !_movement.IsPerformingAction &&
            (_health == null || _health.IsAlive) && _data.PullDuration > 0f;

        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            Vector2 offset = targetPosition - _movement.Position;
            Vector2 direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : _aim.AimDirection;
            LastCenter = _movement.Position + direction * Mathf.Max(0f, _data.CenterDistance);
            LastRadius = Mathf.Max(0f, _data.Radius);
            HitScan.Circle(LastCenter, LastRadius, _targetLayers, _targets);
            var damage = new DamageInfo { Amount = _stats.CalculateSkillDamage(_data.BaseDamage * _data.DamageMultiplier),
                Element = Element.Wind, AttackName = _data.AttackName, Source = gameObject };
            PlayerSkillHitContext context = HitContext;
            int pulled = 0;
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object obj && obj == null) continue;
                if (!target.IsAlive) continue;
                bool preparing = PlayerSkillHitContext.IsTelegraphing(target);
                if (!PlayerSkillHitContext.Deal(context, target, damage)) continue;
                HitConfirmed?.Invoke(target.Position);
                if (!target.IsAlive) continue;
                if (target is Component component)
                {
                    var receiver = component.GetComponentInParent<IPullReceiver>();
                    if (receiver != null && receiver.TryPull(LastCenter, _data.PullDuration, gameObject, _data.BossStaggerGauge) &&
                        receiver is EnemyBrain) pulled++;
                }
                if (context != null) context.Apply(target, LastCenter, preparing);
            }
            // 이미 보낸 당김 요청은 플레이어가 움직이거나 교대해도 같은 중심에서 끝납니다.
            if (pulled >= 4) AchievementRun.Record(gameObject, AchievementId.WindGather);
            Performed?.Invoke();
            return true;
        }
    }
}
