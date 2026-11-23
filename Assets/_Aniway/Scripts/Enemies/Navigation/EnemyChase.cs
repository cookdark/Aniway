using UnityEngine;

namespace AniWay
{
    /// <summary>따라가기 계산(D1-B2). '보인다'와 '곧장 갈 수 있다'를 나눠서 본다.
    /// 보인다 = 가는 선이 안 막힘 → 멈출지·물러날지 정한다. 곧장 갈 수 있다 = 몸 크기의 원이 안 걸림 → 직선으로 간다. 아니면 몸 크기에 맞는 거리 지도(NavGrid)를 따라간다.
    /// 공격이 막혀 있으면 멈춤 거리 안이어도 길이 열릴 때까지 거리 지도를 따라간다. 갈 칸이 없으면 벽을 밀지 않고 그 자리에 선다.
    /// 그렇게 서 있거나 벽에 막힌 채 오래 못 움직이면 끼임 구조(Rescue)가 가까운 빈칸으로 옮긴다.
    /// 계산만 한다 — 속도를 몸(Rigidbody2D)에 넣는 것은 EnemyBrain이다.</summary>
    public class EnemyChase
    {
        readonly Collider2D _body;
        readonly LayerMask _wallLayers;
        readonly EnemyData _data;
        readonly EnemyStuckWatch _stuck = new EnemyStuckWatch();
        readonly EnemyRescue _rescue = new EnemyRescue();
        readonly Collider2D[] _rescueWall = new Collider2D[1];
        NavGrid _grid;          // 내가 있는 방의 길찾기 격자 (없으면 직선으로만 다가간다)
        float _fieldOnlyUntil;  // 끼이면 이 시각까지 곧장 가기를 끈다
        bool _pursuing;
        bool _blockedChase;
        readonly bool _noRescue; // 보스가 부르는 드론(GuardDroneVisual)은 끼임 구조를 하지 않는다

        public EnemyChase(Collider2D body, LayerMask wallLayers, EnemyData data)
        {
            _body = body;
            _wallLayers = wallLayers;
            _data = data;
            _noRescue = body != null && body.TryGetComponent(out GuardDroneVisual _);
        }

        /// <summary>이번 물리 걸음의 속도. facing = 대상 쪽 방향(길이 1). canRetreat가 false면 물러나지 않는다(약해짐 — D17).
        /// canAttack means at least one attack can reach the target from here.</summary>
        public Vector2 Velocity(Vector2 position, Vector2 target, Vector2 facing, float speed, bool canRetreat, bool canAttack)
        {
            _pursuing = !canAttack;
            _blockedChase = false;
            float d = Vector2.Distance(position, target);
            if (canAttack && canRetreat && _data.RetreatDistance > 0f && d < _data.RetreatDistance &&
                Physics2D.Linecast(position, target, _wallLayers).collider == null)
            {
                if (TryStepAlongField(position, target, true, out Vector2 back)) return back * speed;
                return _grid == null ? -facing * speed : Vector2.zero;   // 격자가 없으면 그냥 뒤로, 구석이면 그 자리
            }
            if (canAttack) return Vector2.zero;
            if (CanGoStraight(position, target, d)) return facing * speed;
            if (TryStepAlongField(position, target, false, out Vector2 step)) return step * speed;
            // A player can hug a bank closer than the enemy's center can fit.
            // Follow as far as the body can go when the field reaches its last cell.
            Vector2 near = Vector2.MoveTowards(position, target, speed * Time.fixedDeltaTime);
            if (WallCheck.IsClear(position, near, _data.BodyRadius, 0f, _wallLayers))
                return facing * speed;
            _blockedChase = true;
            return Vector2.zero;
        }

        /// <summary>Finds a reachable, clear spot when a pursuing enemy stops making progress.</summary>
        public bool Rescue(Rigidbody2D rb, Transform player, bool walking, bool moving)
        {
            Vector2 position = rb.position;
            var rules = _data.MoveRules;
            bool pressingWall = moving && _body != null && _body.IsTouchingLayers(_wallLayers);
            bool counting = !_noRescue && walking && player != null && _pursuing && (_blockedChase || pressingWall);
            if (!_rescue.Due(position, counting, rules) || !FindGrid(position)) return false;

            Vector2 target = player.position;
            Vector2 spot = position;
            bool found = false;
            for (int clearance = WallSteps(); clearance >= 1 && !found; clearance--)
            {
                _grid.UpdateField(target, clearance);
                found = EnemyRescue.TryFindSpot(_grid, position, clearance, rules.RescueSearchCells,
                    p => IsOpenSpot(p, target), out spot);
            }
            EnemyMoveLog.Rescued(_data.DisplayName, position, spot, found);
            if (found) EnemyRescue.MoveBody(rb, spot, rules);
            return found;
        }

        // 옮겨도 되는 자리: 플레이어 바로 옆이 아니고, 장판 위가 아니고, 다른 적의 몸과 겹치지 않는다
        bool IsOpenSpot(Vector2 p, Vector2 player)
        {
            if (Vector2.Distance(p, player) < _data.MoveRules.RescuePlayerGap || GroundHazards.Covers(p, _data.BodyRadius)) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(_wallLayers);
            if (Physics2D.OverlapCircle(p, _data.BodyRadius, filter, _rescueWall) != 0) return false;
            if (_body == null) return true;
            foreach (Collider2D other in Physics2D.OverlapCircleAll(p, _data.BodyRadius, 1 << _body.gameObject.layer))
                if (other.attachedRigidbody != _body.attachedRigidbody) return false;
            return true;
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
            float approach = distance > _data.StopDistance ? distance - _data.StopDistance : distance;
            Vector2 stopPoint = Vector2.MoveTowards(position, target, approach);
            return WallCheck.IsClear(position, stopPoint, _data.BodyRadius, _data.MoveRules.BodyClearance, _wallLayers);
        }

        // 거리 지도에서 다음 칸 쪽 방향(길이 1). away면 플레이어에게서 멀어지는 쪽. 격자가 없거나 갈 칸이 없으면 false
        bool TryStepAlongField(Vector2 position, Vector2 target, bool away, out Vector2 dir)
        {
            dir = Vector2.zero;
            if (!FindGrid(position)) return false;
            var rules = _data.MoveRules;
            int wallSteps = WallSteps();
            // The coarse grid can reject a narrow bank even when the real body fits.
            // Check the entire step against physics before using the less strict field.
            for (int clearance = wallSteps; clearance >= 1; clearance--)
            {
                _grid.UpdateField(target, clearance);
                if (!_grid.TryGetStep(position, away, out Vector2 next, clearance,
                        _wallLayers, _data.BodyRadius, rules.BodyClearance)) continue;
                dir = (next - position).normalized;
                if (dir != Vector2.zero) return true;
            }
            return false;
        }

        // 내가 있는 방의 격자를 찾아 둔다. 없으면 false
        bool FindGrid(Vector2 position)
        {
            if (_grid == null || !_grid.Contains(position)) _grid = NavGrid.Find(position);
            return _grid != null;
        }

        // 내 몸 크기 등급에 필요한 벽까지 거리(칸)
        int WallSteps()
        {
            var rules = _data.MoveRules;
            return _grid.WallStepsFor(rules.ClassRadiusOf(_data.BodyRadius) + rules.BodyClearance);
        }
    }
}
