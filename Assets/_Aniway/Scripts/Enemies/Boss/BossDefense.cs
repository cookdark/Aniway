namespace AniWay
{
    /// <summary>보스가 받는 피해가 줄어든 동안(격앙)인가 — 연출(체력 막대 색·피해 숫자·맞은 자리 불꽃·막힘 소리)이 모두 같은 기준으로 묻는다.
    /// 피해를 줄이는 계산은 EnemyHealth가 하고, 여기는 보스의 감소율을 읽기만 한다.</summary>
    public static class BossDefense
    {
        /// <summary>이 적이 지금 피해를 덜 받는 보스인가.</summary>
        public static bool IsOn(EnemyHealth enemy) =>
            enemy != null && enemy.TryGetComponent(out BossBrain boss) && boss.EnragedDamageReduction > 0f;

        /// <summary>줄어든 직접 피해인가(지속 피해·껍질 피해는 아니다).</summary>
        public static bool Reduced(EnemyDamageReport report) =>
            report.Type == EnemyDamageReport.Kind.Direct && report.Amount > 0 && IsOn(report.Enemy);
    }
}
