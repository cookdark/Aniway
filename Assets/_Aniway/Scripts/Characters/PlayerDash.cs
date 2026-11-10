using System;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(PlayerMovement))]
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] private PlayerDashData _dashData;

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private PlayerStatCalculator _stats;
        private float _nextDashTime;
        private PlayerPartyController _party;
        private PlayerTraits _traits;
        private PlayerSkillController _skills;

        public PlayerDashData Data => _dashData;
        public bool IsDashing => _movement != null && _movement.IsMotionOwnedBy(this);
        public float CooldownRemaining => Mathf.Max(0f, _nextDashTime - Time.time);
        public Vector2 LastDashDirection { get; private set; }
        public event Action DashStarted;
        public event Action DashEnded;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ResetDeveloperCooldown() => _nextDashTime = Time.time;
#endif

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            _traits = GetComponent<PlayerTraits>();
            _skills = GetComponent<PlayerSkillController>();
            if (_dashData == null)
            {
                Debug.LogError("PlayerDash: 대시 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _movement.MotionEnded += OnMotionEnded;
        }

        private void LateUpdate()
        {
            if (!_input.isActiveAndEnabled)
            {
                _movement.CancelMotion(this);
                return;
            }
            if (_input.DashPressedThisFrame) TryDash();
        }

        public bool TryDash()
        {
            if ((_party != null && (_party.SwappedThisFrame || _party.IsGameOver)) ||
                !isActiveAndEnabled || !_input.isActiveAndEnabled || _input.GameplayBlocked || !_aim.isActiveAndEnabled ||
                _dashData == null || CooldownRemaining > 0f ||
                (_movement.BossEffects != null && _movement.BossEffects.BlocksMovement))
            {
                return false;
            }

            // 시작 방향과 수치를 유지합니다. 도중에 입력이나 배율이 바뀌어도 방향은 고정입니다.
            Vector2 direction = _input.MoveInput.sqrMagnitude > 0.000001f
                ? _input.MoveInput : _aim.AimDirection;
            float traitBonus = _traits != null && _traits.HasTrait(PlayerTraitKind.WindStep) ? _traits.Data.DashDistanceIncrease : 0f;
            float distance = _stats.CalculateDashDistance(_dashData.Distance * (1f + traitBonus));
            float cooldown = _stats.CalculateDashCooldown(_dashData.Cooldown);
            if (distance <= 0f || _dashData.Duration <= 0f || direction.sqrMagnitude < 0.000001f) return false;
            // 대지 돌진처럼 허용한 스킬만 취소합니다. 대시 대기 중에는 위에서 거절합니다.
            if (_movement.IsPerformingAction && (_skills == null || !_skills.TryCancelForDash())) return false;
            if (!_movement.TryStartMotion(this, direction, distance, _dashData.Duration, true, passThroughEnemies: true)) return false;

            LastDashDirection = direction.normalized;
            _nextDashTime = Time.time + cooldown;
            DashStarted?.Invoke();
            return true;
        }

        private void OnMotionEnded(MonoBehaviour owner)
        {
            if (owner == this) DashEnded?.Invoke();
        }

        private void OnDisable()
        {
            if (_movement != null)
            {
                _movement.CancelMotion(this);
                _movement.MotionEnded -= OnMotionEnded;
            }
        }
    }
}
