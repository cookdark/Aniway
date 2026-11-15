using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(PlayerMovement))]
    public sealed class PlayerAttackController : MonoBehaviour
    {
        [SerializeField] private PlayerAttackBehaviour _attackBehaviour;

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private float _nextAttackTime;
        private PlayerPartyController _party;
        private PlayerSkillController _skills;
        private PlayerStatCalculator _stats;

        public PlayerAttackBehaviour AttackBehaviour => _attackBehaviour;
        public float CooldownRemaining => Mathf.Max(0f, _nextAttackTime - Time.time);

        // 입력이 유효하면 공격 대기 중에도 손을 떼기 전까지 감속합니다.
        internal bool IsHoldingBasicAttack =>
            isActiveAndEnabled && _input != null && _input.isActiveAndEnabled &&
            !_input.GameplayBlocked && _input.AttackHeld && _aim.isActiveAndEnabled &&
            _attackBehaviour != null && _attackBehaviour.isActiveAndEnabled &&
            (_party == null || (!_party.SwappedThisFrame && !_party.IsGameOver)) &&
            (_skills == null || !_skills.IsBusy) && !_movement.IsPerformingAction &&
            (_movement.BossEffects == null || !_movement.BossEffects.BlocksAttack);

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>();
            _stats = GetComponent<PlayerStatCalculator>();
            if (_attackBehaviour == null && _party == null)
            {
                Debug.LogError("PlayerAttackController: 사용할 공격 컴포넌트를 연결해 주세요.", this);
                enabled = false;
            }
        }

        public bool SelectAttack(PlayerAttackBehaviour attack)
        {
            if (attack != null && attack.gameObject != gameObject) return false;
            // 공격 대기는 몸체에서 유지해 교대로 공격 간격을 우회하지 않습니다.
            _attackBehaviour = attack;
            return true;
        }

        private void LateUpdate()
        {
            // 모든 동물이 같은 유지 입력을 사용하고, 실제 공격 모양만 다르게 실행합니다.
            if (!IsHoldingBasicAttack || Time.time < _nextAttackTime) return;

            // 공격 속도 버프는 기본 공격 간격만 줄입니다(습성 충전·재사용 대기는 그대로).
            float interval = Mathf.Max(0.01f, _stats.CalculateAttackInterval(_attackBehaviour.AttackInterval));
            PlayerAttackBehaviour attack = _attackBehaviour;
            if (attack.TryAttack(_aim.AttackDirection))
            {
                _nextAttackTime = Time.time + interval;
                _party?.PlayAttackMotion(attack, interval);
            }
        }
    }
}
