using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/모래 파도")]
    public sealed class ScorpionSandWaveData : ScriptableObject
    {
        public Sprite GrainSprite;
        public Sprite RidgeSprite;
        public FrameFx FrontArt;
        [Min(0f)] public float FirstDelay = 5f;
        [Min(0.1f)] public float WarningSeconds = 1.2f;
        [Min(0.1f)] public float Speed = 4f;
        [Min(1)] public int Damage = 10;
        public Vector2 NormalGap = new(5f, 7f);
        public Vector2 EnragedGap = new(3f, 5f);
        [Range(0.15f, 0.45f)] public float LengthFraction = 0.32f;
        [Min(0.1f)] public float Thickness = 0.48f;
        [Min(0.5f)] public float EndClearance = 1.4f;
        [Min(0.5f)] public float SafeApproach = 2f;
    }
}
