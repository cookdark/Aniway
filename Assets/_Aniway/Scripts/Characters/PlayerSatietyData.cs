using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Satiety Data")]
    public sealed class PlayerSatietyData : ScriptableObject
    {
        [Min(0f)] public float Maximum = 100f;

        [Min(0f)]
        [Tooltip("이번 한 마리 시험은 100으로 시작합니다. 현재 포만감은 이 에셋에 저장하지 않습니다.")]
        public float InitialSatiety = 100f;
    }
}
