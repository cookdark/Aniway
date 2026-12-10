using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>포식·귀향 카드의 선택 테두리와 동물별 아이콘을 갱신합니다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FarewellMethodView : MonoBehaviour
    {
        [SerializeField] private bool _isConsume = true;
        [SerializeField] private GameObject _selectedLook;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _iconName;

        private AnimalCardData _card;

        private void Awake() => EffectTooltip.Bind(_icon, _iconName.font, () => _card == null ? default
            : _isConsume ? (_card.SkillName, _card.SkillLine) : (_card.TraitName, _card.TraitLine));

        public void Show(AnimalCardData card, bool selected)
        {
            _card = card;
            bool showSelection = selected && card != null;
            GetComponent<CanvasGroup>().alpha = showSelection ? 1f : 0.72f;
            _selectedLook.SetActive(showSelection);
            Sprite icon = card == null ? null : _isConsume ? card.SkillIcon : card.TraitIcon;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _iconName.text = card == null ? "" : _isConsume ? card.SkillName : card.TraitName;
        }
    }
}
