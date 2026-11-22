using UnityEngine;

namespace AniWay
{
    /// <summary>상태 효과 한 번의 요청. 거는 쪽(스킬·습성·교대 공격)이 채워서 받는 쪽(IStatusReceiver)에 넘긴다.
    /// 피해는 따로 TakeDamage로 준다 — 상태 효과와 피해를 섞지 않는다(팀 기준 5.1·5.4).</summary>
    public struct StatusRequest
    {
        public StatusEffect Effect;
        public bool Weak;                   // 약한 상태 효과: 지속·거리 절반, 중독 1중첩 (교대 공격)
        public int PoisonStacks;            // 중독일 때 쌓을 중첩 수 (0이면 1)
        public float DurationOverride;      // 0이면 SFR-008 기본 시간. 감지 파동의 마비 0.5초처럼 따로 정한 시간
        public float? BossGaugeOverride;    // 비어 있으면 기본 점수. 감지 파동처럼 보스 점수가 다른 경우 사용합니다.
        public Vector2 Direction;           // 넉백 방향 (길이 1). 넉백이 아니면 비워 둔다
        public GameObject Source;           // 누가 걸었나
        internal bool FromDetectionPulse;   // 실제 마비가 적용됐을 때 감지 파동 연출에 사용합니다.
    }
}
