using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Dash Data")]
    public sealed class PlayerDashData : ScriptableObject
    {
        [Min(0.01f)]
        [Tooltip("벽이 없을 때의 대시 거리. 3은 사용자가 선택한 시험값입니다.")]
        public float Distance = 3f;

        [Min(0.01f)]
        [Tooltip("대시 이동 시간. 0.2초는 사용자가 선택한 시험값입니다.")]
        public float Duration = 0.2f;

        [Min(0f)]
        [Tooltip("대시 시작부터 다시 사용할 때까지의 시간. 명세서 초기값은 3초입니다.")]
        public float Cooldown = 3f;

        [Header("오리너구리 잔상 — 작은 몸체도 보이도록")]
        [Min(0.01f)] public float PlatypusAfterimageInterval = 0.03f;
        [Min(0.01f)] public float PlatypusAfterimageLifetime = 0.22f;
        [Range(0f, 1f)] public float PlatypusAfterimageOpacity = 0.65f;
    }
}
