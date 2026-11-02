using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Swap Data")]
    public sealed class PlayerSwapData : ScriptableObject
    {
        [Min(0f)] public float ManualCooldown = 2f;
        [Min(0f)] public float SkillLockDuration = 1f;
        [Min(0f)] public float ManualInvulnerability = 0.3f;
        [Min(0f)] public float AutomaticInvulnerability = 1f;
        [Min(0f)] public float AttackRadius = 2f;
        [Min(0)] public int BaseDamage = 10;
        [Min(0f)] public float AttackMultiplier = 0.8f;
        public string AttackName = "교대 공격";

        [Min(0.01f)]
        [Tooltip("공격이 끝난 위치에 범위를 보여 주는 시간입니다. 피해 판정 시간이 아닙니다.")]
        public float AttackPreviewDuration = 0.2f;
    }
}
