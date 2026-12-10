using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>전투 화면 가장자리에만 빛을 얹고 HUD와 입력은 가리지 않습니다.</summary>
    internal sealed class BlessingScreenFx : MaskableGraphic
    {
        private const int Segments = 32;
        private Canvas _overlay;
        private CanvasGroup _fade;
        private float _started, _duration;

        internal static BlessingScreenFx Create(Transform owner)
        {
            var root = new GameObject("Blessing Screen Effect", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.transform.SetParent(owner, false);
            Canvas overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = -1;
            var fade = root.GetComponent<CanvasGroup>();
            fade.interactable = false;
            fade.blocksRaycasts = false;

            var graphic = new GameObject("Edge Light", typeof(RectTransform)).AddComponent<BlessingScreenFx>();
            graphic.rectTransform.SetParent(root.transform, false);
            graphic.rectTransform.anchorMin = Vector2.zero;
            graphic.rectTransform.anchorMax = Vector2.one;
            graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            graphic._overlay = overlay;
            graphic._fade = fade;
            graphic.Stop();
            return graphic;
        }

        internal void Play(float duration)
        {
            _started = Time.unscaledTime;
            _duration = duration;
            _fade.alpha = .32f;
            _overlay.enabled = true;
            enabled = true;
        }

        internal void Stop()
        {
            _overlay.enabled = false;
            enabled = false;
        }

        private void Update()
        {
            float progress = (Time.unscaledTime - _started) / _duration;
            if (progress >= 1f)
            {
                Stop();
                return;
            }

            _fade.alpha = progress < .2f
                ? Mathf.SmoothStep(.32f, 1f, progress / .2f)
                : Mathf.SmoothStep(1f, 0f, (progress - .2f) / .8f);
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Vector2 halfSize = rectTransform.rect.size * .5f;
            var inner = new Color32(112, 238, 189, 0);
            var mint = new Color32(112, 238, 189, 36);
            var gold = new Color32(255, 237, 151, 120);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 edge = direction / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                vertices.AddVert(Vector2.Scale(direction * .62f, halfSize), inner, Vector2.zero);
                vertices.AddVert(Vector2.Scale(edge * .87f, halfSize), mint, Vector2.zero);
                vertices.AddVert(Vector2.Scale(edge, halfSize), gold, Vector2.zero);
                int next = ((i + 1) % Segments) * 3;
                for (int band = 0; band < 2; band++)
                {
                    int start = i * 3 + band;
                    vertices.AddTriangle(start, next + band, start + 1);
                    vertices.AddTriangle(start + 1, next + band, next + band + 1);
                }
            }
        }
    }
}
