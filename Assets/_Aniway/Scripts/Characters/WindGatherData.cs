using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Wind Gather Data")]
    public sealed class WindGatherData : ScriptableObject
    {
        [Min(0f)] public float SatietyCost = 15f;
        [Min(0f)] public float Cooldown = 5f;
        [Min(0f)] public float CenterDistance = 3f;
        [Min(0f)] public float Radius = 3f;
        [Tooltip("정식 수치 확정 전 사용하는 보스 경직 시험값입니다.")]
        [Min(0f)] public float BossStaggerGauge = 10f;
        [Min(0.01f)] public float PullDuration = 0.3f;
        [Min(0)] public int BaseDamage = 10;
        [Min(0f)] public float DamageMultiplier = 1f;
        public string AttackName = "돌풍 모으기";
    }
}
