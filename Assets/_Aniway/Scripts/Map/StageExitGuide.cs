using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    internal sealed class StageExitGuide
    {
        private const int ArrowCount = 4;
        private const int FloorOrder = -1;
        private const float FirstArrow = 0.9f;
        private const float LastArrow = 6.6f;
        private const float DestinationGap = 0.7f;
        private static readonly int Obstacles = LayerMask.GetMask("Wall") | SwampTerrain.Mask;
        private static readonly Color LabTint = new Color32(255, 230, 166, 255);
        private static readonly Color SwampTint = new Color32(229, 246, 157, 255);
        private static readonly Color DesertTint = new Color32(255, 239, 200, 255);

        private readonly GameObject _root;
        private readonly SpriteRenderer[] _arrows = new SpriteRenderer[ArrowCount];
        private readonly SpriteRenderer[] _fireflies = new SpriteRenderer[ArrowCount];
        private readonly SpriteRenderer _destination;
        private readonly SpriteRenderer _beacon;
        private readonly List<Vector2> _path = new List<Vector2>();
        private StageLabRoom _visibleRoom;
        private int _furthestRoom;
        private float _shownAt;
        private float _lastPathAt;
        private float _pathLength;
        private Vector2 _pathStart;

        internal StageExitGuide(Transform parent, Sprite arrow, Sprite firefly, Sprite destination)
        {
            _root = new GameObject("Next Room Guide");
            _root.transform.SetParent(parent, false);
            _destination = AddSprite("Exit Ground Light", destination, 1.28f);
            _beacon = AddSprite("Exit Firefly", firefly, 0.32f);
            for (int i = 0; i < ArrowCount; i++)
            {
                _arrows[i] = AddSprite($"Trail Arrow {i + 1}", arrow, 0.65f);
                _fireflies[i] = AddSprite($"Trail Firefly {i + 1}", firefly, 0.26f);
            }
            Hide();
        }

        private SpriteRenderer AddSprite(string label, Sprite sprite, float width)
        {
            var child = new GameObject(label);
            child.transform.SetParent(_root.transform, false);
            child.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = FloorOrder;
            return renderer;
        }

        internal void Hide()
        {
            _visibleRoom = null;
            _root.SetActive(false);
        }

        internal void Refresh(StageLabRoom room, int roomIndex, int stage, Vector2 player, bool canShow)
        {
            _furthestRoom = Mathf.Max(_furthestRoom, roomIndex);
            StageLabExit exit = room.Exit;
            // 보스 출구에서는 통과 전에 같은 위치에서 보상과 작별을 시작합니다.
            bool cleared = room.IsBossHandled || (room.Waves != null && room.Waves.IsCleared && exit != null && exit.IsOpen);
            if (!canShow || !cleared || exit == null || roomIndex < _furthestRoom)
            {
                Hide();
                return;
            }

            float now = Time.time;
            Vector2 goal = exit.GuideAnchor;
            if (_visibleRoom != room)
            {
                _visibleRoom = room;
                _shownAt = now;
                _lastPathAt = float.NegativeInfinity;
                _root.SetActive(true);
            }
            if ((player - _pathStart).sqrMagnitude > 0.14f * 0.14f || now - _lastPathAt >= 0.25f)
            {
                BuildPath(player, goal, exit.ApproachGrid);
                _lastPathAt = now;
            }

            bool brightGround = stage == 3;
            Color tint = brightGround ? DesertTint : stage == 2 ? SwampTint : LabTint;
            float age = now - _shownAt;
            float fade = Mathf.SmoothStep(0f, 1f, age / 0.26f);
            DrawTrail(tint, age, fade, brightGround);
            DrawDestination(goal, tint, age, fade, brightGround);
        }

        private void BuildPath(Vector2 start, Vector2 goal, NavGrid grid)
        {
            _pathStart = start;
            _pathLength = 0f;
            _path.Clear();
            _path.Add(start);
            if (CanWalk(start, goal))
            {
                AddPoint(goal);
                return;
            }
            if (grid == null || !grid.Contains(start) || !grid.Contains(goal)) return;

            grid.UpdateField(goal);
            Vector2 from = start;
            while (_pathLength < LastArrow + DestinationGap)
            {
                if (!grid.TryGetStep(from, false, out Vector2 next, obstacles: Obstacles, radius: 0.12f)) return;
                AddPoint(next);
                if (CanWalk(next, goal))
                {
                    AddPoint(goal);
                    return;
                }
                from = next;
            }
        }

        private static bool CanWalk(Vector2 from, Vector2 to) => WallCheck.IsClear(from, to, 0.12f, 0f, Obstacles);

        private void AddPoint(Vector2 point)
        {
            _pathLength += Vector2.Distance(point, _path[_path.Count - 1]);
            _path.Add(point);
        }

        private void DrawTrail(Color tint, float age, float fade, bool brightGround)
        {
            float end = Mathf.Min(LastArrow, _pathLength - DestinationGap);
            int count = end < FirstArrow ? 0 : Mathf.Min(ArrowCount, 1 + Mathf.FloorToInt((end - FirstArrow) / 0.95f));
            float spacing = count > 1 ? Mathf.Min(1.62f, (end - FirstArrow) / (count - 1)) : 0f;
            float arrowRest = brightGround ? 0.85f : 0.65f;
            float fireflyRest = brightGround ? 0.76f : 0.43f;
            for (int i = 0; i < ArrowCount; i++)
            {
                SpriteRenderer arrow = _arrows[i];
                SpriteRenderer fly = _fireflies[i];
                arrow.enabled = fly.enabled = i < count;
                if (!arrow.enabled) continue;

                Vector2 at = SamplePath(FirstArrow + spacing * i, out Vector2 forward);
                float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
                arrow.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle));
                float lit = Pulse(age, i * 0.15f);
                arrow.color = WithAlpha(tint, fade * Mathf.Lerp(arrowRest, 1f, lit));

                float drift = age * 2.6f + i * 1.8f;
                Vector2 across = new Vector2(-forward.y, forward.x);
                float side = i % 2 == 0 ? 1f : -1f;
                fly.transform.position = at + across * (side * (0.32f + 0.12f * Mathf.Sin(drift))) +
                    forward * (0.15f + 0.15f * Mathf.Cos(drift));
                fly.color = WithAlpha(tint, fade * Mathf.Lerp(fireflyRest, 0.94f, lit));
            }
        }

        private Vector2 SamplePath(float distance, out Vector2 forward)
        {
            for (int i = 1; i < _path.Count; i++)
            {
                Vector2 delta = _path[i] - _path[i - 1];
                float length = delta.magnitude;
                if (length > 0f && distance <= length)
                {
                    forward = delta / length;
                    return _path[i - 1] + forward * distance;
                }
                distance -= length;
            }
            forward = Vector2.right;
            return _path[_path.Count - 1];
        }

        private void DrawDestination(Vector2 goal, Color tint, float age, float fade, bool brightGround)
        {
            float lit = Pulse(age, 0.6f);
            _destination.transform.position = goal;
            _destination.color = WithAlpha(tint, fade * Mathf.Lerp(brightGround ? 0.82f : 0.55f, 0.95f, lit));
            _beacon.transform.position = goal + new Vector2(0.11f * Mathf.Sin(age * 2.3f), 0.28f + 0.11f * Mathf.Cos(age * 2.8f));
            _beacon.color = WithAlpha(tint, fade * Mathf.Lerp(brightGround ? 0.8f : 0.55f, 0.95f, lit));
        }

        private static float Pulse(float age, float delay)
        {
            const float period = 1.75f;
            float phase = Mathf.Repeat(age - delay + 0.12f, period) - 0.12f;
            return Mathf.SmoothStep(1f, 0f, Mathf.Abs(phase) / 0.32f);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
