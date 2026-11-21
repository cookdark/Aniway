using System;
using UnityEngine;

namespace AniWay
{
    // 한 몸체에 동물별 데이터로 여러 개 연결할 수 있습니다. 현재 슬롯의 공격만 켜집니다.
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerBasicProjectilePool))]
    public sealed class PlayerRangedAttack : PlayerAttackBehaviour
    {
        [SerializeField] private PlayerRangedAttackData _attackData;
        private PlayerMovement _movement;
        private PlayerBasicProjectilePool _pool;
        private PlayerHealth _health;
        private PlayerPartyController _party;
        private PlayerSkillController _skills;
        private PlayerTraits _traits;
        private PlayerStageBuffEffects _buffEffects;
        private PlayerStatCalculator _stats;
        public PlayerRangedAttackData Data => _attackData;
        public override float AttackInterval => _attackData != null ? _attackData.AttackInterval : 0f;
        public Vector2 LastAttackPosition { get; private set; }
        public Vector2 LastAttackDirection { get; private set; } = Vector2.right;
        public event Action AttackPerformed;

        private void Awake()
        {
            _buffEffects = GetComponent<PlayerStageBuffEffects>();
            _movement = GetComponent<PlayerMovement>(); _pool = GetComponent<PlayerBasicProjectilePool>();
            _health = GetComponent<PlayerHealth>(); _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>(); _traits = GetComponent<PlayerTraits>();
            _stats = GetComponent<PlayerStatCalculator>();
            if (_attackData == null)
            {
                Debug.LogError("PlayerRangedAttack: 이 동물의 기본 공격 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public override bool TryAttack(Vector2 direction)
        {
            if (!isActiveAndEnabled || _attackData == null || !_pool.IsReady || !_movement.isActiveAndEnabled ||
                _movement.IsPerformingAction || direction.sqrMagnitude < 0.000001f ||
                (_health != null && !_health.IsAlive) || (_skills != null && _skills.IsBusy) ||
                _attackData.Range <= 0f || _attackData.Speed <= 0f || _attackData.Radius <= 0f) return false;
            if (_party != null && (!_party.IsReady || _party.IsGameOver ||
                _party.CurrentSlot == null || _party.CurrentSlot.Attack != this)) return false;

            LastAttackPosition = _movement.AttackOrigin; LastAttackDirection = direction.normalized;
            var shot = new PlayerBasicProjectileShot
            {
                Damage = new DamageInfo { Amount = _stats.CalculateBasicDamage(_attackData.Damage), Element = _attackData.Element,
                    AttackName = _attackData.AttackName, Source = gameObject, IsBasicAttack = true },
                Speed = _attackData.Speed, Range = _attackData.Range, Radius = _attackData.Radius,
                SplashRadius = Mathf.Max(0f, _attackData.SplashRadius), SplashPreviewDuration = _attackData.SplashPreviewDuration,
                Color = _attackData.ProjectileColor,
                VisualElement = _attackData.Element,
                BasicAttack = PlayerBasicAttackContext.Begin(_traits, _buffEffects, _attackData.Damage),
            };
            int count = Mathf.Clamp(_attackData.ProjectileCount, 1, 32);
            float spread = Mathf.Clamp(_attackData.SpreadAngle, 0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : -spread * 0.5f + spread * i / (count - 1);
                Vector2 pelletDirection = Quaternion.Euler(0f, 0f, angle) * LastAttackDirection;
                _pool.Fire(shot, LastAttackPosition, pelletDirection);
            }
            // 산탄이 여러 발이어도 입력의 반복 간격과 공격 알림은 한 번만 처리합니다.
            if (_buffEffects != null && _buffEffects.TryGetSplitShot(shot.Damage.Amount, out int extraDamage, out Quaternion turn))
            {
                shot.Damage.Amount = extraDamage;
                shot.Damage.AttackName = "갈라지는 탄환";
                shot.Damage.IsBasicAttack = false;
                shot.BasicAttack = null;
                shot.SplashRadius = 0f;
                _pool.Fire(shot, LastAttackPosition, turn * LastAttackDirection);
            }
            AttackPerformed?.Invoke();
            return true;
        }
    }
}
