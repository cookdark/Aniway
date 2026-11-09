using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>작별 창의 동물 칸 하나(새 디자인): 번호 배지 · 동물 그림 · 이름 · HP 막대(현재/최대) · 포만감 막대(현재 값).
    /// 고르면 밝은 테 그림을 켜고, 전투 불능·포식·귀향이면 막대 대신 상태 글자를 보인다. 무엇을 보일지는 StageFarewellPanel이 정해서 넘긴다.
    /// HUD의 칸(StageHudPartySlot)과 따로 둔다 — HUD는 HUD대로, 작별 창은 작별 창대로 모양을 바꿀 수 있게.</summary>
    public sealed class FarewellSlotView : MonoBehaviour
    {
        [SerializeField] private GameObject _selectedLook;
        [SerializeField] private TMP_Text _number, _name, _hpText, _hungerText, _status;
        [SerializeField] private Image _portrait, _hpFill, _hungerFill;
        [SerializeField] private GameObject _bars;
        [Tooltip("동물 그림 1px을 몇 칸으로 그릴지(1080p에서 정수배라야 픽셀이 고르다)")]
        [SerializeField] private float _portraitScale = 3f;
        [Tooltip("동물 그림이 없을 때 그림 칸의 색")]
        [SerializeField] private Color _emptyPortrait = new Color(1f, 1f, 1f, 0.15f);
        [Tooltip("포만감 막대가 반 넘게 차 있을 때 숫자 색(밝은 노란 막대 위)")]
        [SerializeField] private Color _hungerTextOnBar = new Color(0.16f, 0.08f, 0.02f);
        [Tooltip("포만감 막대가 반보다 적을 때 숫자 색(어두운 빈 바탕 위)")]
        [SerializeField] private Color _hungerTextOnEmpty = new Color(0.95f, 0.95f, 0.97f);

        /// <summary>index: 파티 칸 번호(0부터). card: 그 동물의 카드 데이터(그림). 빈 칸이면 state가 null이다.</summary>
        public void Show(int index, PlayerAnimalState state, AnimalCardData card, bool selected)
        {
            _number.text = (index + 1).ToString();
            _selectedLook.SetActive(selected && state != null && state.IsPlayable);
            if (state == null)
            {
                _name.text = "빈 칸";
                ShowPortrait(null);
                _bars.SetActive(false);
                _status.text = "";
                return;
            }
            _name.text = state.Data.DisplayName;
            ShowPortrait(card != null ? card.Portrait : null);
            string status = StatusText(state.Status);
            _status.text = status;
            _bars.SetActive(status.Length == 0);
            if (status.Length > 0) return;
            // HP 숫자는 흰 글자 그대로(빨간 막대·빈 바탕 모두에서 읽힌다)
            _hpText.text = $"{state.Hp}/{state.MaxHp}";
            _hpFill.fillAmount = state.MaxHp > 0 ? state.Hp / (float)state.MaxHp : 0f;
            // 포만감 숫자는 막대 가운데에 있다: 반 넘게 차 있으면 숫자 뒤가 밝은 노란 막대라 어두운 글자, 아니면 어두운 빈 바탕이라 밝은 글자
            float hunger = state.MaximumSatiety > 0f ? state.Satiety / state.MaximumSatiety : 0f;
            _hungerText.text = $"{state.Satiety:0}";
            _hungerFill.fillAmount = hunger;
            _hungerText.color = hunger >= 0.5f ? _hungerTextOnBar : _hungerTextOnEmpty;
        }

        // 고를 수 없는 동물만 상태 글자를 보인다(고를 수 있으면 빈 글자 → 막대를 보인다)
        static string StatusText(PlayerAnimalStatus status) => status switch
        {
            PlayerAnimalStatus.Defeated => "전투 불능",
            PlayerAnimalStatus.Consumed => "포식",
            PlayerAnimalStatus.Returned => "귀향",
            _ => "",
        };

        void ShowPortrait(Sprite sprite)
        {
            _portrait.sprite = sprite;
            _portrait.color = sprite != null ? Color.white : _emptyPortrait;
            if (sprite != null) _portrait.rectTransform.sizeDelta = sprite.rect.size * _portraitScale;
        }
    }
}
