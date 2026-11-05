using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Farewell Data")]
    public sealed class PlayerFarewellData : ScriptableObject
    {
        [Min(0.01f)] public float ConsumedPullDuration = 0.3f;
        [Min(1)] public int ConsumedPoisonStacks = 1;
        [Min(1)] public int MaxBlessings = 2;
        [Min(1)] public int BlessingHp = 30;
        [Min(0f)] public float BlessingInvulnerability = 1.5f;
    }
}
