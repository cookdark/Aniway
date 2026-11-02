namespace AniWay
{
    /// <summary>상태 효과 종류. 명세서 SFR-008 표의 순서(불·물·땅·바람·전기·독)와 같다 — 속성(Element)의 순서와도 같다.
    /// 화상(불) · 젖음(물) · 속박(땅) · 넉백(바람) · 마비(전기) · 중독(독).</summary>
    public enum StatusEffect
    {
        Burn,       // 화상 — 불
        Wet,        // 젖음 — 물
        Root,       // 속박 — 땅
        Knockback,  // 넉백 — 바람
        Paralyze,   // 마비 — 전기
        Poison,     // 중독 — 독
    }
}
