using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class FoxLeapSkill : PlayerSkillBehaviour
    {
        [SerializeField] private FoxLeapData _leapData;
        [SerializeField] private LayerMask _targetLayers;

        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerStatCalculator _stats;
        private DamageInfo _lastDamageInfo;
        private PlayerSkillHitContext _landingContext;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        public FoxLeapData Data => _leapData;
        public override string SkillId => "FoxFireLeap";
        public override float Cooldown => _leapData != null ? _leapData.Cooldown : 0f;
        public override float SatietyCost => _leapData != null ? _leapData.SatietyCost : 0f;
        public bool IsLeaping => _movement != null && _movement.IsMotionOwnedBy(this);
        public Vector2 LastTargetPosition { get; private set; }
        public Vector2 LastLandingPosition { get; private set; }
        public float LeapStartedAt { get; private set; }
        public float LastLeapDuration { get; private set; }
        public float LastLandingRadius { get; private set; }
        public int LastLeapDamage => _lastDamageInfo.Amount;
        public event Action LeapStarted;
        public event Action LeapEnded;
        public event Action Landed;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _stats = GetComponent<PlayerStatCalculator>();
            if (_leapData == null || _targetLayers.value == 0)
            {
                Debug.LogError("FoxLeapSkill: 여우불 도약 데이터와 Enemy 대상 층을 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _movement.MotionCompleted += OnMotionCompleted;
            _movement.MotionEnded += OnMotionEnded;
        }

        public override bool CanUse(Vector2 targetPosition)
        {
            return isActiveAndEnabled && _leapData != null && _movement.isActiveAndEnabled &&
                (_health == null || _health.IsAlive) &&
                !_movement.IsPerformingAction && _leapData.MaxDistance > 0f && _leapData.Duration > 0f &&
                (targetPosition - _movement.Position).sqrMagnitude > 0.000001f;
        }

        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            Vector2 start = _movement.Position;
            Vector2 offset = Vector2.ClampMagnitude(targetPosition - start, _leapData.MaxDistance);
            if (!_movement.TryStartMotion(this, offset, offset.magnitude, _leapData.Duration, true, passThroughEnemies: true, passThroughSwamp: true)) return false;

            _landingContext = HitContext;
            LastTargetPosition = start + offset.normalized * _movement.RemainingMotionDistance;
            LeapStartedAt = Time.time;
            LastLeapDuration = Mathf.Max(0.01f, _movement.RemainingMotionTime);
            LastLandingRadius = Mathf.Max(0f, _leapData.LandingRadius);
            // 도약을 시작할 때 이번 피해를 기록해, 도중에 데이터가 바뀌어도 같은 값을 씁니다.
            _lastDamageInfo = new DamageInfo
            {
                Amount = _stats.CalculateSkillDamage(Mathf.Max(0, _leapData.BaseDamage) * Mathf.Max(0f, _leapData.DamageMultiplier)),
                Element = _leapData.Element,
                AttackName = _leapData.AttackName,
                Source = gameObject,
            };
            LeapStarted?.Invoke();
            return true;
        }

        private void OnMotionCompleted(MonoBehaviour owner)
        {
            if (owner != this) return;
            // 벽에 막혔더라도 목표점이 아닌 실제 물리 몸체의 위치에 착지합니다.
            LastLandingPosition = _movement.Position;
            ApplyLandingDamage();
            Landed?.Invoke();
        }

        private void ApplyLandingDamage()
        {
            // 정상 완료 콜백에서 한 번만 검사합니다. 원 표시 시간 동안 반복해서 때리지 않습니다.
            HitScan.Circle(LastLandingPosition, LastLandingRadius, _targetLayers, _targets);
            int hits = 0;
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object targetObject && targetObject == null) continue;
                if (!target.IsAlive || ReferenceEquals(target, _health)) continue;
                bool preparing = PlayerSkillHitContext.IsTelegraphing(target);
                if (!PlayerSkillHitContext.Deal(_landingContext, target, _lastDamageInfo)) continue;
                hits++;
                if (target.IsAlive && _landingContext?.CastElement != Element.Fire && target is Component hit)
                    hit.GetComponentInParent<IStatusReceiver>()?.ApplyStatus(new StatusRequest
                    {
                        Effect = StatusEffect.Burn,
                        Source = gameObject,
                    });
                _landingContext?.Apply(target, LastLandingPosition, preparing);
            }
            if (hits >= 3) AchievementRun.Record(gameObject, AchievementId.FoxLeap);
        }

        private void OnMotionEnded(MonoBehaviour owner)
        {
            if (owner == this) LeapEnded?.Invoke();
        }

        private void OnDisable()
        {
            if (_movement != null)
            {
                _movement.CancelMotion(this);
                _movement.MotionCompleted -= OnMotionCompleted;
                _movement.MotionEnded -= OnMotionEnded;
            }
        }
    }
}
