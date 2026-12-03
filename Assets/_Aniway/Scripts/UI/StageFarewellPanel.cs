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
        [Tooltip("새 디자인 동물 칸. 연결돼 있으면 _cards 대신 이것을 쓴다")]
        [SerializeField] private FarewellSlotView[] _slotViews = new FarewellSlotView[0];
        [SerializeField] private Button[] _animalButtons;
        [SerializeField] private Button _consume, _homecoming, _confirm;
        [SerializeField] private TMP_Text _skillPreview, _traitPreview, _message;

        [SerializeField] private Sprite _swampPreview, _desertPreview;
        [SerializeField] private Image _nextRegionCard;
        [SerializeField] private TMP_Text _nextRegionBoss, _nextRegionTerrain;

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

            Transform blessingIcon = _homecoming.transform.Find("Blessing");
            if (blessingIcon != null && blessingIcon.TryGetComponent(out Image icon))
            {
                PlayerBlessings blessings = _farewell.GetComponent<PlayerBlessings>();
                EffectTooltip.Bind(icon, _message.font,
                    () => EffectTooltip.BlessingInfo(blessings, _party.CurrentState));
            }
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
            if (!_farewell.IsSelecting) return;

            for (int i = 0; i < _animalButtons.Length; i++)
            {
                if (!_party.IsPlayable(i)) continue;
                _slot = i;
                break;
            }

            ShowNextRegion();
            Refresh();
        }

        private void ShowNextRegion()
        {
            if (_nextRegionCard == null || _nextRegionBoss == null || _nextRegionTerrain == null) return;

            // 작별을 확정하기 전이라 완료 횟수는 현재 스테이지보다 하나 작습니다.
            var (art, boss, terrain) = _farewell.CompletedStage switch
            {
                0 => (_swampPreview, "오염된 악어", "늪"),
                1 => (_desertPreview, "오염된 전갈", "사막"),
                _ => (null, "", ""),
            };
            _nextRegionCard.sprite = art;
            _nextRegionCard.gameObject.SetActive(art != null);
            _nextRegionBoss.text = boss;
            _nextRegionTerrain.text = $"다음 지형 · {terrain}";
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
            for (int i = 0; i < _animalButtons.Length; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                if (i < _slotViews.Length) _slotViews[i].Show(i, state, CardOf(state != null ? state.Data : null), i == _slot);
                else _cards[i].Show(i, state, i == _slot, "선택");
                _animalButtons[i].interactable = _party.IsPlayable(i);
            }

            bool hasAnimal = _slot >= 0 && _party.IsPlayable(_slot);
            PlayerAnimalData animal = hasAnimal ? _party.GetState(_slot).Data : null;
            AnimalCardData card = CardOf(animal);

            if (_skillPreview != null)
                _skillPreview.text = card != null ? $"{card.SkillName}\n{card.SkillLine}"
                    : hasAnimal ? StageHudParty.SkillName(_party.GetSlot(_slot).Skill) : "동물을 선택하세요";
            if (_traitPreview != null)
                _traitPreview.text = card != null ? $"{card.TraitName}\n{card.TraitLine}"
                    : hasAnimal ? "선택한 동물의 고유 습성" : "동물을 선택하세요";
            ShowMethod(_consume, PlayerAnimalStatus.Consumed, hasAnimal, card);
            ShowMethod(_homecoming, PlayerAnimalStatus.Returned, hasAnimal, card);
            _confirm.interactable = hasAnimal && _method.HasValue;
            _message.text = "";
            _message.transform.parent.gameObject.SetActive(false);
        }

        private void ShowMethod(Button button, PlayerAnimalStatus method, bool hasAnimal, AnimalCardData card)
        {
            button.interactable = hasAnimal;
            // 디자인 카드가 아이콘과 선택 테두리를 표시합니다.
            if (button.TryGetComponent(out FarewellMethodView view)) view.Show(hasAnimal ? card : null, _method == method);
            else button.image.color = _method == method ? new Color(.13f, .31f, .37f) : new Color(.10f, .14f, .18f);
        }

        private AnimalCardData CardOf(PlayerAnimalData animal)
        {
            if (animal == null) return null;
            foreach (AnimalCardData entry in _animals)
                if (entry != null && entry.Animal == animal) return entry;
            return null;
        }

        private void Confirm()
        {
            if (!_farewell.IsSelecting || !_confirm.interactable) return;
            // 미리보기에서는 파티를 바꾸지 않고, 최종 확인에서만 기존 작별 처리를 호출합니다.
            bool confirmed = _method == PlayerAnimalStatus.Consumed
                ? _farewell.TryConfirmConsumption(_slot)
                : _farewell.TryConfirmHomecoming(_slot);
            if (!confirmed)
            {
                _message.text = "작별을 완료할 수 없습니다. 동물과 방식을 다시 확인하세요.";
                _message.transform.parent.gameObject.SetActive(true);
            }
        }
    }
}
