using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerStatCalculator : MonoBehaviour
    {
        private PlayerSatiety _satiety;
        internal float ContaminationMultiplier { get; private set; } = 1f;

        internal void SetContaminationPenalty(float penalty) => ContaminationMultiplier = 1f - Mathf.Clamp01(penalty);

        internal int CalculateDirectDamage(float damage) =>
            Mathf.Max(0, Mathf.RoundToInt(damage * ContaminationMultiplier));
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float DashDistanceMultiplier { get; private set; } = 1f;
        public float DashCooldownMultiplier { get; private set; } = 1f;
        public float SkillCooldownMultiplier { get; private set; } = 1f;
        public float SkillSatietyCostMultiplier { get; private set; } = 1f;
        public float MaxHpMultiplier { get; private set; } = 1f;
        // 피해·위력은 증가분으로 둡니다. 0.2면 +20%입니다.
        public float BasicDamageBonus { get; private set; }
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float SkillPowerBonus { get; private set; }

        private void Awake() => _satiety = GetComponent<PlayerSatiety>();

        public float CalculateMoveSpeed(float baseValue)
        {
            float satiety = _satiety != null ? _satiety.StatMultiplier : 1f;
            return Mathf.Max(0f, baseValue * MoveSpeedMultiplier * satiety * ContaminationMultiplier);
        }

        public float CalculateDashDistance(float baseValue)
        {
            return Mathf.Max(0f, baseValue * DashDistanceMultiplier);
        }

        public float CalculateDashCooldown(float baseValue)
        {
            return Mathf.Max(0f, baseValue * DashCooldownMultiplier);
        }

        public float CalculateSkillCooldown(float baseValue)
        {
            return Mathf.Max(0f, baseValue * SkillCooldownMultiplier);
        }

        public float CalculateSkillSatietyCost(float baseValue)
        {
            return Mathf.Max(0f, baseValue * SkillSatietyCostMultiplier);
        }

        // 기본 공격 한 번의 피해입니다. 최종타 같은 다른 피해 배율과는 곱하지 않고 증가분끼리 더합니다.
        // 예: 피해 8, 최종타 1.75배, 버프 +20% → 8 × (1 + 0.75 + 0.2) = 15.6 → 16
        public int CalculateBasicDamage(float baseDamage, float damageMultiplier = 1f)
        {
            return CalculateDirectDamage(baseDamage * (damageMultiplier + BasicDamageBonus));
        }

        // 공격 속도는 1초에 치는 횟수라서 간격을 나눕니다. 예: 0.4초 ÷ 1.15 = 약 0.35초
        public float CalculateAttackInterval(float baseInterval)
        {
            return Mathf.Max(0f, baseInterval / Mathf.Max(0.01f, AttackSpeedMultiplier));
        }

        // 스킬의 위력입니다. 직접 피해에는 CalculateSkillDamage를 사용합니다.
        // 벽 충돌 같은 추가 배율과 스킬 위력 증가분은 더해서 적용합니다.
        // 예: 내려찍기 30, 벽 1.5배, 버프 +20% → 30 × (1 + 0.5 + 0.2) = 51
        public int CalculateSkillPower(float skillValue, float damageMultiplier = 1f)
        {
            return Mathf.Max(0, Mathf.RoundToInt(skillValue * (damageMultiplier + SkillPowerBonus)));
        }

        public int CalculateSkillDamage(float skillValue, float damageMultiplier = 1f) =>
            CalculateDirectDamage(skillValue * (damageMultiplier + SkillPowerBonus));

        public void SetSkillMultipliers(float cooldown, float satietyCost)
        {
            SkillCooldownMultiplier = Mathf.Max(0f, cooldown);
            SkillSatietyCostMultiplier = Mathf.Max(0f, satietyCost);
        }

        // 이후 버프 담당 코드가 계산한 최종 배율을 받습니다. 중첩 규칙을 여기서 정하지 않습니다.
        // 같은 값을 다시 설정해도 누적되지 않고, 모두 1로 설정하면 기본값으로 돌아갑니다.
        public void SetMovementMultipliers(float moveSpeed, float dashDistance, float dashCooldown)
        {
            MoveSpeedMultiplier = Mathf.Max(0f, moveSpeed);
            DashDistanceMultiplier = Mathf.Max(0f, dashDistance);
            DashCooldownMultiplier = Mathf.Max(0f, dashCooldown);
        }

        // 버프 목록(PlayerBuffs)이 다시 계산한 값을 받습니다. 배율은 1, 증가분은 0이면 기본값입니다.
        public void SetCombatMultipliers(float maxHp, float basicDamageBonus, float attackSpeed, float skillPowerBonus)
        {
            MaxHpMultiplier = Mathf.Max(0f, maxHp);
            BasicDamageBonus = Mathf.Max(0f, basicDamageBonus);
            AttackSpeedMultiplier = Mathf.Max(0.01f, attackSpeed);
            SkillPowerBonus = Mathf.Max(0f, skillPowerBonus);
        }
    }
}
