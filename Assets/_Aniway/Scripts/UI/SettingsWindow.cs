using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창(소리·화면·조작키 탭). 타이틀에서 열고, 나중에 일시정지 화면에서도 같은 창(프리팹)을 연다.
    /// 열 때 지금 값을 기억 → 바꾸면 바로 반영(소리·화면) → 취소(ESC도 같다)는 연 직전 값으로 되돌림, 확인은 저장(PlayerPrefs) → 초기화는 기본값.
    /// 음량은 −/+를 누를 때마다 MenuData.VolumeStep만큼, 해상도는 세 버튼 중 하나를 누른다. 플레이 시간 표시를 켜고 끌 수 있다.</summary>
    public class SettingsWindow : MonoBehaviour
    {
        [SerializeField] MenuData _data;
        [SerializeField] SettingsTabs _tabs;

        [Header("소리")]
        [SerializeField] VolumeStepper _master;
        [SerializeField] VolumeStepper _sfx;
        [SerializeField] VolumeStepper _bgm;

        [Header("화면")]
        [Tooltip("MenuData.Resolutions와 같은 순서")]
        [SerializeField] Button[] _resolutionButtons;
        [Tooltip("지금 고른 해상도 버튼의 글자색")]
        [SerializeField] Color _chosenText = new Color(1f, 0.84f, 0.3f);
        [SerializeField] Color _otherText = new Color(0.78f, 0.75f, 0.7f);
        [Tooltip("고르지 않은 해상도 버튼 그림에 곱하는 색(살짝 어둡게)")]
        [SerializeField] Color _otherTint = new Color(0.6f, 0.6f, 0.6f);
        [SerializeField] OnOffButton _fullscreen;
        [SerializeField] OnOffButton _playTime;

        [Header("아래 버튼")]
        [SerializeField] Button _resetButton;
        [SerializeField] Button _cancelButton;
        [SerializeField] Button _confirmButton;
        [Tooltip("누르면 취소와 같다(ESC)")]
        [SerializeField] InputActionReference _backAction;

        SettingsSession _session;
        SettingsKeyList _keys;

        // 창은 꺼진 채로 시작하므로 처음 열 때(켜질 때) 한 번 연결한다
        void Awake()
        {
            _keys = GetComponentInChildren<SettingsKeyList>(true);
            _master.Minus.onClick.AddListener(() => Edit(s => { s.Master = Step(s.Master, -1); return s; }));
            _master.Plus.onClick.AddListener(() => Edit(s => { s.Master = Step(s.Master, +1); return s; }));
            _sfx.Minus.onClick.AddListener(() => Edit(s => { s.Sfx = Step(s.Sfx, -1); return s; }));
            _sfx.Plus.onClick.AddListener(() => Edit(s => { s.Sfx = Step(s.Sfx, +1); return s; }));
            _bgm.Minus.onClick.AddListener(() => Edit(s => { s.Bgm = Step(s.Bgm, -1); return s; }));
            _bgm.Plus.onClick.AddListener(() => Edit(s => { s.Bgm = Step(s.Bgm, +1); return s; }));
            for (int i = 0; i < _resolutionButtons.Length; i++)
            {
                int index = i;   // 람다가 바뀌는 i 대신 이 칸의 번호를 기억하게
                _resolutionButtons[i].onClick.AddListener(() => Edit(s => { s.Resolution = index; return s; }));
                Vector2Int size = _data.Resolutions[GameSettings.ClampResolution(i, _data)];
                _resolutionButtons[i].GetComponentInChildren<TMP_Text>().text = $"{size.x}×{size.y}";
            }
            _fullscreen.Button.onClick.AddListener(() => Edit(s => { s.Fullscreen = !s.Fullscreen; return s; }));
            _playTime.Button.onClick.AddListener(() => Edit(s => { s.ShowPlayTime = !s.ShowPlayTime; return s; }));
            _resetButton.onClick.AddListener(ResetValues);
            _cancelButton.onClick.AddListener(Cancel);
            _confirmButton.onClick.AddListener(Confirm);
        }

        void OnEnable()
        {
            if (_backAction != null && _backAction.action != null) _backAction.action.Enable();
        }

        void OnDisable()
        {
            if (_backAction != null && _backAction.action != null) _backAction.action.Disable();
        }

        void Update()
        {
            if (_session == null || _backAction == null || _backAction.action == null || !_backAction.action.WasPressedThisFrame()) return;
            if (_keys == null || !_keys.CancelCapture()) Cancel();
        }

        public void Open()
        {
            _session = new SettingsSession(GameSettings.Load(_data), SettingsValues.Defaults(_data));
            gameObject.SetActive(true);
            _keys?.BeginEdit();
            _tabs.Show(0);
            ShowValues();
        }

        // 값 하나를 바꾸고 바로 반영한다
        void Edit(Func<SettingsValues, SettingsValues> change)
        {
            if (_session == null) return;
            SettingsValues values = change(_session.Editing);
            values.Resolution = GameSettings.ClampResolution(values.Resolution, _data);
            _session.Editing = values;
            GameSettings.Apply(values, _data);
            ShowValues();
        }

        // 한 칸(예: 10%) 올리거나 내리고 0~100% 안에 둔다.
        // 칸 수로 반올림해서, 0.1을 여러 번 더할 때 생기는 아주 작은 오차(0.70000005 같은)가 쌓이지 않게 한다
        float Step(float volume, int direction)
        {
            float step = _data.VolumeStep;
            return Mathf.Clamp01(Mathf.Round(volume / step + direction) * step);
        }

        void ResetValues()
        {
            _session.ResetToDefaults();
            _keys?.ResetToDefaults();
            GameSettings.Apply(_session.Editing, _data);
            ShowValues();
        }

        void Cancel()
        {
            GameSettings.Apply(_session.Opened, _data);
            Close();
        }

        void Confirm()
        {
            _keys?.CommitEdits();
            GameSettings.Save(_session.Editing);
            Close();
        }

        void Close()
        {
            _keys?.EndEdit();
            _session = null;
            gameObject.SetActive(false);
        }

        void ShowValues()
        {
            SettingsValues v = _session.Editing;
            _master.Show(v.Master);
            _sfx.Show(v.Sfx);
            _bgm.Show(v.Bgm);
            for (int i = 0; i < _resolutionButtons.Length; i++) ShowResolution(_resolutionButtons[i], i == v.Resolution);
            _fullscreen.Show(v.Fullscreen);
            _playTime.Show(v.ShowPlayTime);
        }

        // 지금 해상도 버튼은 원래 그림 + 금색 글자, 나머지는 그림을 살짝 어둡게 + 흐린 글자(그림이 없는 임시 상자는 글자색만)
        void ShowResolution(Button button, bool chosen)
        {
            if (button.targetGraphic is Image face && face.sprite != null) face.color = chosen ? Color.white : _otherTint;
            button.GetComponentInChildren<TMP_Text>().color = chosen ? _chosenText : _otherText;
        }
    }
}
