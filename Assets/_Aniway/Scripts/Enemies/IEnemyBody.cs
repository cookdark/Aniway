using UnityEngine;

namespace AniWay
{
    /// <summary>HP(EnemyHealth)와 상태 효과(EnemyStatus)가 몸의 두뇌에게 바라는 약속.
    /// 잡몹 두뇌(EnemyBrain)와 보스 두뇌(BossBrain)가 같은 HP·상태 효과 코드를 함께 쓰려고 둔다.</summary>
    public interface IEnemyBody
    {
        EnemyData Data { get; }
        bool IsBoss { get; }
        /// <summary>돌진·도약처럼 넉백을 받지 않는 동작 중인가.</summary>
        bool IsSuperArmor { get; }
        LayerMask WallLayers { get; }
        bool isActiveAndEnabled { get; }

        /// <summary>행동 정지. 마비·비틀거림·보스 경직·돌진 벽 빈틈이 부른다.</summary>
        void Stun(float seconds, EnemyBrain.StunReason reason);

        /// <summary>쓰러짐·정화 완료. 모든 행동을 멈추고 몸 충돌을 끈다.</summary>
        void OnDied();
    }
}
