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

        /// <summary>탄 확인: IsClear와 같지만, 벽보다 targets 층의 몸에 먼저 닿으면 통과다.
        /// 플레이어 자리(to)는 발끝이라 벽에 붙으면 끝점 둘레가 벽에 걸리지만, 실제 탄은 그 전에 몸에 맞는다.</summary>
        public static bool ReachesBody(Vector2 from, Vector2 to, float radius, float margin, LayerMask walls, LayerMask targets)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.0001f) return true;
            Vector2 dir = delta / length;
            int mask = walls.value | targets.value;
            RaycastHit2D hit = Physics2D.CircleCast(from, radius + margin, dir, length, mask);
            if (hit.collider == null || IsOn(hit.collider, targets)) return true;
            if (hit.distance > 0f) return false;
            hit = Physics2D.CircleCast(from, radius, dir, length, mask);
            return hit.collider == null || IsOn(hit.collider, targets);
        }

        // 이 콜라이더가 layers 안의 층에 있나
        static bool IsOn(Collider2D collider, LayerMask layers) => (layers.value & (1 << collider.gameObject.layer)) != 0;
    }
}
