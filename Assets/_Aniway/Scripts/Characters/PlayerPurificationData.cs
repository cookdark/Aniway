using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Purification Data")]
    public sealed class PlayerPurificationData : ScriptableObject
    {
        [Min(0.01f)] public float Radius = 2f;
        [Min(0.01f)] public float Duration = 1.2f;
        [Range(0f, 1f)] public float TargetSpeedMultiplier = 0.35f;
        [Min(0)] public int PartyHealing = 10;
    }
}
