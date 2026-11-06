namespace AniWay
{
    /// <summary>적이 HP를 잃을 때 EnemyHealth가 보내는 알림의 내용(DamageReported).
    /// HP 바·피해 숫자 같은 표시는 이 알림만 듣는다 → 표시를 바꾸거나 지워도 적 코드는 그대로다.</summary>
    public struct EnemyDamageReport
    {
        /// <summary>어떻게 깎였나: 직접 피해 · 막기(껍질)로 줄어든 직접 피해 · 상태 효과 피해(화상·중독·넉백 벽 충돌).</summary>
        public enum Kind { Direct, Guarded, Status }

        public EnemyHealth Enemy;   // 맞은 적
        public string AttackName;   // 기본 공격과 습성 추가 피해를 시험 화면에서 구분한다
        public int Amount;          // 깎인 양(껍질이면 줄어든 값)
        public Kind Type;
        public StatusEffect Cause;  // Type이 Status일 때만 뜻이 있다: 화상·중독·넉백(벽 충돌)
        public int Hp;              // 깎인 뒤 HP
        public int MaxHp;
        public bool Weakened;       // 깎인 뒤 약해짐(최대의 35% 미만 — 정화할 수 있다)인가
    }
}
