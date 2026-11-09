using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>버튼이 눌린 동안만 그림을 '눌림 그림'으로 바꾼다(작별 창 최종 확인).
    /// 평소·마우스 올림·누를 수 없음은 버튼의 색 곱하기(Color Tint)가 맡는다. Unity 버튼은 색 바꾸기와 그림 바꾸기를 함께 쓸 수 없어서 눌림만 따로 둔다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class PressedArt : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Sprite _pressed;

        private Button _button;
        private Sprite _normal;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _normal = _button.image.sprite;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pressed != null && _button.IsInteractable()) _button.image.sprite = _pressed;
        }

        public void OnPointerUp(PointerEventData eventData) => Restore();
        public void OnPointerExit(PointerEventData eventData) => Restore();
        private void OnDisable() => Restore();

        private void Restore()
        {
            if (_button != null) _button.image.sprite = _normal;
        }
    }
}
