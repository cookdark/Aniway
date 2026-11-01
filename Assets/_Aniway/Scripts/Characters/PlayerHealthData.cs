using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Health Data")]
    public sealed class PlayerHealthData : ScriptableObject
    {
        [Min(1)]
        [Tooltip("현재 100은 피해 연동을 위해 사용자가 선택한 시험값입니다.")]
        public int MaxHp = 100;
    }
}
