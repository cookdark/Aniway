using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>동물 선택 화면(SFR-001). 카드를 누른 순서가 번호키 1·2·3이 된다. 고른 카드를 다시 누르면 빠지고 번호를 다시 매긴다.
    /// 3마리를 다 고르면 나머지 카드는 같은 자리에서 오염된 모습으로 바뀐다.
    /// 규칙은 PartySelection이 정하고, 이 화면은 보여 주기만 한다.</summary>
    public class AnimalSelectScreen : MonoBehaviour
    {
        [SerializeField] MenuData _data;
        [SerializeField] ElementPalette _palette;
        [Tooltip("동물 6종. 칸 순서가 카드 순서다")]
        [SerializeField] AnimalCardData[] _animals = new AnimalCardData[0];
        [Tooltip("고를 카드. _animals와 같은 순서·같은 수")]
        [SerializeField] AnimalCard[] _cards = new AnimalCard[0];
        [SerializeField] TMPro.TMP_Text _selectionCount;
        [SerializeField] Button _randomButton;
        [SerializeField] Button _backButton;
        [SerializeField] Button _departButton;
        [SerializeField] InputActionReference _confirmAction;
        [SerializeField] InputActionReference _backAction;
        [Tooltip("돌아갈 타이틀 화면")]
        [SerializeField] GameObject _titleScreen;

        PartySelection _selection;
        FieldGuideAssets _fieldGuide;

        void Awake()
        {
            if (_animals.Length != _cards.Length || _animals.Length != RunSetup.PartySize * 2)
            {
                Debug.LogError($"{name}: 동물과 카드가 각각 {RunSetup.PartySize * 2}개 필요합니다.", this);
                enabled = false;
                return;
            }
            _fieldGuide = FieldGuideAssets.Load();
            _selection = new PartySelection(_animals.Length, RunSetup.PartySize, new System.Random());
            for (int i = 0; i < _animals.Length; i++)
            {
                _cards[i].Show(_animals[i], _palette);
                _cards[i].Clicked += OnCardClicked;
            }
            _randomButton.onClick.AddListener(PickRandom);
            _backButton.onClick.AddListener(Back);
            _departButton.onClick.AddListener(Depart);
        }

        // 화면에 들어올 때마다 처음부터 고른다
        void OnEnable()
        {
            if (_selection == null) return;
            _selection.Clear();
            Refresh();
            SetActions(true);
        }

        void OnDisable() => SetActions(false);

        void Update()
        {
            if (SceneFader.IsBusy || CutscenePlayer.IsPlaying) return;   // 오프닝 중엔 확인·뒤로 키를 안 받는다
            if (Pressed(_confirmAction)) Depart();
            else if (Pressed(_backAction)) Back();
        }

        void OnCardClicked(AnimalCard card)
        {
            if (SceneFader.IsBusy) return;
            if (_selection.Toggle(Array.IndexOf(_cards, card))) Refresh();
        }

        void PickRandom()
        {
            if (SceneFader.IsBusy) return;
            _selection.PickRandom();
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int order = _selection.OrderOf(i);
                _cards[i].SetOrder(order);
                _cards[i].SetCorrupted(_animals[i], _palette, i + 1, _selection.IsFull && order == 0, _fieldGuide);
            }
            if (_selectionCount != null)
                _selectionCount.text = $"{_selection.Picked.Count} / {RunSetup.PartySize} · " +
                    (_selection.IsFull ? "고르지 않은 동물은 이번 판의 적" : "카드를 눌러 선택하세요");
            _departButton.interactable = _selection.IsFull;
        }

        // 고른 순서와 안 고른 동물을 담아 첫 씬으로 넘어간다
        void Depart()
        {
            if (!_selection.IsFull || SceneFader.IsBusy) return;
            var party = new List<PlayerAnimalData>();
            foreach (int i in _selection.Picked) party.Add(_animals[i].Animal);
            var foes = new List<PlayerAnimalData>();
            foreach (int i in _selection.Unpicked()) foes.Add(_animals[i].Animal);
            RunSetup.Set(party, foes);
            SceneFader.Load(_data.FirstScene);
        }

        void Back()
        {
            if (SceneFader.IsBusy) return;
            SceneFader.Switch(() =>
            {
                _titleScreen.SetActive(true);
                gameObject.SetActive(false);
            });
        }

        void SetActions(bool on)
        {
            foreach (InputActionReference reference in new[] { _confirmAction, _backAction })
            {
                if (reference == null || reference.action == null) continue;
                if (on) reference.action.Enable();
                else reference.action.Disable();
            }
        }

        static bool Pressed(InputActionReference reference) =>
            reference != null && reference.action != null && reference.action.WasPressedThisFrame();
    }
}
