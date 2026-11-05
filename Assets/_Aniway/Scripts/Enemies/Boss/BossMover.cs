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
        NavGrid _grid;
        float _strafeSign = 1f;
        float _nextFlip;

        public BossMover(BossData settings, EnemyData data, LayerMask walls, System.Random rng)
        {
            _settings = settings;
            _data = data;
            _walls = walls;
            _rng = rng;
        }

        public Vector2 Velocity(Vector2 position, Vector2 target, float speed)
        {
            Vector2 toTarget = target - position;
            float distance = toTarget.magnitude;
            if (distance < 0.0001f) return Vector2.zero;
            Vector2 toward = toTarget / distance;
            if (distance > _settings.KeepMax) return Approach(position, target, toward) * speed;
            if (distance < _settings.KeepMin && IsFree(position, -toward)) return -toward * speed;
            return Strafe(position, toward) * speed;
        }

        // 벽이 안 가리면 곧장, 가리면 거리 지도를 따라간다. 갈 칸이 없으면 그 자리에 선다
        Vector2 Approach(Vector2 position, Vector2 target, Vector2 toward)
        {
            var rules = _data.MoveRules;
            if (WallCheck.IsClear(position, target, _data.BodyRadius, rules.BodyClearance, _walls)) return toward;
            if (_grid == null || !_grid.Contains(position)) _grid = NavGrid.Find(position);
            if (_grid == null) return toward;
            int wallSteps = _grid.WallStepsFor(rules.ClassRadiusOf(_data.BodyRadius) + rules.BodyClearance);
            _grid.UpdateField(target, wallSteps);
            if (!_grid.TryGetStep(position, false, out Vector2 next, wallSteps)) return Vector2.zero;
            return (next - position).normalized;
        }

        // 옆걸음: 정한 간격마다 방향을 바꾼다. 앞길이 막히면 바로 바꾸고, 양쪽 다 막히면 선다
        Vector2 Strafe(Vector2 position, Vector2 toward)
        {
            if (Time.time >= _nextFlip) Flip();
            Vector2 side = SideOf(toward);
            if (IsFree(position, side)) return side;
            Flip();
            side = SideOf(toward);
            return IsFree(position, side) ? side : Vector2.zero;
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
