using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 프리팹을 만들 때 같이 쓰는 도구(에디터 전용): 그림 한 장 놓기, 글자 놓기, 화면 모서리에 붙이기.
    /// HUD 시안은 약 2400×1340 화면에 받은 그림을 1:1로 놓았다 → 1920×1080 화면에서는 0.8배가 시안과 같은 비율이다.
    /// 자리(offset)는 시안에서 잰 거리 × 0.8이고, 붙인 곳(anchor: 화면 왼쪽 위 (0,1) · 가운데 위 (0.5,1) 등)에서 부품 가운데까지의 거리다.</summary>
    static class HudArt
    {
        public const float Scale = 0.8f;
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopCenter = new Vector2(0.5f, 1f), TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 Left = new Vector2(0f, 0.5f), Center = new Vector2(0.5f, 0.5f), Right = new Vector2(1f, 0.5f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f), BottomCenter = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);
        public static readonly Color Placeholder = new Color(0.3f, 0.2f, 0.14f);          // 그림이 없을 때 임시 상자
        public static readonly Color PanelBrown = new Color(0.13f, 0.08f, 0.06f, 0.92f);  // 그림 없는 판(정화·Tab 요약): HUD 판 그림과 비슷한 어두운 갈색
        public static readonly Color TextWhite = new Color(0.97f, 0.95f, 0.9f);

        /// <summary>그림 한 장(마우스를 가로채지 않음). anchor 기준 offset 자리에 받은 크기 × 0.8로. 그림이 없으면 fallback 크기의 임시 상자.</summary>
        public static Image Art(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 offset, Vector2 fallback)
        {
            Image image = UiFactory.Box(parent, name, offset, Size(sprite, fallback), sprite != null ? Color.white : Placeholder);
            image.sprite = sprite;
            image.raycastTarget = false;
            Anchor(image.rectTransform, anchor);
            return image;
        }

        /// <summary>부모 가운데 기준으로 놓는 그림(판 안의 원·아이콘 등).</summary>
        public static Image Child(Transform parent, string name, Sprite sprite, Vector2 offset, Vector2 fallback) =>
            Art(parent, name, sprite, Center, offset, fallback);

        /// <summary>글자(가운데 맞춤, 굵게, 흰색). outline이면 어두운 외곽선 글꼴 재료.</summary>
        public static TMP_Text Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 offset, Vector2 box, bool outline)
        {
            TMP_Text label = UiFactory.Label(parent, name, text, font, size, offset, box, TextAlignmentOptions.Center, TextWhite, true);
            if (outline) label.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            return label;
        }

        /// <summary>빈 칸(그림 없음): 묶음을 켜고 끄거나 모서리에 붙일 때 쓴다.</summary>
        public static RectTransform Group(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            RectTransform rect = UiFactory.Rect(parent, name, offset, size);
            Anchor(rect, anchor);
            return rect;
        }

        public static void Anchor(RectTransform rect, Vector2 anchor) => rect.anchorMin = rect.anchorMax = anchor;

        /// <summary>그림이 있으면 받은 크기 × 0.8, 없으면 fallback.</summary>
        public static Vector2 Size(Sprite sprite, Vector2 fallback) => sprite != null ? TitleScreenLayout.NativeSize(sprite) * Scale : fallback;

        /// <summary>왼쪽부터 채우는 막대(fillAmount만큼 보인다). 그림이 없으면 색 막대(채우기에는 그림이 있어야 해서 흰 네모 그림을 쓴다).</summary>
        public static Image Filled(Image image, Sprite fallbackSquare, Color fallbackColor)
        {
            if (image.sprite == null)
            {
                image.sprite = fallbackSquare;
                image.color = fallbackColor;
            }
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            return image;
        }
    }
}
