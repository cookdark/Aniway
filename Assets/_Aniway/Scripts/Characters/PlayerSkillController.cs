using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(75)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerSatiety), typeof(PlayerStatCalculator))]
    public sealed class PlayerSkillController : MonoBehaviour
    {
        [SerializeField] private PlayerSkillBehaviour _skillBehaviour;

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private PlayerSatiety _satiety;
        private PlayerStatCalculator _stats;
        private PlayerSkillBehaviour _lastUsedSkill;
        private PlayerPartyController _party;
        private readonly Dictionary<string, float> _nextUseTimes = new Dictionary<string, float>();

        public bool IsBusy => _skillBehaviour != null && _skillBehaviour.IsBusy;
        public PlayerSkillBehaviour SelectedSkill => _skillBehaviour;
        public float CooldownRemaining => _skillBehaviour != null
            ? GetCooldownRemaining(_skillBehaviour.SkillId) : 0f;
        public event Action<PlayerSkillBehaviour> SkillUsed;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            _satiety = GetComponent<PlayerSatiety>();
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            if (_skillBehaviour == null && _party == null)
            {
                Debug.LogError("PlayerSkillController: 사용할 스킬 컴포넌트를 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (_input.isActiveAndEnabled && _input.SkillPressedThisFrame) TryUseSelectedSkill();
        }

        public float GetCooldownRemaining(string skillId)
        {
            return !string.IsNullOrEmpty(skillId) && _nextUseTimes.TryGetValue(skillId, out float nextTime)
                ? Mathf.Max(0f, nextTime - Time.time) : 0f;
        }

        // 이후 Q 선택이나 동물 교대가 이 연결을 바꿔도 기존 스킬의 대기는 유지합니다.
        public bool SelectSkill(PlayerSkillBehaviour skill)
        {
            if (IsBusy) return false;
            if (skill != null && (skill.gameObject != gameObject || string.IsNullOrEmpty(skill.SkillId))) return false;
            _skillBehaviour = skill;
            return true;
        }

        public bool TryUseSelectedSkill()
        {
            if (_input.GameplayBlocked) return false;
            PlayerSkillBehaviour skill = _skillBehaviour;
            // 진행 중 재입력은 새 사용이 아니므로 비용과 대기를 추가하지 않습니다.
            if (IsBusy)
            {
                if (!isActiveAndEnabled || !_input.isActiveAndEnabled ||
                    (_party != null && (_party.SwappedThisFrame || _party.IsGameOver))) return false;
                return skill.TryHandleReinput();
            }
            if ((_party != null && (_party.SwappedThisFrame || _party.IsSkillLocked || _party.IsGameOver)) ||
                !isActiveAndEnabled || !_input.isActiveAndEnabled || !_aim.isActiveAndEnabled ||
                !_aim.HasAimTarget || _movement.IsPerformingAction || !_satiety.isActiveAndEnabled ||
                IsBusy || skill == null || !skill.isActiveAndEnabled || string.IsNullOrEmpty(skill.SkillId) ||
                GetCooldownRemaining(skill.SkillId) > 0f)
            {
                return false;
            }

            float cost = _stats.CalculateSkillSatietyCost(skill.SatietyCost);
            float cooldown = _stats.CalculateSkillCooldown(skill.Cooldown);
            Vector2 target = _aim.AimWorldPosition;
            if (!_satiety.CanSpend(cost) || !skill.CanUse(target)) return false;

            // 시작 전에 비용을 확보하고, 동작 시작에 실패하면 즉시 돌려줍니다.
            if (!_satiety.TrySpend(cost)) return false;
            if (!skill.TryUse(target))
            {
                _satiety.Restore(cost);
                return false;
            }

            _lastUsedSkill = skill;
            _nextUseTimes[skill.SkillId] = Time.time + cooldown;
            SkillUsed?.Invoke(skill);
            return true;
        }

        public bool TryCancelForDash()
        {
            if (_skillBehaviour == null || !IsBusy || !_skillBehaviour.AllowsDashCancel) return false;
            _skillBehaviour.CancelForDash();
            return !IsBusy && !_movement.IsPerformingAction;
        }

        private void OnDisable()
        {
            if (_movement != null && _lastUsedSkill != null) _movement.CancelMotion(_lastUsedSkill);
        }
    }
}
