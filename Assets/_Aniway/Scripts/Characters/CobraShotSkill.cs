using System;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(80)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerAim), typeof(CobraProjectilePool))]
    public sealed class CobraShotSkill : PlayerSkillBehaviour
    {
        [SerializeField] private CobraShotData _data;
        private PlayerMovement _movement;
        private PlayerAim _aim;
        private PlayerInputReader _input;
        private PlayerHealth _health;
        private PlayerStatCalculator _stats;
        private CobraProjectilePool _pool;
        private CobraProjectileShot _pending;
        private float _fireAt;
        private Vector2 _direction;
        private bool _preparing;
        public CobraShotData Data => _data;
        public override string SkillId => "CobraVenomShot";
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public override bool IsBusy => _preparing;
        public Vector2 PreparationDirection => _direction;
        public event Action Fired;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>(); _aim = GetComponent<PlayerAim>();
            _input = GetComponent<PlayerInputReader>(); _health = GetComponent<PlayerHealth>(); _pool = GetComponent<CobraProjectilePool>();
            _stats = GetComponent<PlayerStatCalculator>();
        }
        private void OnEnable() => _movement.MotionStarted += CancelForMotion;
        private void OnDisable()
        {
            if (_movement != null) _movement.MotionStarted -= CancelForMotion;
            CancelPreparation();
        }
        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && !_preparing && _data != null &&
            _pool.IsReady && _movement.isActiveAndEnabled && !_movement.IsPerformingAction && (_health == null || _health.IsAlive);

        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            Vector2 offset = targetPosition - _movement.AttackOrigin;
            _direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : _aim.AttackDirection;
            _pending = new CobraProjectileShot
            {
                Damage = new DamageInfo { Amount = _stats.CalculateSkillDamage(_data.BaseDamage * _data.DamageMultiplier),
                    Element = Element.Poison, AttackName = _data.AttackName, Source = gameObject },
                Speed = _data.Speed, Range = _data.Range, Radius = _data.Radius, PoisonStacks = _data.PoisonStacks,
                SkillHit = HitContext,
                IsFangShot = true,
            };
            _fireAt = Time.time + Mathf.Max(0f, _data.PreparationDuration); _preparing = true;
            return true;
        }
        private void LateUpdate()
        {
            if (!_preparing) return;
            if (!_input.isActiveAndEnabled || _input.GameplayBlocked || (_health != null && !_health.IsAlive)) { CancelPreparation(); return; }
            if (Time.time < _fireAt) return;
            _preparing = false;
            if (_pool.Fire(_pending, _movement.AttackOrigin, _direction)) Fired?.Invoke();
            _pending = default;
        }
        private void CancelForMotion(MonoBehaviour owner) => CancelPreparation();
        private void CancelPreparation() { _preparing = false; _pending = default; }
    }
}
