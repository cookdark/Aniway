namespace AniWay
{
    /// <summary>버프가 바꾸는 수치 종류.
    /// 새 종류를 더해도 PlayerBuffs.IsConnected에 적용 코드를 연결하기 전까지는 후보에 나오지 않는다.</summary>
    public enum BuffStat
    {
        MaxHp,          // 최대 HP 증가
        BasicDamage,    // 기본 공격 피해 증가
        AttackSpeed,    // 기본 공격 속도 증가(1초에 치는 횟수)
        SkillPower,     // 스킬의 직접 피해·보호막량 증가
        SkillCooldown,  // 스킬 재사용 대기 감소
        SkillCost,      // 스킬 포만감 비용 감소
        SplitShot,
        FollowThrough,
        // 삭제한 버프의 번호는 비워서 기존 Unity 에셋의 값을 유지합니다.
        ReserveDash = 9,
        ShieldPulse,
        VenomBurst,
        LightStep,
        SlowHunger,
        HeartyMeal,
        PurificationReward,
        QuickDodge,
        Ricochet,
        FocusedHunt,
        HuntingFlow = 20,
        LongThreat,
        ClosePressure,
        AlternatingSkills,
        OverflowShield = 25,
    }
}
