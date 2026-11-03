using UnityEngine;

namespace AniWay
{
    // 당기는 쪽은 요청만 하고, 벽·면역·실제 이동은 받는 쪽이 처리합니다.
    public interface IPullReceiver
    {
        bool TryPull(Vector2 center, float duration, GameObject source);
    }
}
