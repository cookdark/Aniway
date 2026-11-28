using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>컷씬 화면: 맨 위 캔버스(화면 전환 검정 바로 아래)에 검정 바탕 · 영상 · 건너뛰기 안내 · 끝 제목과 한 줄을 그린다. 실행 중에 코드로 만든다.
    /// 검정 바탕이 화면 전체 클릭을 받아서, 밑에 켜 둔 화면(동물 선택·결과)의 버튼이 안 눌린다.</summary>
    public sealed class CutsceneScreen : MonoBehaviour
    {
        const int Order = 900;   // 버프 창(500)보다 위, 화면 전환(1000)보다 아래 → 전환 검정이 영상도 덮는다

        Canvas _canvas;
        CanvasGroup _group;
        RawImage _video;
        AspectRatioFitter _fit;
        TextMeshProUGUI _hint, _title, _line;
        RawImage _band;   // 글자 뒤 띠: 아래로 갈수록 어두워진다(밝은 장면에서도 흰 글자가 읽히게)

        public static CutsceneScreen Create(Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject("CutsceneScreen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<CutsceneScreen>();
            screen.Build(font);
            screen._canvas.enabled = false;
            return screen;
        }

        void Build(TMP_FontAsset font)
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = Order;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            _group = gameObject.AddComponent<CanvasGroup>();

            Stretch(new GameObject("Black", typeof(RectTransform)).AddComponent<Image>()).color = Color.black;
            _video = Stretch(new GameObject("Video", typeof(RectTransform)).AddComponent<RawImage>());
            _video.raycastTarget = false;
            _fit = _video.gameObject.AddComponent<AspectRatioFitter>();
            _fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;   // 화면 비율이 달라도 영상이 잘리지 않게(남는 곳은 검정)
            _band = Band();
            _title = Label(transform, "Title", font, 64f, new Vector2(0.5f, 0.24f), FontStyles.Bold);
            _line = Label(transform, "Line", font, 32f, new Vector2(0.5f, 0.16f), FontStyles.Normal);
            _hint = CreateSkipHint(transform, font);
        }

        internal static TextMeshProUGUI CreateSkipHint(Transform parent, TMP_FontAsset font)
        {
            var hint = Label(parent, "Hint", font, 22f, new Vector2(0.97f, 0.04f), FontStyles.Normal);
            hint.alignment = TextAlignmentOptions.BottomRight;
            hint.rectTransform.pivot = new Vector2(1f, 0f);
            hint.text = "Space · Enter · 클릭  건너뛰기";
            return hint;
        }

        T Stretch<T>(T graphic) where T : Graphic
        {
            RectTransform rect = graphic.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return graphic;
        }

        // 화면 아래 42%를 덮는 띠. 그림은 코드로 만든 세로 그러데이션(위 투명 → 아래 검정 75%)
        RawImage Band()
        {
            var texture = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) texture.SetPixel(0, y, new Color(0f, 0f, 0f, 0.75f * (1f - y / 63f)));
            texture.Apply();
            RawImage band = Stretch(new GameObject("Band", typeof(RectTransform)).AddComponent<RawImage>());
            band.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            band.texture = texture;
            band.raycastTarget = false;
            return band;
        }

        static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font,
            float size, Vector2 anchor, FontStyles style)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = anchor;
            label.rectTransform.sizeDelta = new Vector2(1700f, size * 1.6f);
            if (font != null) label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.outlineWidth = 0.2f;                      // 밝은 장면 위에서도 읽히게 검은 테
            label.outlineColor = new Color32(0, 0, 0, 220);
            label.raycastTarget = false;
            return label;
        }

        /// <summary>검정 화면으로 연다(영상은 첫 장이 나올 때 ShowVideo로 보인다). 제목·안내는 숨긴 채로.</summary>
        public void Open(string title, string line)
        {
            _canvas.enabled = true;
            _group.alpha = 1f;
            _video.enabled = false;
            _title.text = title;
            _line.text = line;
            SetTitleAlpha(0f);
            SetHint(false);
        }

        public void ShowVideo(Texture texture, float aspect)
        {
            _video.texture = texture;
            _fit.aspectRatio = aspect;
            _video.enabled = true;
        }

        public void SetHint(bool on) => _hint.enabled = on;

        public void SetTitleAlpha(float alpha)
        {
            _title.alpha = alpha;
            _line.alpha = alpha;
            _band.color = new Color(1f, 1f, 1f, alpha);   // 띠도 글자와 같이 나타난다
        }

        /// <summary>화면 전체(영상·글자)의 진하기. 닫을 때 1 → 0으로 옅어진다.</summary>
        public void SetAlpha(float alpha) => _group.alpha = alpha;

        public void Close()
        {
            _canvas.enabled = false;
            _video.texture = null;
        }
    }
}
