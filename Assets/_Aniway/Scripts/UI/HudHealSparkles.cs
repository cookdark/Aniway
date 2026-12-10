using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    internal sealed class HudHealSparkles : MaskableGraphic
    {
        private static readonly Vector2[] Positions =
        {
            new Vector2(-.49f, .20f), new Vector2(.43f, .40f), new Vector2(.55f, -.20f),
            new Vector2(-.34f, -.37f), new Vector2(.05f, .49f), new Vector2(.29f, -.39f),
        };
        private float _progress;
        private bool _blessing;

        internal static HudHealSparkles Create(RectTransform portrait)
        {
            var effect = new GameObject("HP Recovery Sparkles", typeof(RectTransform));
            var rect = (RectTransform)effect.transform;
            rect.SetParent(portrait, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var sparkles = effect.AddComponent<HudHealSparkles>();
            sparkles.raycastTarget = false;
            return sparkles;
        }

        internal void Show(float progress, bool blessing)
        {
            enabled = progress < 1f;
            if (!enabled) return;
            _progress = progress;
            _blessing = blessing;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Vector2 size = rectTransform.rect.size;
            for (int i = 0; i < Positions.Length; i++)
            {
                float age = (_progress - .055f * i) / .68f;
                if (age <= 0f || age >= 1f) continue;
                float brightness = Mathf.Sin(age * Mathf.PI);
                Vector2 center = Vector2.Scale(Positions[i], size) + new Vector2(Mathf.Sign(Positions[i].x) * 5f, 13f) * age;
                float pixel = (i % 2 == 0 ? 2.8f : 2f) * Mathf.Lerp(.7f, 1.25f, brightness);
                var rays = new Color(.55f, 1f, .79f, brightness * .9f);
                var glow = _blessing ? new Color(1f, .95f, .60f, brightness) : new Color(.93f, 1f, .87f, brightness);
                AddBox(vertices, center, new Vector2(pixel, 5f * pixel), rays);
                AddBox(vertices, center, new Vector2(5f * pixel, pixel), rays);
                AddBox(vertices, center, new Vector2(3f * pixel, 3f * pixel), glow);
            }
        }

        private static void AddBox(VertexHelper vertices, Vector2 center, Vector2 size, Color32 color)
        {
            Vector2 half = size * .5f;
            int start = vertices.currentVertCount;
            vertices.AddVert(center - half, color, Vector2.zero);
            vertices.AddVert(center + new Vector2(-half.x, half.y), color, Vector2.zero);
            vertices.AddVert(center + half, color, Vector2.zero);
            vertices.AddVert(center + new Vector2(half.x, -half.y), color, Vector2.zero);
            vertices.AddTriangle(start, start + 1, start + 2);
            vertices.AddTriangle(start + 2, start + 3, start);
        }
    }
}
