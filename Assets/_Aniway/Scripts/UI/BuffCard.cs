using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>버프 선택 창의 카드 한 장: 그림·이름·효과·수치·대상. 고르면 굵은 테두리가 켜진다.
    /// 모양은 BuffCard 프리팹에서 바꾼다. 2스테이지 추천 동물 태그 자리(RecommendTag)는 아직 비워 둔다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class BuffCard : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name, _effect, _amount, _target;
        [SerializeField] private GameObject _selectedBorder;
        [Tooltip("버프에 그림이 없을 때 그림 칸의 색")]
        [SerializeField] private Color _emptyIconColor = new Color(0.3f, 0.34f, 0.42f);

        public Button Button => GetComponent<Button>();

        public void Show(BuffData buff, bool selected)
        {
            _icon.sprite = buff.Icon;
            _icon.color = buff.Icon != null ? Color.white : _emptyIconColor;
            _name.text = buff.DisplayName;
            _effect.text = buff.Effect;
            _amount.text = buff.AmountText;
            _target.text = "대상: " + buff.Target;
            _selectedBorder.SetActive(selected);
        }
    }
}
