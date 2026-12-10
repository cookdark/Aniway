using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>버프 선택 창의 카드 한 장: 아이콘·이름·분류·설명(효과 + 수치)과 추천 동물 그림.
    /// 카드 그림(평소)이 바탕이고, 고르면 '고른 모양'(밝은 테 그림)을 위에 켠다. 모양·자리는 BuffCard 프리팹(메뉴가 만든다)에 있다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class BuffCard : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name, _category, _description;
        [SerializeField] private GameObject _selectedLook;
        [Tooltip("추천 동물 액자. 가로 줄 세우기라 보이는 액자만 가운데로 모인다")]
        [SerializeField] private GameObject[] _recommendSlots;
        [Tooltip("액자 안의 동물 그림(액자와 같은 순서)")]
        [SerializeField] private Image[] _recommendPortraits;
        [Tooltip("동물 그림 1px을 몇 칸으로 그릴지. 1080p에서 정수배라야 픽셀이 고르다")]
        [SerializeField] private float _portraitScale = 2f;
        [Tooltip("버프에 그림이 없을 때 그림 칸의 색")]
        [SerializeField] private Color _emptyIconColor = new Color(0.3f, 0.34f, 0.42f);

        public Button Button => GetComponent<Button>();

        /// <summary>recommended: 추천 동물 중 지금 파티에서 살아 있는 동물의 그림(버프 창이 골라 준다).</summary>
        public void Show(BuffData buff, bool selected, IReadOnlyList<Sprite> recommended)
        {
            _icon.sprite = buff.Icon;
            _icon.color = buff.Icon != null ? Color.white : _emptyIconColor;
            _name.text = buff.DisplayName;
            _category.text = buff.CategoryName;
            _description.text = buff.Description;
            _selectedLook.SetActive(selected);
            for (int i = 0; i < _recommendSlots.Length; i++)
            {
                bool shown = i < recommended.Count;
                _recommendSlots[i].SetActive(shown);
                if (!shown) continue;
                _recommendPortraits[i].sprite = recommended[i];
                _recommendPortraits[i].rectTransform.sizeDelta = recommended[i].rect.size * _portraitScale;
            }
        }
    }
}
