using UnityEngine;
namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Rhino Charge Data")]
    public sealed class RhinoChargeData : ScriptableObject
    {
        [Min(0f)] public float SatietyCost = 20f;
        [Min(0f)] public float Cooldown = 9f;
        [Min(0.01f)] public float PreparationDuration = 0.3f;
        [Min(0.01f)] public float Distance = 7f;
        [Min(0.01f)] public float Speed = 12f;
        [Min(0)] public int BaseDamage = 10;
        [Min(0f)] public float PathMultiplier = 1f;
        [Min(0f)] public float SlamMultiplier = 3f;
        [Min(0f)] public float SlamRadius = 2.5f;
        [Min(0f)] public float WallDamageMultiplier = 1.5f;
        [Min(0f)] public float WallRadiusBonus = 1f;
        [UnityEngine.Range(0f, 1f)] public float DamageTakenMultiplier = 0.5f;
        [Min(0.01f)] public float PreviewDuration = 0.2f;
    }
}
