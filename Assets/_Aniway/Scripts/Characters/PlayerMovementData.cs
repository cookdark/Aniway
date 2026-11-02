using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Movement Data")]
    public sealed class PlayerMovementData : ScriptableObject
    {
        [Min(0f)]
        [Tooltip("초당 이동 거리. 현재 5는 기본 조작 확인을 위해 선택한 시험값입니다.")]
        public float MoveSpeed = 5f;
    }
}
