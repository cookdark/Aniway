using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AniWay
{
    /// <summary>작별 창의 방식 카드 하나(포식 또는 귀향, 새 디자인). 고른 동물에 맞춰 아이콘과 이름을 바꾸고, 고르면 밝은 테 그림을 켠다.
    /// 마우스를 올리면 툴팁으로 얻는 것(+, 초록)과 잃는 것(−, 빨강)을 한 줄씩 보인다. 줄 순서는 계승 → 즉시 보상 → 잃는 것(명세서 작별 창 규칙).
    /// 이름과 한 줄 효과는 동물 카드 데이터에서 읽는다. 무엇을 보일지는 StageFarewellPanel이 정해서 넘긴다.</summary>
    public sealed class FarewellMethodView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("켜면 포식 카드(스킬을 얻고 습성을 잃는다), 끄면 귀향 카드(습성을 얻고 스킬을 잃는다)")]
        [SerializeField] private bool _isConsume = true;
        [SerializeField] private GameObject _selectedLook;
        [SerializeField] private UnityEngine.UI.Image _icon;
        [SerializeField] private TMP_Text _iconName;
        [SerializeField] private GameObject _tooltip;
        [SerializeField] private TMP_Text _tooltipText;
        [SerializeField] private Color _gainColor = new Color(0.42f, 0.89f, 0.55f);
        [SerializeField] private Color _lossColor = new Color(1f, 0.48f, 0.42f);

        private bool _hasAnimal;

        /// <summary>card: 고른 동물의 카드 데이터(아직 안 골랐으면 null → 아이콘·이름·툴팁 없음).</summary>
        public void Show(AnimalCardData card, bool selected)
        {
            _hasAnimal = card != null;
            _selectedLook.SetActive(selected && _hasAnimal);
            Sprite icon = !_hasAnimal ? null : _isConsume ? card.SkillIcon : card.TraitIcon;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _iconName.text = !_hasAnimal ? "" : _isConsume ? card.SkillName : card.TraitName;
            _tooltipText.text = _hasAnimal ? TooltipLines(card) : "";
            if (!_hasAnimal) _tooltip.SetActive(false);
        }

        // 포식: + 스킬 — 한 줄 효과 / + 남은 동물 전원 포만감 최대 회복 / − 습성
        // 귀향: + 습성 — 한 줄 효과 / + 파티 공용 축복 1개 / − 스킬
        string TooltipLines(AnimalCardData card)
        {
            return _isConsume
                ? $"{Gain($"{card.SkillName} — {card.SkillLine}")}\n{Gain("남은 동물 전원 포만감 최대 회복")}\n{Loss(card.TraitName)}"
                : $"{Gain($"{card.TraitName} — {card.TraitLine}")}\n{Gain("파티 공용 축복 1개")}\n{Loss(card.SkillName)}";
        }

        string Gain(string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(_gainColor)}>+ {text}</color>";
        string Loss(string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(_lossColor)}>− {text}</color>";

        public void OnPointerEnter(PointerEventData eventData) => _tooltip.SetActive(_hasAnimal);
        public void OnPointerExit(PointerEventData eventData) => _tooltip.SetActive(false);
        private void OnDisable() => _tooltip.SetActive(false);
    }
}
