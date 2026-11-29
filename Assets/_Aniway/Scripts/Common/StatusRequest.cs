using UnityEngine;

namespace AniWay
{
    /// <summary>상태 효과 한 번의 요청. 거는 쪽(스킬·습성·교대 공격)이 채워서 받는 쪽(IStatusReceiver)에 넘긴다.
    /// 피해는 따로 TakeDamage로 준다 — 상태 효과와 피해를 섞지 않는다(팀 기준 5.1·5.4).</summary>
    public struct StatusRequest
    {
        public StatusEffect Effect;
        public bool Weak;                   // 약한 상태 효과: 지속(마비 제외)·거리 절반, 중독 1중첩 (교대 공격)
        public int PoisonStacks;            // 중독일 때 쌓을 중첩 수 (0이면 1)
        public float DurationOverride;      // 별도로 지정한 지속 시간. 0이면 상태 효과의 기본 시간
        public float? BossGaugeOverride;    // 비어 있으면 기본 점수. 감지 파동처럼 보스 점수가 다른 경우 사용합니다.
        internal bool SuppressAttackCancelFx; // 감지 파동으로 마비되면 머리 위 기절 표시만 띄운다
        public Vector2 Direction;           // 넉백 방향 (길이 1). 넉백이 아니면 비워 둔다
        public GameObject Source;           // 누가 걸었나
    }
}
