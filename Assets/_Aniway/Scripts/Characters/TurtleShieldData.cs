using UnityEngine;
namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Turtle Shield Data")]
    public sealed class TurtleShieldData : ScriptableObject
    {
        [Min(0)] public int ShieldAmount = 10;
        [Min(0.01f)] public float Duration = 2f;
        [Min(0f)] public float BurstDelay = 2f;
        [Min(0f)] public float BurstRadius = 1f;
        [Min(0)] public int BurstDamage = 10;
        [Min(0f)] public float PreviewDuration = 0.2f;
        [Min(0f)] public float SatietyCost = 15f;
        [Min(0f)] public float Cooldown = 9f;
    }
}
