using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Trait Data")]
    public sealed class PlayerTraitData : ScriptableObject
    {
        [Min(0.01f)] public float FoxTargetRadius = 6f;
        [Min(0)] public int FoxDamage = 10;
        [Min(0.01f)] public float FoxSpeed = 10f;
        [Min(0.01f)] public float FoxLifetime = 3f;
        [Header("큰길달리기새 습성 — 대시 2연속(시험값)")]
        [Tooltip("이 습성이 있을 때 대시 거리에 곱하는 값. 연속으로 쓰는 대신 짧다(3m × 0.85 ≈ 2.5m)")]
        [Min(0.01f)] public float ChainDashDistanceMultiplier = 0.85f;
        [Tooltip("대시가 끝난 순간 이동 속도에 더하는 비율(0.5 = +50%). 아래 시간 동안 0까지 줄어든다")]
        [Min(0f)] public float AfterDashSpeedBonus = 0.5f;
        [Min(0.01f)] public float AfterDashSpeedSeconds = 1f;
        [Tooltip("대시로 지나간 적에게 주는 피해(기본 × 배율)")]
        [Min(0)] public int DashBaseDamage = 10;
        [Min(0f)] public float DashDamageMultiplier = 0.8f;
        [Min(1)] public int PoisonStacks = 1;
        [Min(1f)] public float PurificationSpeedMultiplier = 1.25f;
        [Min(0.01f)] public float ImpactChargeDistance = 6f;
        [Min(0.01f)] public float ImpactRadius = 1.5f;
        [Min(1)] public int ImpactDamage = 8;
        [Min(0.01f)] public float ImpactPreviewDuration = 0.2f;
        [Min(1)] public int OpeningDamage = 5;
    }
}
