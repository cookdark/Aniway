using UnityEngine;

namespace AniWay
{
    /// <summary>피해를 받을 수 있는 것(플레이어 동물·적·기둥…).
    /// 공격 코드는 상대가 누구인지 모른 채 이 인터페이스만 보고 때린다. 그래서 적 공격 코드가 플레이어 코드에 의존하지 않는다.</summary>
    public interface IDamageable
    {
        /// <summary>피해를 적용한다. 무적 등으로 실제로 맞지 않았으면 false.</summary>
        bool TakeDamage(DamageInfo info);

        bool IsAlive { get; }

        /// <summary>몸의 위치. 밀어내는 방향을 계산할 때 쓴다.</summary>
        Vector2 Position { get; }
    }
}
