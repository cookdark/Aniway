using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageHudPartySlot : MonoBehaviour
    {
        [SerializeField] private Image _panel;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _hp;
        [SerializeField] private TMP_Text _satiety;
        [SerializeField] private Image _hpFill;
        [SerializeField] private Image _satietyFill;

        public void Show(int index, PlayerAnimalState state, bool selected, string selectedLabel = "현재")
        {
            if (state == null)
            {
                _name.text = $"{index + 1}   빈 슬롯";
                _hp.text = _satiety.text = "";
                _hpFill.fillAmount = _satietyFill.fillAmount = 0f;
                return;
            }

            string suffix = state.Status switch
            {
                PlayerAnimalStatus.Defeated => " · 전투 불능",
                PlayerAnimalStatus.Consumed => " · 포식",
                PlayerAnimalStatus.Returned => " · 귀향",
                _ => selected ? $" · {selectedLabel}" : ""
            };
            _name.text = $"{index + 1}   {state.Data.DisplayName}{suffix}\n{StageHudParty.ElementName(state.Data.Element)}";
            _panel.color = state.Status switch
            {
                PlayerAnimalStatus.Defeated => new Color(.31f, .13f, .16f, .94f),
                PlayerAnimalStatus.Consumed or PlayerAnimalStatus.Returned => new Color(.22f, .23f, .24f, .9f),
                _ => selected ? new Color(.13f, .31f, .37f, .97f) : new Color(.10f, .14f, .18f, .92f)
            };
            bool removed = state.Status is PlayerAnimalStatus.Consumed or PlayerAnimalStatus.Returned;
            _hp.text = removed ? "" : $"HP {state.Hp}/{state.MaxHp}";
            _satiety.text = removed ? "" : state.Satiety <= 0f ? "포만감 0 · 고갈" : $"포만감 {state.Satiety:0}/{state.MaximumSatiety:0}";
            _hpFill.fillAmount = removed ? 0f : state.Hp / (float)state.MaxHp;
            _satietyFill.fillAmount = !removed && state.MaximumSatiety > 0f ? state.Satiety / state.MaximumSatiety : 0f;
        }
    }
}
