using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>동물 카드 한 장. 같은 프리팹을 두 가지로 쓴다.
    /// 고를 카드: 그림·이름·속성·HP·스킬·습성 + 고른 번호. '이번 판의 적' 카드: 오염된 색의 그림·이름·적 성향(누를 수 없음).
    /// 글자 크기·색·자리는 프리팹에서 바꾸고, 여기서는 내용만 넣는다.</summary>
    [RequireComponent(typeof(Button))]
    public class AnimalCard : MonoBehaviour
    {
        [Header("공통")]
        [SerializeField] Image _portrait;
        [Tooltip("그림이 있을 때 그림에 곱하는 색(보통 흰색 = 그대로)")]
        [SerializeField] Color _portraitTint = Color.white;
        [SerializeField] TMP_Text _name;
        [SerializeField] Image _elementBadge;
        [SerializeField] TMP_Text _element;

        [Header("고를 카드")]
        [Tooltip("HP·스킬·습성 줄을 묶은 오브젝트. 적 카드에서는 숨긴다")]
        [SerializeField] GameObject _playerOnly;
        [SerializeField] TMP_Text _hp;
        [SerializeField] TMP_Text _skillName;
        [SerializeField] TMP_Text _skillLine;
        [SerializeField] TMP_Text _traitName;
        [SerializeField] TMP_Text _traitLine;
        [Tooltip("고르면 켜는 굵은 테두리")]
        [SerializeField] GameObject _selectedBorder;
        [Tooltip("고른 번호(1·2·3) 표시")]
        [SerializeField] GameObject _numberBadge;
        [SerializeField] TMP_Text _number;

        [Header("적 카드")]
        [Tooltip("적 성향 줄을 묶은 오브젝트. 고를 카드에서는 숨긴다")]
        [SerializeField] GameObject _enemyOnly;
        [SerializeField] TMP_Text _enemyStyle;

        public event Action<AnimalCard> Clicked;

        void Awake() => GetComponent<Button>().onClick.AddListener(() => Clicked?.Invoke(this));

        /// <summary>고를 카드로 보인다.</summary>
        public void Show(AnimalCardData data, ElementPalette palette)
        {
            ShowCommon(data, palette, false);
            PlayerAnimalData animal = data.Animal;
            _hp.text = animal.HealthData != null ? animal.HealthData.MaxHp.ToString() : "-";
            _skillName.text = data.SkillName;
            _skillLine.text = data.SkillLine;
            _traitName.text = data.TraitName;
            _traitLine.text = data.TraitLine;
            SetOrder(0);
        }

        /// <summary>'이번 판의 적' 카드로 보인다. 누를 수 없고 마우스를 올려도 테두리가 없다.</summary>
        public void ShowAsEnemy(AnimalCardData data, ElementPalette palette)
        {
            ShowCommon(data, palette, true);
            _enemyStyle.text = data.EnemyStyle;
            SetOrder(0);
            GetComponent<Button>().enabled = false;
            var hover = GetComponent<MenuButton>();
            if (hover != null) hover.enabled = false;
        }

        /// <summary>고른 번호를 보인다. 0이면 안 고른 카드.</summary>
        public void SetOrder(int order)
        {
            bool picked = order > 0;
            _selectedBorder.SetActive(picked);
            _numberBadge.SetActive(picked);
            _number.text = picked ? order.ToString() : "";
        }

        void ShowCommon(AnimalCardData data, ElementPalette palette, bool asEnemy)
        {
            PlayerAnimalData animal = data.Animal;
            _name.text = animal.DisplayName;
            ElementPalette.Entry element = palette.Find(animal.Element);
            _element.text = element != null ? element.DisplayName : "";
            if (element != null) _elementBadge.color = element.Color;

            // 그림이 아직 없으면 몸 색 상자로 대신한다. 적이면 오염 색을 곱한다
            _portrait.sprite = data.Portrait;
            Color color = data.Portrait != null ? _portraitTint : animal.BodyColor;
            _portrait.color = asEnemy ? color * palette.CorruptedTint : color;

            _playerOnly.SetActive(!asEnemy);
            _enemyOnly.SetActive(asEnemy);
        }
    }
}
