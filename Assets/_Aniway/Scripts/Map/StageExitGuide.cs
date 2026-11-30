using UnityEngine;

namespace AniWay
{
    internal sealed class StageExitGuide
    {
        private const int ArrowCount = 4;
        // 사막을 포함한 맵의 전경 지형(2000) 위에 바닥 표시를 합성합니다.
        private const int GuideOrder = 2100;
        private const float FloorProjection = 0.54f;
        private const float FirstArrow = 1.4f;
        private const float ArrowSpacing = 1.14f;
        private const float DoorGap = 0.55f;
        private const float CloseFadeDistance = 0.8f;
        private static readonly (Color Base, Color Peak) LabPalette =
            (new Color32(109, 216, 224, 175), new Color32(171, 255, 241, 245));
        private static readonly (Color Base, Color Peak) SwampPalette =
            (new Color32(164, 200, 125, 184), new Color32(222, 244, 174, 238));
        private static readonly (Color Base, Color Peak) DesertPalette =
            (new Color32(149, 102, 56, 215), new Color32(208, 156, 94, 241));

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
            _root.transform.localScale = new Vector3(1f, FloorProjection, 1f);
            for (int i = 0; i < ArrowCount; i++)
            {
                _arrows[i] = AddSprite($"Trail Arrow {i + 1}", arrow, 1.08f);
                _fireflies[i] = AddSprite($"Trail Firefly {i + 1}", firefly, 0.21f);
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
            renderer.sortingOrder = GuideOrder;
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

            var palette = stage == 3 ? DesertPalette : stage == 2 ? SwampPalette : LabPalette;
            float age = now - _shownAt;
            DrawTrail(player, (Vector2)exit.transform.position - player, palette, age);
        }

        private void DrawTrail(Vector2 player, Vector2 toExit, (Color Base, Color Peak) palette, float age)
        {
            Vector2 forward = toExit.normalized;
            Vector2 across = new Vector2(-forward.y, forward.x);
            // 바닥 원근으로 눌러 그려도 화살표 끝은 문을 향하도록 각도를 보정합니다.
            float angle = Mathf.Atan2(forward.y / FloorProjection, forward.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            float available = toExit.magnitude - DoorGap;
            float appear = Mathf.SmoothStep(0f, 1f, age / 0.26f);
            for (int i = 0; i < ArrowCount; i++)
            {
                SpriteRenderer arrow = _arrows[i];
                SpriteRenderer fly = _fireflies[i];
                float distance = FirstArrow + ArrowSpacing * i;
                float fade = appear * Mathf.SmoothStep(0f, 1f, (available - distance) / CloseFadeDistance);
                arrow.enabled = fly.enabled = fade > 0f;
                if (!arrow.enabled) continue;

                Vector2 at = player + forward * distance;
                arrow.transform.position = at;
                arrow.transform.localRotation = rotation;
                float lit = Pulse(age, i * 0.15f);
                Color pigment = Color.Lerp(palette.Base, palette.Peak, lit);
                arrow.color = WithAlpha(pigment, fade * pigment.a);

                float drift = age * 1.8f + i * 1.8f;
                float side = i % 2 == 0 ? 1f : -1f;
                fly.transform.position = at + across * (side * (0.25f + 0.05f * Mathf.Sin(drift))) -
                    forward * (0.22f + 0.08f * Mathf.Cos(drift));
                fly.color = WithAlpha(palette.Peak, fade * Mathf.Lerp(0.27f, 0.62f, lit));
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
