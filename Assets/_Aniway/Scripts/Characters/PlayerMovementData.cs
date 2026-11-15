using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Movement Data")]
    public sealed class PlayerMovementData : ScriptableObject
    {
        [Min(0f)]
        [Tooltip("초당 이동 거리. 현재 5는 기본 조작 확인을 위해 선택한 시험값입니다.")]
        public float MoveSpeed = 5f;

        [Range(0f, 1f)]
        [Tooltip("기본 공격 버튼을 누르는 동안 걷는 속도의 배율. 0.65는 평소 속도의 65%입니다.")]
        public float BasicAttackMoveMultiplier = 0.65f;
    }
}
