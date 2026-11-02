namespace AniWay
{
    /// <summary>상태 효과를 받을 수 있는 것(잡몹·보스…). 거는 쪽은 상대가 누구인지 모른 채 이 약속만 보고 요청한다.
    /// 면역·중첩·시간 갱신·보스 경직 게이지 전환은 받는 쪽이 정한다(팀 기준 5.4).</summary>
    public interface IStatusReceiver
    {
        /// <summary>상태 효과를 요청한다. 실제로 걸렸으면 true(면역 등으로 안 걸렸으면 false).</summary>
        bool ApplyStatus(StatusRequest request);
    }
}
