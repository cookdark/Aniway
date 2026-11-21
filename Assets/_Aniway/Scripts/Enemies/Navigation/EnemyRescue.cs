using UnityEngine;

namespace AniWay
{
    /// <summary>끼임 구조(잡몹만): 걸으려는데 오래 거의 못 움직이면 가까운 빈칸으로 옮긴다 — 맵의 틈에 갇혀 웨이브가 안 끝나는 일을 막는다.
    /// 무엇을 셀지는 부르는 쪽이 정한다: EnemyBrain이 속박·마비·비틀거림·예고·공격·회복·등장·당김·정화를 빼고,
    /// EnemyChase가 '갈 칸이 없어 섰다'와 '멈춤 거리 밖에서 걷는데 벽에 막혔다'만 넘긴다(거리 유지·구석·지도 끝은 일부러 선 것이라 안 센다).
    /// 옮길 칸 = 몸이 들어가고 플레이어와 이어진(거리 지도 숫자가 있는) 칸 중 가장 가까운 칸. 플레이어 바로 옆·장판 위·다른 적과 겹치는 칸은 뺀다.</summary>
    public class EnemyRescue
    {
        float _since = -1f;   // 못 움직이기 시작한 시각(−1 = 재지 않음)
        Vector2 _from;

        /// <summary>구조할 때가 되었나: counting인 걸음이 RescueSeconds 동안 이어지고 그동안 RescueStillDistance 안에서만 맴돌았다.</summary>
        public bool Due(Vector2 position, bool counting, EnemyMoveRules rules)
        {
            if (!counting || rules.RescueSeconds <= 0f)
            {
                _since = -1f;
                return false;
            }
            if (_since < 0f || Vector2.Distance(position, _from) > rules.RescueStillDistance)
            {
                _since = Time.time;
                _from = position;
                return false;
            }
            if (Time.time - _since < rules.RescueSeconds) return false;
            _since = -1f;
            return true;
        }

        /// <summary>from에서 reach칸 안의 칸 중, 몸이 들어가고 플레이어와 이어졌으며 ok인 가장 가까운 칸의 가운데. 없으면 false.</summary>
        public static bool TryFindSpot(NavGrid grid, Vector2 from, int wallSteps, int reach, System.Func<Vector2, bool> ok, out Vector2 spot)
        {
            spot = from;
            float best = float.MaxValue;
            Vector2Int c = grid.CellAt(from);
            for (int y = c.y - reach; y <= c.y + reach; y++)
            {
                for (int x = c.x - reach; x <= c.x + reach; x++)
                {
                    if (grid.StepsAt(x, y, wallSteps) < 0) continue;
                    Vector2 p = grid.CellCenter(x, y);
                    float d = (p - from).sqrMagnitude;
                    if (d >= best || !ok(p)) continue;
                    best = d;
                    spot = p;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>몸을 바로 옮기고(지나가는 길 없이) 그 자리에 등장 고리를 짧게 보인다.</summary>
        public static void MoveBody(Rigidbody2D rb, Vector2 spot, EnemyMoveRules rules)
        {
            rb.position = spot;
            rb.transform.position = spot;
            RigidbodyUtil.SetVelocity(rb, Vector2.zero);
            if (rules.RescueRing != null) Object.Instantiate(rules.RescueRing, spot, Quaternion.identity).Play(rules.RescueRingSeconds);
        }
    }
}
