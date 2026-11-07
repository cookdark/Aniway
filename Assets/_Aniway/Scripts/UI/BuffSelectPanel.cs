using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>보스를 클리어하면 여는 버프 선택 창. 후보군에서 서로 다른 버프 2개를 보여 주고, 카드를 고른 뒤 '선택'을 누르면 그 버프 하나만 얻는다.
    /// 여는 동안 게임 시간을 멈추고(포만감 소모 포함) 이동·공격 입력을 잠근다. 작별 창과 같은 방식이다.
    /// 닫을 때는 시간을 먼저 되돌린 뒤 알린다 → 바로 이어서 여는 작별 창이 멈춘 시간을 '이전 값'으로 기억하지 않게.</summary>
    public sealed class BuffSelectPanel : MonoBehaviour
    {
        [Tooltip("켜고 끄는 화면(어두운 바탕 + 카드). 이 오브젝트의 자식")]
        [SerializeField] private GameObject _window;
        [SerializeField] private BuffCard[] _cards;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _message;

        private readonly List<BuffData> _offer = new List<BuffData>();
        private PlayerBuffs _buffs;
        private PlayerInputReader _input;
        private Action _chosen;
        private float _previousTimeScale = 1f;
        private int _selected = -1;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                _cards[i].Button.onClick.AddListener(() => Select(index));
            }
            _confirm.onClick.AddListener(Confirm);
            _window.SetActive(false);
        }

        /// <summary>후보를 뽑아 창을 연다(PlayerBuffs.TryOpenSelection이 부른다). 적용할 수 있는 후보가 없으면 false → 버프 없이 넘어간다.</summary>
        public bool Open(PlayerBuffs buffs, StageBuffPool pool, Action chosen)
        {
            if (IsOpen || buffs == null || pool == null) return false;
            pool.Draw(_offer);
            if (_offer.Count == 0) return false;

            _buffs = buffs;
            _input = buffs.GetComponent<PlayerInputReader>();
            _chosen = chosen;
            _selected = -1;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_input != null) _input.SetGameplayBlocked(this, true);
            IsOpen = true;
            _window.SetActive(true);
            Refresh();
            return true;
        }

        private void Select(int index)
        {
            if (!IsOpen || index >= _offer.Count) return;
            _selected = index;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                bool shown = i < _offer.Count;
                _cards[i].gameObject.SetActive(shown);
                if (shown) _cards[i].Show(_offer[i], i == _selected);
            }
            _confirm.interactable = _selected >= 0;
            _message.text = _selected >= 0
                ? $"{_offer[_selected].DisplayName} — 파티 전체에 걸리고 작별 뒤에도 남습니다."
                : "버프 하나를 고르세요.";
        }

        // 먼저 닫아서, 같은 창에서 '선택'을 여러 번 눌러도 버프는 한 번만 준다
        private void Confirm()
        {
            if (!IsOpen || _selected < 0) return;
            BuffData buff = _offer[_selected];
            Action chosen = _chosen;
            Close();
            _buffs.Add(buff);
            chosen?.Invoke();
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _chosen = null;
            _window.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }

        // 씬이 바뀌거나 창이 꺼지면 멈춤·입력 잠금을 풀어 둔다(버프는 주지 않는다)
        private void OnDisable() => Close();
    }
}
