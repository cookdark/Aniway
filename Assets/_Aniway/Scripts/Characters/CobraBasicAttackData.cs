using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Cobra Basic Attack Data")]
    public sealed class CobraBasicAttackData : ScriptableObject
    {
        [Min(0)] public int Damage = 8;
        [Min(0.01f)] public float AttackInterval = 0.4f;
        [Min(0.01f)] public float Range = 8f;
        [Min(0.01f)] public float Speed = 12f;
        [Min(0.01f)] public float Radius = 0.1f;
        public string AttackName = "코브라 기본 사격";
    }
}
