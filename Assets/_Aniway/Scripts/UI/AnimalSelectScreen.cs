using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>동물 선택 화면(SFR-001). 카드를 누른 순서가 번호키 1·2·3이 된다. 고른 카드를 다시 누르면 빠지고 번호를 다시 매긴다.
    /// 고르지 않은 동물은 '이번 판의 적' 칸에 바로 보인다. 3마리가 차면 출발(Enter)이 켜지고, Esc나 '타이틀로'는 타이틀로 돌아간다.
    /// 규칙은 PartySelection이 정하고, 이 화면은 보여 주기만 한다.</summary>
    public class AnimalSelectScreen : MonoBehaviour
    {
        [SerializeField] MenuData _data;
        [SerializeField] ElementPalette _palette;
        [Tooltip("동물 6종. 칸 순서가 카드 순서다")]
        [SerializeField] AnimalCardData[] _animals = new AnimalCardData[0];
        [Tooltip("고를 카드. _animals와 같은 순서·같은 수")]
        [SerializeField] AnimalCard[] _cards = new AnimalCard[0];
        [Tooltip("'이번 판의 적' 카드. _animals와 같은 순서·같은 수. 안 고른 동물만 켠다")]
        [SerializeField] AnimalCard[] _enemyCards = new AnimalCard[0];
        [Tooltip("3마리를 다 고르기 전에만 보이는 안내(예: '고르지 않은 동물이 적이 된다')")]
        [SerializeField] GameObject _enemyHint;
        [SerializeField] Button _randomButton;
        [SerializeField] Button _backButton;
        [SerializeField] Button _departButton;
        [SerializeField] InputActionReference _confirmAction;
        [SerializeField] InputActionReference _backAction;
        [Tooltip("돌아갈 타이틀 화면")]
        [SerializeField] GameObject _titleScreen;

        PartySelection _selection;

        void Awake()
        {
            if (_animals.Length != _cards.Length || _animals.Length != _enemyCards.Length || _animals.Length < RunSetup.PartySize * 2)
            {
                Debug.LogError($"{name}: 동물·카드·적 카드 수가 같아야 하고 {RunSetup.PartySize * 2}개 이상이어야 한다", this);
                enabled = false;
                return;
            }
            _selection = new PartySelection(_animals.Length, RunSetup.PartySize, new System.Random());
            for (int i = 0; i < _animals.Length; i++)
            {
                _cards[i].Show(_animals[i], _palette);
                _cards[i].Clicked += OnCardClicked;
                _enemyCards[i].ShowAsEnemy(_animals[i], _palette);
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
            if (SceneFader.IsBusy) return;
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
            for (int i = 0; i < _cards.Length; i++) _cards[i].SetOrder(_selection.OrderOf(i));
            List<int> rest = _selection.Unpicked();
            for (int i = 0; i < _enemyCards.Length; i++) _enemyCards[i].gameObject.SetActive(rest.Contains(i));
            if (_enemyHint != null) _enemyHint.SetActive(!_selection.IsFull);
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
