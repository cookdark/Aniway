namespace AniWay
{
    // 스킬과 습성이 적의 구체적인 구현을 몰라도 예고 중인지 확인하는 약속입니다.
    public interface ICombatState
    {
        bool IsBoss { get; }
        bool IsTelegraphing { get; }
    }
}
