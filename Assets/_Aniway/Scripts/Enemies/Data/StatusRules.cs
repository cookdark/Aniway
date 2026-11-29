using UnityEngine;

namespace AniWay
{
    /// <summary>적이 받는 상태 효과의 수치 한곳(명세서 SFR-008 + 프로토타입 밸런스표). 모든 적이 같은 에셋 하나를 가리킨다.
    /// 인스펙터에서 바꾸면 코드를 고치지 않고 모든 적에게 바로 적용된다. 표시 색만 '초기값'이다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/상태 효과 규칙", fileName = "StatusRules")]
    public class StatusRules : ScriptableObject
    {
        [Header("공통")]
        [Tooltip("기준 피해(명세서: 피해 비율은 기준 피해 10에 대한 비율)")]
        public float BaseDamage = 10f;
        [Tooltip("지속 피해(화상·중독)를 모아서 주는 간격(초) — 밸런스표")]
        public float DotInterval = 0.5f;
        [Tooltip("약한 상태 효과에서 지속·거리에 곱하는 값(SFR-008: 절반)")]
        public float WeakMultiplier = 0.5f;

        [Header("화상 (불) — 중첩 없이 시간 갱신")]
        public float BurnSeconds = 3f;
        [Tooltip("초당 기준 피해의 비율. 0.3 → 초당 3")]
        public float BurnDamageRatio = 0.3f;

        [Header("젖음 (물) — 시간 갱신")]
        public float WetSeconds = 3f;
        [ReductionPercent("걷는 속도")]   // 인스펙터가 지금 값으로 '몇 % 감소'를 계산해 보여 준다
        public float WetMoveMultiplier = 0.3f;

        [Header("속박 (땅) — 이동만 막고 공격은 된다")]
        public float RootSeconds = 1.5f;   // 약한 속박(교대 공격)은 WeakMultiplier를 곱한다(절반)
        [Tooltip("풀린 뒤 이 시간(초) 안에 다시 걸리면 지속에 RootRepeatMultiplier를 곱한다")]
        public float RootRepeatWindow = 3f;
        public float RootRepeatMultiplier = 0.5f;

        [Header("넉백 (바람) — 바로 민다")]
        public float KnockbackDistance = 2f;
        [Tooltip("벽·기둥에 부딪히면 기준 피해의 이 비율만큼 추가 피해. 0.8 → 8")]
        public float KnockbackWallDamageRatio = 0.8f;

        [Header("마비 (전기) — 이동·공격 불가, 하던 공격을 끊는다")]
        public float ParalyzeSeconds = 1f;
        [Tooltip("풀린 뒤 이 시간(초) 동안 마비 면역")]
        public float ParalyzeImmunitySeconds = 2f;

        [Header("중독 (독) — 쌓일 때 시간 갱신, HP를 1 아래로 내리지 않는다")]
        public float PoisonSeconds = 4f;
        [Tooltip("중첩당 초당 기준 피해의 비율. 0.1 → 중첩당 초당 1")]
        public float PoisonDamageRatio = 0.1f;
        public int PoisonMaxStacks = 5;
        [Tooltip("약한 중독의 중첩 수(SFR-008: 1)")]
        public int WeakPoisonStacks = 1;

        [Header("보스 경직 게이지 — 기본 공격과 제어 효과로 소모")]
        [Tooltip("플레이어 기본 공격이 맞을 때 깎이는 양")]
        [Min(0f)] public float BasicAttackGauge = 0.2f;
        public float RootGauge = 30f;
        public float ParalyzeGauge = 40f;
        public float KnockbackGauge = 20f;
        [Tooltip("이만큼 차면 경직한다")]
        public float GaugeToStagger = 100f;
        public float StaggerSeconds = 2f;
        [Tooltip("경직할 때마다 다음에 필요한 양에 곱한다(+50% → 1.5. 해석: 매번 1.5배)")]
        public float GaugeGrowth = 1.5f;
        [Tooltip("경직 게이지가 초당 줄어드는 양. 0이면 줄지 않는다(명세서 미정 — 초기값)")]
        public float GaugeDecayPerSecond = 0f;

        [Header("표시 — 초기값")]
        [Tooltip("몸 색에 효과 색을 섞는 정도(0이면 안 섞는다)")]
        [Range(0f, 1f)] public float TintStrength = 0.6f;
        public Color BurnColor = new Color(1f, 0.45f, 0.15f);
        public Color WetColor = new Color(0.3f, 0.6f, 1f);
        public Color RootColor = new Color(0.55f, 0.38f, 0.2f);
        public Color ParalyzeColor = new Color(1f, 0.95f, 0.25f);
        public Color PoisonColor = new Color(0.35f, 0.9f, 0.38f);
    }
}
