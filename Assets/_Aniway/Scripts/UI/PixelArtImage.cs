using UnityEngine;

namespace AniWay
{
    /// <summary>픽셀 그림을 화면에서 늘 정수배로 키운다(픽셀이 고르게 보이게). 그림 자체는 Point 필터로 가져온다.
    /// 예: 원본 48px, 1080p에서 4배 → 192px. 900p는 화면 배율 0.83이라 3.3배가 되는데 3배(144px)로, 720p는 2배(96px)로 내린다.
    /// 화면 배율 = 이 그림의 실제 크기 비율(lossyScale) — 캔버스 배율과 카드를 줄여 놓은 배율이 모두 들어 있다.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class PixelArtImage : MonoBehaviour
    {
        [Tooltip("원본 그림의 한 변(px)")]
        [SerializeField, Min(1)] int _sourcePixels = 48;
        [Tooltip("화면 배율이 1(1920×1080, 줄이지 않은 카드)일 때의 배수")]
        [SerializeField, Min(1)] int _multiplierAtFullSize = 4;

        RectTransform _rect;
        float _lastScale = -1f;

        void Awake() => _rect = (RectTransform)transform;

        // 해상도를 바꾸면 배율도 바뀌므로 매 프레임 보되, 배율이 같으면 아무것도 안 한다
        void LateUpdate()
        {
            float scale = Mathf.Abs(_rect.lossyScale.x);
            if (scale <= 0f || Mathf.Approximately(scale, _lastScale)) return;
            _lastScale = scale;
            int multiplier = Mathf.Max(1, Mathf.FloorToInt(_multiplierAtFullSize * scale + 0.001f));
            float size = _sourcePixels * multiplier / scale;   // 화면에서 원본 × 배수 px가 되는 크기
            _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size);
            _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
        }
    }
}
