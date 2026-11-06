using UnityEngine;
using UnityEngine.EventSystems;

namespace AniWay
{
    /// <summary>마우스를 올린 동안만 짧은 안내(예: 업적 버튼의 '준비 중')를 보인다. 글자와 위치는 Hint 오브젝트에서 바꾼다.
    /// 누를 수 없는(회색) 버튼에도 마우스 올림은 전달되므로 안내가 나온다.</summary>
    public class HoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] GameObject _hint;

        void Awake() => Show(false);
        void OnDisable() => Show(false);

        public void OnPointerEnter(PointerEventData eventData) => Show(true);
        public void OnPointerExit(PointerEventData eventData) => Show(false);

        void Show(bool show)
        {
            if (_hint != null) _hint.SetActive(show);
        }
    }
}
