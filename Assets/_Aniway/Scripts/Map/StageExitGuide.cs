using UnityEngine;

namespace AniWay
{
    internal sealed class StageExitGuide
    {
        private const int ArrowCount = 4;
        private const int FloorOrder = -1;
        private const float FirstArrow = 1.25f;
        private const float ArrowSpacing = 1.25f;
        private const float DoorGap = 0.55f;
        private const float CloseFadeDistance = 0.8f;
        private static readonly Color LabTint = new Color32(255, 230, 166, 255);
        private static readonly Color SwampTint = new Color32(229, 246, 157, 255);
        private static readonly Color DesertTint = new Color32(255, 239, 200, 255);

        private readonly GameObject _root;
        private readonly SpriteRenderer[] _arrows = new SpriteRenderer[ArrowCount];
        private readonly SpriteRenderer[] _fireflies = new SpriteRenderer[ArrowCount];
        private StageLabRoom _visibleRoom;
        private int _furthestRoom;
        private float _shownAt;

        internal StageExitGuide(Transform parent, Sprite arrow, Sprite firefly)
        {
            _root = new GameObject("Next Room Guide");
            _root.transform.SetParent(parent, false);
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
            bool laterStageStart = stage > 1 && roomIndex % StageLabFlow.RoomsPerStage == 0;
            // 보스 출구에서는 통과 전에 같은 위치에서 보상과 작별을 시작합니다.
            bool canAdvance = room.IsBossHandled || (exit != null && exit.IsOpen &&
                (laterStageStart || (room.Waves != null && room.Waves.IsCleared)));
            if (!canShow || !canAdvance || exit == null || roomIndex < _furthestRoom)
            {
                Hide();
                return;
            }

            float now = Time.time;
            if (_visibleRoom != room)
            {
                _visibleRoom = room;
                _shownAt = now;
                _root.SetActive(true);
            }

            bool brightGround = stage == 3;
            Color tint = brightGround ? DesertTint : stage == 2 ? SwampTint : LabTint;
            float age = now - _shownAt;
            DrawTrail(player, (Vector2)exit.transform.position - player, tint, age, brightGround);
        }

        private void DrawTrail(Vector2 player, Vector2 toExit, Color tint, float age, bool brightGround)
        {
            Vector2 forward = toExit.normalized;
            Vector2 across = new Vector2(-forward.y, forward.x);
            float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            float available = toExit.magnitude - DoorGap;
            float appear = Mathf.SmoothStep(0f, 1f, age / 0.26f);
            float arrowRest = brightGround ? 0.85f : 0.65f;
            float fireflyRest = brightGround ? 0.76f : 0.43f;
            for (int i = 0; i < ArrowCount; i++)
            {
                SpriteRenderer arrow = _arrows[i];
                SpriteRenderer fly = _fireflies[i];
                float distance = FirstArrow + ArrowSpacing * i;
                float fade = appear * Mathf.SmoothStep(0f, 1f, (available - distance) / CloseFadeDistance);
                arrow.enabled = fly.enabled = fade > 0f;
                if (!arrow.enabled) continue;

                Vector2 at = player + forward * distance;
                arrow.transform.SetPositionAndRotation(at, rotation);
                float lit = Pulse(age, i * 0.15f);
                arrow.color = WithAlpha(tint, fade * Mathf.Lerp(arrowRest, 1f, lit));

                float drift = age * 2.6f + i * 1.8f;
                float side = i % 2 == 0 ? 1f : -1f;
                fly.transform.position = at + across * (side * (0.32f + 0.12f * Mathf.Sin(drift))) +
                    forward * (0.15f + 0.15f * Mathf.Cos(drift));
                fly.color = WithAlpha(tint, fade * Mathf.Lerp(fireflyRest, 0.94f, lit));
            }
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
