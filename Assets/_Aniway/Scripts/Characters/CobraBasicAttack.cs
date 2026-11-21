using System;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(CobraProjectilePool))]
    public sealed class CobraBasicAttack : PlayerAttackBehaviour
    {
        [SerializeField] private CobraBasicAttackData _attackData;
        private PlayerMovement _movement;
        private CobraProjectilePool _pool;
        private PlayerHealth _health;
        private PlayerPartyController _party;
        private PlayerSkillController _skills;
        private PlayerTraits _traits;
        private PlayerStageBuffEffects _buffEffects;
        private PlayerStatCalculator _stats;
        public CobraBasicAttackData Data => _attackData;
        public override float AttackInterval => _attackData != null ? _attackData.AttackInterval : 0f;
        public Vector2 LastAttackPosition { get; private set; }
        public Vector2 LastAttackDirection { get; private set; } = Vector2.right;
        public event Action AttackPerformed;

        private void Awake()
        {
            _buffEffects = GetComponent<PlayerStageBuffEffects>();
            _movement = GetComponent<PlayerMovement>(); _pool = GetComponent<CobraProjectilePool>();
            _health = GetComponent<PlayerHealth>(); _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>();
            _traits = GetComponent<PlayerTraits>();
            _stats = GetComponent<PlayerStatCalculator>();
            if (_attackData == null)
            {
                Debug.LogError("CobraBasicAttack: 기본 공격 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public override bool TryAttack(Vector2 direction)
        {
            if (!isActiveAndEnabled || _attackData == null || !_pool.IsReady ||
                !_movement.isActiveAndEnabled || _movement.IsPerformingAction ||
                direction.sqrMagnitude < 0.000001f || (_health != null && !_health.IsAlive) ||
                (_skills != null && _skills.IsBusy) || _attackData.Speed <= 0f ||
                _attackData.Range <= 0f || _attackData.Radius <= 0f) return false;
            if (_party != null && (!_party.IsReady || _party.IsGameOver ||
                _party.CurrentSlot == null || _party.CurrentSlot.Attack != this)) return false;

            LastAttackPosition = _movement.AttackOrigin; LastAttackDirection = direction.normalized;
            var shot = new CobraProjectileShot
            {
                Damage = new DamageInfo { Amount = _stats.CalculateBasicDamage(_attackData.Damage), Element = Element.Poison,
                    AttackName = _attackData.AttackName, Source = gameObject, IsBasicAttack = true },
                Speed = _attackData.Speed, Range = _attackData.Range, Radius = _attackData.Radius,
                // 독 속성의 기본 공격이어도 중독을 자동으로 부여하지 않습니다.
                PoisonStacks = 0,
                BasicAttack = PlayerBasicAttackContext.Begin(_traits, _buffEffects, _attackData.Damage),
            };
            if (!_pool.Fire(shot, LastAttackPosition, LastAttackDirection)) return false;
            // 반복 간격과 입력은 공통 컨트롤러가 담당합니다. 한 발 발사에 한 번만 알립니다.
            if (_buffEffects != null && _buffEffects.TryGetSplitShot(shot.Damage.Amount, out int extraDamage, out Quaternion turn))
            {
                shot.Damage.Amount = extraDamage;
                shot.Damage.AttackName = "갈라지는 탄환";
                shot.Damage.IsBasicAttack = false;
                shot.BasicAttack = null;
                _pool.Fire(shot, LastAttackPosition, turn * LastAttackDirection);
            }
            AttackPerformed?.Invoke();
            return true;
        }
    }
}
