using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Trait Data")]
    public sealed class PlayerTraitData : ScriptableObject
    {
        [Min(0.01f)] public float FoxChargeInterval = 8f;
        [Min(0)] public int FoxDamage = 10;
        [Min(0.01f)] public float FoxSpeed = 10f;
        [Min(0.01f)] public float FoxLifetime = 3f;
        [Min(0f)] public float DashDistanceIncrease = 0.4f;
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
