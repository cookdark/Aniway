using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>모든 메뉴 버튼·카드의 공통 동작: 마우스를 올리면 테두리를 보이고, 누르면 클릭 소리를 내고, 누른 뒤 선택 표시를 지운다.
    /// 테두리 모양·색은 프리팹의 HoverBorder에서 바꾼다. 누를 수 없는 버튼(회색)에는 테두리를 보이지 않는다.
    /// 그림 버튼(Sprite Swap: 평소·올림·누름 그림)은 테두리 대신 그림이 바뀌고, 누를 수 없을 때는 색을 어둡게 곱한다.</summary>
    [RequireComponent(typeof(Button))]
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("마우스를 올렸을 때만 켜는 테두리")]
        [SerializeField] GameObject _hoverBorder;
        [Tooltip("그림 버튼을 누를 수 없을 때 곱하는 색")]
        [SerializeField] Color _disabledTint = new Color(0.55f, 0.55f, 0.55f, 0.85f);

        Button _button;
        bool _wasInteractable = true;

        void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
            ShowBorder(false);
        }

        void OnDisable() => ShowBorder(false);

        // 그림 바꾸기 방식에는 '누를 수 없음' 그림이 따로 없어서, 바뀔 때만 색을 어둡게/원래대로 한다
        void LateUpdate()
        {
            bool interactable = _button.IsInteractable();
            if (_button.transition != Selectable.Transition.SpriteSwap || interactable == _wasInteractable) return;
            _wasInteractable = interactable;
            if (_button.targetGraphic != null) _button.targetGraphic.color = interactable ? Color.white : _disabledTint;
        }

        public void OnPointerEnter(PointerEventData eventData) => ShowBorder(_button.interactable);
        public void OnPointerExit(PointerEventData eventData) => ShowBorder(false);

        // 누르면 EventSystem이 이 버튼을 '선택됨'으로 남겨 두는데, 마우스로만 조작하므로 바로 지운다
        void OnClicked()
        {
            ClickSound.Play();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void ShowBorder(bool show)
        {
            if (_hoverBorder != null) _hoverBorder.SetActive(show);
        }
    }
}
