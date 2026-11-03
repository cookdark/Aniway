using UnityEngine;

namespace AniWay
{
    // 당기는 쪽은 요청만 하고, 벽·면역·실제 이동은 받는 쪽이 처리합니다.
    public interface IPullReceiver
    {
        // 보스 경직 점수를 생략하면 기존 넉백 점수를 사용하고, 0이면 경직을 주지 않습니다.
        bool TryPull(Vector2 center, float duration, GameObject source, float bossStaggerGauge = -1f);
    }
}
