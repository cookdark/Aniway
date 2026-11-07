using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageFarewellPanel : MonoBehaviour
    {
        [SerializeField] private PlayerPartyController _party;
        [SerializeField] private PlayerFarewellController _farewell;
        [SerializeField] private GameObject _panel;
        [SerializeField] private AnimalCardData[] _animals;
        [SerializeField] private StageHudPartySlot[] _cards;
        [SerializeField] private Button[] _animalButtons;
        [SerializeField] private Button _consume, _homecoming, _confirm;
        [SerializeField] private TMP_Text _skillPreview, _traitPreview, _message;

        private int _slot = -1;
        private PlayerAnimalStatus? _method;

        private void Awake()
        {
            for (int i = 0; i < _animalButtons.Length; i++)
            {
                int index = i;
                _animalButtons[i].onClick.AddListener(() => SelectAnimal(index));
            }

            _consume.onClick.AddListener(() => SelectMethod(PlayerAnimalStatus.Consumed));
            _homecoming.onClick.AddListener(() => SelectMethod(PlayerAnimalStatus.Returned));
            _confirm.onClick.AddListener(Confirm);
        }

        private void OnEnable()
        {
            _farewell.Changed += RefreshVisibility;
            RefreshVisibility();
        }

        private void OnDisable() => _farewell.Changed -= RefreshVisibility;

        private void RefreshVisibility()
        {
            if (_panel.activeSelf == _farewell.IsSelecting) return;

            _slot = -1;
            _method = null;
            _panel.SetActive(_farewell.IsSelecting);
            if (_farewell.IsSelecting) Refresh();
        }

        private void SelectAnimal(int slot)
        {
            if (!_farewell.IsSelecting || !_party.IsPlayable(slot)) return;
            _slot = slot;
            Refresh();
        }

        private void SelectMethod(PlayerAnimalStatus method)
        {
            if (!_farewell.IsSelecting || _slot < 0) return;
            _method = method;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Show(i, _party.GetState(i), i == _slot, "선택");
                _animalButtons[i].interactable = _party.IsPlayable(i);
            }

            bool hasAnimal = _slot >= 0 && _party.IsPlayable(_slot);
            PlayerAnimalData animal = hasAnimal ? _party.GetState(_slot).Data : null;
            AnimalCardData card = null;
            foreach (AnimalCardData entry in _animals)
            {
                if (entry != null && entry.Animal == animal)
                {
                    card = entry;
                    break;
                }
            }

            _skillPreview.text = card != null ? $"{card.SkillName}\n{card.SkillLine}"
                : hasAnimal ? StageHudParty.SkillName(_party.GetSlot(_slot).Skill) : "동물을 선택하세요";
            _traitPreview.text = card != null ? $"{card.TraitName}\n{card.TraitLine}"
                : hasAnimal ? "선택한 동물의 고유 습성" : "동물을 선택하세요";
            ShowMethod(_consume, PlayerAnimalStatus.Consumed, hasAnimal);
            ShowMethod(_homecoming, PlayerAnimalStatus.Returned, hasAnimal);
            _confirm.interactable = hasAnimal && _method.HasValue;
            _message.text = _confirm.interactable
                ? $"{animal.DisplayName} · {(_method == PlayerAnimalStatus.Consumed ? "포식" : "귀향")}\n작별한 동물은 더 이상 조작할 수 없습니다."
                : "작별한 동물은 더 이상 조작할 수 없습니다.";
        }

        private void ShowMethod(Button button, PlayerAnimalStatus method, bool hasAnimal)
        {
            button.interactable = hasAnimal;
            button.image.color = _method == method ? new Color(.13f, .31f, .37f) : new Color(.10f, .14f, .18f);
        }

        private void Confirm()
        {
            if (!_farewell.IsSelecting || !_confirm.interactable) return;
            // 미리보기에서는 파티를 바꾸지 않고, 최종 확인에서만 기존 작별 처리를 호출합니다.
            bool confirmed = _method == PlayerAnimalStatus.Consumed
                ? _farewell.TryConfirmConsumption(_slot)
                : _farewell.TryConfirmHomecoming(_slot);
            if (!confirmed) _message.text = "작별을 완료할 수 없습니다. 동물과 방식을 다시 확인하세요.";
        }
    }
}
