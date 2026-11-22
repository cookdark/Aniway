using UnityEngine;

namespace AniWay
{
    // 한 칸짜리 테두리와 내부 무늬를 네 타일 크기의 바닥 표시에 공유합니다.
    internal sealed class ContaminationZone : MonoBehaviour
    {
        private const float WarningSeconds = 1f;
        private static readonly Color WarningColor = new(1f, 0.62f, 0.97f);
        private static readonly Color ActiveColor = new(0.66f, 0.26f, 0.85f);
        private SpriteRenderer _renderer;
        private float _beganAt;
        internal Rect Area { get; private set; }
        internal bool IsActive { get; private set; }
        internal bool WarningFinished => Time.time >= _beganAt + WarningSeconds;

        internal static ContaminationZone Spawn(Transform room, Rect area, Sprite sprite)
        {
            var root = new GameObject("오염 구역", typeof(SpriteRenderer));
            root.transform.SetParent(room, false);
            root.transform.position = area.center;
            root.transform.localScale = new Vector3(area.width, area.height, 1f);
            var zone = root.AddComponent<ContaminationZone>();
            zone.Area = area;
            zone._beganAt = Time.time;
            zone._renderer = root.GetComponent<SpriteRenderer>();
            zone._renderer.sprite = sprite;
            zone._renderer.sortingOrder = -5;
            zone._renderer.color = WarningColor;
            return zone;
        }

        internal void Activate()
        {
            IsActive = true;
            _renderer.color = ActiveColor;
        }

        private void Update()
        {
            if (IsActive) return;
            Color color = WarningColor;
            color.a = Mathf.Lerp(0.35f, 1f, Mathf.PingPong((Time.time - _beganAt) * 5f, 1f));
            _renderer.color = color;
        }

        internal static Sprite CreateSprite(out Texture2D texture)
        {
            const int pixels = 32;
            texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false)
            {
                name = "Contamination tile overlay",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var colors = new Color32[pixels * pixels];
            for (int y = 0; y < pixels; y++)
            for (int x = 0; x < pixels; x++)
            {
                bool edge = x == 0 || y == 0 || x == pixels - 1 || y == pixels - 1;
                bool mote = (x * 17 + y * 29 + x * y * 7) % 31 < 4;
                byte alpha = edge ? (byte)235 : mote ? (byte)137 : (byte)88;
                colors[y * pixels + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, pixels, pixels), new Vector2(0.5f, 0.5f),
                pixels, 0, SpriteMeshType.FullRect);
        }
    }
}
