using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerMeleeAttack : PlayerAttackBehaviour
    {
        [SerializeField] private PlayerMeleeAttackData _attackData;
        [SerializeField] private LayerMask _targetLayers;

        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerTraits _traits;
        private PlayerStageBuffEffects _buffEffects;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();

        public PlayerMeleeAttackData Data => _attackData;
        public override float AttackInterval => _attackData != null ? _attackData.AttackInterval : 0f;
        public Vector2 LastAttackPosition { get; private set; }
        public Vector2 LastAttackDirection { get; private set; } = Vector2.right;

        public event Action AttackPerformed;

        private void Awake()
        {
            _buffEffects = GetComponent<PlayerStageBuffEffects>();
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _traits = GetComponent<PlayerTraits>();
            _stats = GetComponent<PlayerStatCalculator>();
            if (_attackData == null || _targetLayers.value == 0)
            {
                Debug.LogError("PlayerMeleeAttack: 근접 공격 데이터와 Enemy 대상 층을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public override bool TryAttack(Vector2 direction)
        {
            if (!isActiveAndEnabled || _attackData == null || direction.sqrMagnitude < 0.000001f ||
                (_health != null && !_health.IsAlive))
            {
                return false;
            }

            LastAttackPosition = _movement.AttackOrigin;
            LastAttackDirection = direction.normalized;

            // 공통 검색이 같은 IDamageable을 한 번만 넣으므로 콜라이더 수와 관계없이 한 번 때립니다.
            HitScan.Sector(LastAttackPosition, LastAttackDirection, Mathf.Max(0f, _attackData.Range),
                Mathf.Clamp(_attackData.ArcAngle, 1f, 360f) * 0.5f, _targetLayers, _targets);
            var info = new DamageInfo
            {
                Amount = _stats.CalculateBasicDamage(_attackData.Damage),
                Element = _attackData.Element,
                AttackName = _attackData.AttackName,
                Source = gameObject,
                IsBasicAttack = true,
            };
            PlayerBasicAttackContext context = PlayerBasicAttackContext.Begin(_traits, _buffEffects, _attackData.Damage);
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object targetObject && targetObject == null) continue;
                if (!target.IsAlive || target == (IDamageable)_health) continue;
                PlayerBasicAttackContext.ApplyDamage(context, target, info);
            }

            // 기본 공격 자체는 상태 효과를 만들지 않고, 명시된 습성만 별도로 적용합니다.
            context?.FinishMelee(LastAttackPosition, LastAttackDirection, info.Amount);
            AttackPerformed?.Invoke();
            return true;
        }
    }
}
