using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>포식·귀향 카드의 선택 테두리와 동물별 아이콘을 갱신합니다.</summary>
    public sealed class FarewellMethodView : MonoBehaviour
    {
        [SerializeField] private bool _isConsume = true;
        [SerializeField] private GameObject _selectedLook;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _iconName;

        public void Show(AnimalCardData card, bool selected)
        {
            bool showSelection = selected && card != null;
            Image face = GetComponent<Image>();
            Image selectedFace = _selectedLook.GetComponent<Image>();
            bool canSwapSprite = face != null && face.sprite != null && selectedFace != null && selectedFace.sprite != null;
            if (canSwapSprite)
                face.overrideSprite = showSelection ? selectedFace.sprite : null;
            _selectedLook.SetActive(showSelection && !canSwapSprite);
            Sprite icon = card == null ? null : _isConsume ? card.SkillIcon : card.TraitIcon;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _iconName.text = card == null ? "" : _isConsume ? card.SkillName : card.TraitName;
        }
    }
}
