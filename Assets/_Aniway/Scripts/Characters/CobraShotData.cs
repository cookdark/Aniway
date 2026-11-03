using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Cobra Shot Data")]
    public sealed class CobraShotData : ScriptableObject
    {
        [Min(0f)] public float SatietyCost = 20f;
        [Min(0f)] public float Cooldown = 9f;
        [Min(0f)] public float PreparationDuration = 0.2f;
        [Min(0)] public int BaseDamage = 10;
        [Min(0f)] public float DamageMultiplier = 5f;
        [Min(0.01f)] public float Speed = 20f;
        [Min(0.01f)] public float Range = 12f;
        [Min(0.01f)] public float Radius = 0.1f;
        [Min(1)] public int PoisonStacks = 3;
        public string AttackName = "독니 사격";
    }
}
