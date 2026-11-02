using UnityEngine;

namespace AniWay
{
    /// <summary>씬 창 표시(기즈모): 적을 고르면 멈춤 거리(노랑)와 공격 사거리(빨강)를 원으로 그린다.
    /// EnemyBrain이 300줄을 넘지 않게 따로 뗐다(동작은 그대로).</summary>
    static class EnemyGizmos
    {
        public static void DrawRanges(Vector3 at, EnemyData data)
        {
            if (data == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(at, data.StopDistance);
            Gizmos.color = Color.red;
            foreach (var atk in data.Attacks)
                if (atk != null) Gizmos.DrawWireSphere(at, atk.MaxRange);
        }
    }
}
