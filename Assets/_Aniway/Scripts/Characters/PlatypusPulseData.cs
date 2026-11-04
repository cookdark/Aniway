using UnityEngine;
namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Platypus Pulse Data")]
    public sealed class PlatypusPulseData : ScriptableObject
    {
        [Min(0f)] public float SatietyCost = 20f;
        [Min(0f)] public float Cooldown = 10f;
        [Min(0f)] public float Radius = 4.5f;
        [Min(0)] public int BaseDamage = 10;
        [Min(0f)] public float DamageMultiplier = 1.2f;
        [Min(0.01f)] public float ParalyzeDuration = 0.5f;
        [Min(0f), Tooltip("명세 미정 항목의 시험값입니다.")] public float BossStaggerGauge = 20f;
        [Min(0.01f)] public float PreviewDuration = 0.2f;
    }
}
