using UnityEngine;

namespace AniWay
{
    /// <summary>따라가기 계산(D1-B2). 벽이 가리지 않으면 직선으로, 가리면 방의 거리 지도(NavGrid)를 따라 돌아간다.
    /// 보이고 멈춤 거리 안이면 멈추고, 원거리형은 너무 가까우면 거리 지도에서 숫자가 커지는 칸으로 물러난다(벽을 등지지 않게).
    /// 계산만 한다 — 속도를 몸(Rigidbody2D)에 넣는 것은 EnemyBrain이다. EnemyBrain이 300줄을 넘지 않게 따로 뗐다(동작은 그대로).</summary>
    public class EnemyChase
    {
        readonly Collider2D _body;
        readonly LayerMask _wallLayers;
        NavGrid _grid;   // 내가 있는 방의 길찾기 격자 (없으면 직선으로만 다가간다)

        public EnemyChase(Collider2D body, LayerMask wallLayers)
        {
            _body = body;
            _wallLayers = wallLayers;
        }

        /// <summary>이번 물리 걸음의 속도. facing = 대상 쪽 방향(길이 1). canRetreat가 false면 물러나지 않는다(약해짐 — D17).</summary>
        public Vector2 Velocity(Vector2 position, Vector2 target, Vector2 facing, EnemyData data, float speed, bool canRetreat)
        {
            float d = Vector2.Distance(position, target);
            bool sees = CanSee(position, target);
            if (sees && canRetreat && data.RetreatDistance > 0f && d < data.RetreatDistance)
            {
                if (TryStepAlongField(position, target, true, out Vector2 back)) return back * speed;
                return _grid == null ? -facing * speed : Vector2.zero;   // 격자가 없으면 그냥 뒤로, 구석이면 그 자리
            }
            if (sees && d <= data.StopDistance) return Vector2.zero;
            if (sees) return facing * speed;
            if (TryStepAlongField(position, target, false, out Vector2 step)) return step * speed;
            return facing * speed;                                       // 격자가 없으면 예전처럼 직선
        }

        // 거리 지도에서 다음 칸 쪽 방향(길이 1). away면 플레이어에게서 멀어지는 쪽. 격자가 없거나 갈 칸이 없으면 false
        bool TryStepAlongField(Vector2 position, Vector2 target, bool away, out Vector2 dir)
        {
            dir = Vector2.zero;
            if (_grid == null || !_grid.Contains(position)) _grid = NavGrid.Find(position);
            if (_grid == null) return false;
            _grid.UpdateField(target);
            if (!_grid.TryGetStep(position, away, out Vector2 next) || (next - position).sqrMagnitude < 0.0001f) return false;
            dir = (next - position).normalized;
            return true;
        }

        /// <summary>내 몸 크기의 원을 point까지 밀어 봐서 벽에 안 걸리면 true(그대로 직선으로 갈 수 있다).</summary>
        bool CanSee(Vector2 position, Vector2 point)
        {
            Vector2 to = point - position;
            if (to.sqrMagnitude < 0.0001f) return true;
            float radius = _body != null ? _body.bounds.extents.x * 0.9f : 0.2f;
            return Physics2D.CircleCast(position, radius, to.normalized, to.magnitude, _wallLayers).collider == null;
        }
    }
}
