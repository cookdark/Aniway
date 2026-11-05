using UnityEngine;

namespace AniWay
{
    /// <summary>따라가기 계산(D1-B2). '보인다'와 '곧장 갈 수 있다'를 나눠서 본다.
    /// 보인다 = 가는 선이 안 막힘 → 멈출지·물러날지 정한다. 곧장 갈 수 있다 = 몸 크기의 원이 안 걸림 → 직선으로 간다. 아니면 몸 크기에 맞는 거리 지도(NavGrid)를 따라간다.
    /// 공격이 막혀 있으면 멈춤 거리 안이어도 길이 열릴 때까지 거리 지도를 따라간다. 갈 칸이 없으면 벽을 밀지 않고 그 자리에 선다.
    /// 계산만 한다 — 속도를 몸(Rigidbody2D)에 넣는 것은 EnemyBrain이다.</summary>
    public class EnemyChase
    {
        readonly Collider2D _body;
        readonly LayerMask _wallLayers;
        readonly EnemyData _data;
        readonly EnemyStuckWatch _stuck = new EnemyStuckWatch();
        NavGrid _grid;          // 내가 있는 방의 길찾기 격자 (없으면 직선으로만 다가간다)
        float _fieldOnlyUntil;  // 끼이면 이 시각까지 곧장 가기를 끈다

        public EnemyChase(Collider2D body, LayerMask wallLayers, EnemyData data)
        {
            _body = body;
            _wallLayers = wallLayers;
            _data = data;
        }

        /// <summary>이번 물리 걸음의 속도. facing = 대상 쪽 방향(길이 1). canRetreat가 false면 물러나지 않는다(약해짐 — D17).
        /// attackBlocked = 사거리 안의 공격이 모두 벽에 막혔다 → 서 있지 않고 움직인다.</summary>
        public Vector2 Velocity(Vector2 position, Vector2 target, Vector2 facing, float speed, bool canRetreat, bool attackBlocked)
        {
            float d = Vector2.Distance(position, target);
            bool sees = Physics2D.Linecast(position, target, _wallLayers).collider == null;
            if (sees && canRetreat && _data.RetreatDistance > 0f && d < _data.RetreatDistance)
            {
                if (TryStepAlongField(position, target, true, out Vector2 back)) return back * speed;
                return _grid == null ? -facing * speed : Vector2.zero;   // 격자가 없으면 그냥 뒤로, 구석이면 그 자리
            }
            if (sees && !attackBlocked && d <= _data.StopDistance) return Vector2.zero;
            if (sees && !attackBlocked && CanGoStraight(position, target, d)) return facing * speed;
            if (TryStepAlongField(position, target, false, out Vector2 step)) return step * speed;
            return _grid == null ? facing * speed : Vector2.zero;        // 격자가 없으면 직선, 있으면 벽을 밀지 않고 그 자리
        }

        /// <summary>걷는 중에 벽에 닿은 채 못 움직이는지 본다. 끼이면 잠시 곧장 가기를 끄고 한 줄 남긴다.</summary>
        public void WatchStuck(Vector2 position, bool walking)
        {
            var rules = _data.MoveRules;
            bool pressingWall = walking && _body != null && _body.IsTouchingLayers(_wallLayers);
            if (!_stuck.Update(position, pressingWall, Time.time, rules.StuckSeconds, rules.StuckMinMove)) return;
            _fieldOnlyUntil = Time.time + rules.FieldOnlySeconds;
            EnemyMoveLog.Stuck(_data.DisplayName, position, rules.StuckSeconds, rules.FieldOnlySeconds);
        }

        // 멈출 자리까지 몸 크기의 원이 안 걸리면 곧장 간다. 그 뒤는 걸어가지 않으니 보지 않는다
        bool CanGoStraight(Vector2 position, Vector2 target, float distance)
        {
            if (Time.time < _fieldOnlyUntil) return false;
            Vector2 stopPoint = Vector2.MoveTowards(position, target, distance - _data.StopDistance);
            return WallCheck.IsClear(position, stopPoint, _data.BodyRadius, _data.MoveRules.BodyClearance, _wallLayers);
        }

        // 거리 지도에서 다음 칸 쪽 방향(길이 1). away면 플레이어에게서 멀어지는 쪽. 격자가 없거나 갈 칸이 없으면 false
        bool TryStepAlongField(Vector2 position, Vector2 target, bool away, out Vector2 dir)
        {
            dir = Vector2.zero;
            if (_grid == null || !_grid.Contains(position)) _grid = NavGrid.Find(position);
            if (_grid == null) return false;
            var rules = _data.MoveRules;
            int wallSteps = _grid.WallStepsFor(rules.ClassRadiusOf(_data.BodyRadius) + rules.BodyClearance);
            _grid.UpdateField(target, wallSteps);
            if (!_grid.TryGetStep(position, away, out Vector2 next, wallSteps) || (next - position).sqrMagnitude < 0.0001f) return false;
            dir = (next - position).normalized;
            return true;
        }
    }
}
