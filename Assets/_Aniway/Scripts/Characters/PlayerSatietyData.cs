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

        [Min(0f), Tooltip("조작 중인 동물이 게임 시간 1초마다 잃는 포만감입니다.")]
        public float ActiveDrainPerSecond = 0.7f;
        [Min(0f), Tooltip("대기 중인 동물이 게임 시간 1초마다 잃는 포만감입니다.")]
        public float ReserveDrainPerSecond = 0.3f;

        [Range(0f, 1f), Tooltip("포만감이 0일 때 이동 속도와 주는 피해에 곱하는 값입니다.")]
        public float DepletedMultiplier = 0.5f;
    }
}
