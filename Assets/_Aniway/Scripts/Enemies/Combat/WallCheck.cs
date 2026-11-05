using UnityEngine;

namespace AniWay
{
    /// <summary>굵은 길 확인: 원을 from에서 to까지 밀어 봐서 벽에 안 걸리는지 본다.
    /// 가는 선은 모서리를 스쳐도 통과하지만, 굵기가 있는 탄과 몸은 거기서 걸린다.</summary>
    public static class WallCheck
    {
        /// <summary>radius + margin 굵기로 확인한다. 출발부터 겹치면(벽 옆에 서 있으면) 여유를 빼고 radius로만 다시 본다 —
        /// 벽을 따라가거나 벽에서 멀어지는 길까지 막힌 것으로 치지 않으려고.</summary>
        public static bool IsClear(Vector2 from, Vector2 to, float radius, float margin, LayerMask walls)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.0001f) return true;
            Vector2 dir = delta / length;
            RaycastHit2D hit = Physics2D.CircleCast(from, radius + margin, dir, length, walls);
            if (hit.collider == null) return true;
            if (hit.distance > 0f) return false;
            return Physics2D.CircleCast(from, radius, dir, length, walls).collider == null;
        }
    }
}
