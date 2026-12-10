using UnityEngine;

namespace AniWay
{
    /// <summary>보스 이동 계산: 플레이어와 정한 거리를 유지하며 옆걸음한다. 속도를 몸에 넣는 것은 BossBrain이다.
    /// 멀면 곧장 다가가거나 몸 크기에 맞는 거리 지도를 따라가고, 가까우면 물러나고, 그 사이면 옆으로 걷는다. 앞길이 막히면 방향을 바꾼다.</summary>
    public class BossMover
    {
        readonly BossData _settings;
        readonly EnemyData _data;
        readonly LayerMask _walls;
        readonly System.Random _rng;
        static readonly Vector2Int NoCell = new Vector2Int(int.MinValue, int.MinValue);

        NavGrid _grid;
        Vector2Int _blockedCell = NoCell;   // 좁은 길이 막혀 빠져나온 넓은 칸
        Vector2Int _blockedGoal = NoCell;   // 그때의 플레이어 칸
        bool _keeping;                      // 지금 거리를 지키는 중인가(옆걸음·물러나기)
        float _strafeSign = 1f;
        float _nextFlip;

        public BossMover(BossData settings, EnemyData data, LayerMask walls, System.Random rng)
        {
            _settings = settings;
            _data = data;
            _walls = walls;
            _rng = rng;
        }

        public Vector2 Velocity(Vector2 position, Vector2 target, float speed, float? closeInRange = null)
        {
            Vector2 toTarget = target - position;
            float distance = toTarget.magnitude;
            if (distance < 0.0001f) return Vector2.zero;
            Vector2 toward = toTarget / distance;
            // 거리를 지키는 중이면 여유만큼 더 멀어져야 다시 다가간다(경계에서 다가가기·옆걸음을 오가며 떨지 않게)
            float keepMax = closeInRange ?? (_settings.KeepMax + (_keeping ? _settings.KeepSlack : 0f));
            // 근접 보스는 장애물에 가려 있으면 거리를 지키지 않고 길을 따라 계속 다가간다
            bool hidden = _settings.ChaseUntilVisible && !Sees(position, target);
            if (distance > keepMax || hidden)
            {
                _keeping = false;
                if (closeInRange.HasValue && !hidden)
                    speed = Mathf.Min(speed, (distance - keepMax) / Time.fixedDeltaTime);
                return Approach(position, target, toward) * speed;
            }
            if (closeInRange.HasValue) return Vector2.zero;
            _keeping = true;
            if (distance < _settings.KeepMin && IsFree(position, -toward)) return -toward * speed;
            return Strafe(position, toward, target) * speed;
        }

        // 몸 폭의 직선으로 플레이어까지 막힌 데가 없나(곧장 다가갈 때와 같은 확인)
        bool Sees(Vector2 from, Vector2 target) =>
            WallCheck.IsClear(from, target, _data.BodyRadius, _data.MoveRules.BodyClearance, _walls);

        // 벽이 안 가리면 곧장, 가리면 거리 지도를 따라간다.
        // 넓은 지도(몸 등급만큼 벽에서 떨어진 칸)를 먼저 쓰고, 거기서 더 갈 칸이 없으면 좁은 지도(벽 옆 칸까지)로
        // 한 걸음마다 실제 몸 크기로 벽·물을 확인하며 간다. 어느 쪽도 갈 칸이 없으면 그 자리에 선다
        Vector2 Approach(Vector2 position, Vector2 target, Vector2 toward)
        {
            var rules = _data.MoveRules;
            if (WallCheck.IsClear(position, target, _data.BodyRadius, rules.BodyClearance, _walls)) return toward;
            if (_grid == null || !_grid.Contains(position))
            {
                _grid = NavGrid.Find(position);
                _blockedCell = _blockedGoal = NoCell;
            }
            if (_grid == null) return toward;

            int wide = _grid.WallStepsFor(rules.ClassRadiusOf(_data.BodyRadius) + rules.BodyClearance);
            _grid.UpdateField(target, wide);
            Vector2Int here = _grid.CellAt(position);
            bool onWide = _grid.StepsAt(here.x, here.y, wide) >= 0;   // 지금 칸이 넓은 지도 안인가
            Vector2 next;
            if (onWide && _grid.TryGetStep(position, false, out next, wide)) return (next - position).normalized;

            // 넓은 지도로는 더 못 간다(지도 끝) 또는 이미 좁은 칸에 들어와 있다 → 좁은 지도 + 실제 몸 확인.
            // 단, 좁은 길이 막혀 빠져나왔던 그 넓은 칸에서는 플레이어가 같은 칸에 있는 동안 다시 들어가지 않는다
            Vector2Int goal = _grid.CellAt(target);
            bool blockedHere = here == _blockedCell && goal == _blockedGoal;
            if (wide > 1 && !blockedHere)
            {
                _grid.UpdateField(target, 1);
                if (_grid.TryGetStep(position, false, out next, 1, _walls, _data.BodyRadius, rules.BodyClearance))
                    return (next - position).normalized;
            }
            // 좁은 칸에 있는데 좁은 길도 막혔으면 넓은 지도 쪽으로 빠져나오고, 빠져나온 칸을 기억한다(막다른 길을 오가며 떨지 않게)
            if (!onWide && _grid.TryGetStep(position, false, out next, wide))
            {
                _blockedCell = _grid.CellAt(next);
                _blockedGoal = goal;
                return (next - position).normalized;
            }
            return Vector2.zero;
        }

        // 옆걸음: 정한 간격마다 방향을 바꾼다. 앞길이 막히면 바로 바꾸고, 양쪽 다 막히면 선다
        Vector2 Strafe(Vector2 position, Vector2 toward, Vector2 target)
        {
            if (Time.time >= _nextFlip) Flip();
            Vector2 side = SideOf(toward);
            if (CanStrafe(position, side, target)) return side;
            Flip();
            side = SideOf(toward);
            return CanStrafe(position, side, target) ? side : Vector2.zero;
        }

        // 앞길이 비었나. 근접 보스는 옆걸음한 자리에서도 플레이어가 보여야 한다(가려진 자리로 들어갔다 나왔다 하며 떨지 않게)
        bool CanStrafe(Vector2 position, Vector2 side, Vector2 target)
        {
            if (!IsFree(position, side)) return false;
            return !_settings.ChaseUntilVisible || Sees(position + side * _settings.StrafeLookAhead, target);
        }

        Vector2 SideOf(Vector2 toward) => new Vector2(-toward.y, toward.x) * _strafeSign;

        void Flip()
        {
            _strafeSign = -_strafeSign;
            float t = (float)_rng.NextDouble();
            _nextFlip = Time.time + Mathf.Lerp(_settings.StrafeFlipMin, _settings.StrafeFlipMax, t);
        }

        bool IsFree(Vector2 position, Vector2 dir) =>
            WallCheck.IsClear(position, position + dir * _settings.StrafeLookAhead, _data.BodyRadius, _data.MoveRules.BodyClearance, _walls);
    }
}
