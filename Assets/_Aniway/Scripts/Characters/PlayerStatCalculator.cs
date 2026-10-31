using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerStatCalculator : MonoBehaviour
    {
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float DashDistanceMultiplier { get; private set; } = 1f;
        public float DashCooldownMultiplier { get; private set; } = 1f;
        public float SkillCooldownMultiplier { get; private set; } = 1f;
        public float SkillSatietyCostMultiplier { get; private set; } = 1f;

        public float CalculateMoveSpeed(float baseValue)
        {
            return Mathf.Max(0f, baseValue * MoveSpeedMultiplier);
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
    }
}
