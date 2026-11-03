using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Roadrunner Attack Data")]
    public sealed class RoadrunnerAttackData : ScriptableObject
    {
        [Min(0)] public int Damage = 8;
        [Min(0.01f)] public float AttackInterval = 0.2f;
        [Min(0.01f)] public float Range = 1f;
        [Min(0.01f)] public float Width = 0.3f;

        [Min(1), InspectorName("강화 공격 준비 적중 횟수"), Tooltip("피해 판정이 승인된 기본 공격 횟수입니다. 여러 적을 맞혀도 한 번만 누적합니다.")]
        public int NormalSwingsBeforeFinisher = 4;
        [UnityEngine.Range(1.5f, 2f)] public float FinisherMultiplier = 1.75f;
        public Element Element = Element.Wind;
        public string AttackName = "큰길달리기새 찌르기";

        [Min(0.01f)] public float PreviewDuration = 0.12f;
        [Min(0.01f)] public float FinisherPreviewDuration = 0.16f;
    }
}
