using UnityEngine;

namespace AniWay
{
    // 동물별 공격은 이 약속을 구현합니다. 입력과 반복 간격은 컨트롤러가 맡습니다.
    public abstract class PlayerAttackBehaviour : MonoBehaviour
    {
        public abstract float AttackInterval { get; }

        // 실제로 공격을 시작했으면 true를 돌려줍니다.
        public abstract bool TryAttack(Vector2 direction);
    }
}
