using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Ranged Attack Data")]
    public sealed class PlayerRangedAttackData : ScriptableObject
    {
        [Min(0)] public int Damage;
        public Element Element;
        public string AttackName = "기본 사격";
        [Min(0.01f)] public float AttackInterval = 1f;
        [Min(0.01f)] public float Range = 1f;
        [Min(0.01f)] public float Speed = 1f;
        [Min(0.01f)] public float Radius = 0.1f;
        [UnityEngine.Range(1, 32)] public int ProjectileCount = 1;
        [UnityEngine.Range(0f, 360f)] public float SpreadAngle;
        [Min(0f), Tooltip("0이면 폭발하지 않습니다. 직격 대상은 폭발 피해에서 제외합니다.")]
        public float SplashRadius;
        [Min(0.01f)] public float SplashPreviewDuration = 0.12f;
        public Color ProjectileColor = Color.white;
    }
}
