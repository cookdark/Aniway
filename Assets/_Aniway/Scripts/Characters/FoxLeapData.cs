using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Fox Leap Data")]
    public sealed class FoxLeapData : ScriptableObject
    {
        [Min(0.01f)] public float MaxDistance = 5f;
        [Min(0.01f)] public float Duration = 0.4f;
        [Min(0f)] public float Cooldown = 6f;
        [Min(0f)] public float SatietyCost = 15f;
        [Min(0.01f)] public float LandingRadius = 2f;

        [Min(0f)]
        [Tooltip("몸체와 별개로 그림만 들어 올리는 임시 연출 높이입니다.")]
        public float VisualHeight = 0.6f;

        [Min(0.01f)]
        [Tooltip("착지 범위를 보여 주는 시간입니다. 피해 판정 시간이 아닙니다.")]
        public float LandingPreviewDuration = 0.2f;
    }
}
