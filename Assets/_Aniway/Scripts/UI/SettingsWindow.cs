using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창. 타이틀에서 열고, 나중에 일시정지 화면에서도 같은 창(프리팹)을 연다.
    /// 열 때 지금 값을 기억 → 바꾸면 바로 반영(소리·화면) → 취소는 연 직전 값으로 되돌림, 확인은 저장(PlayerPrefs) → 초기화는 기본값.
    /// 플레이 시간 표시를 켜고 끌 수 있다.</summary>
    public class SettingsWindow : MonoBehaviour
    {
        [SerializeField] MenuData _data;
        [SerializeField] Slider _master;
        [SerializeField] Slider _sfx;
        [SerializeField] Slider _bgm;
        [SerializeField] Button _previousResolution;
        [SerializeField] Button _nextResolution;
        [SerializeField] TMP_Text _resolutionLabel;
        [SerializeField] Button _fullscreenButton;
        [SerializeField] TMP_Text _fullscreenLabel;
        [SerializeField] string _fullscreenOnText = "켜짐";
        [SerializeField] string _fullscreenOffText = "꺼짐";
        [SerializeField] Button _playTimeButton;
        [SerializeField] TMP_Text _playTimeLabel;
        [SerializeField] Button _resetButton;
        [SerializeField] Button _cancelButton;
        [SerializeField] Button _confirmButton;

        SettingsSession _session;

        // 창은 꺼진 채로 시작하므로 처음 열 때(켜질 때) 한 번 연결한다
        void Awake()
        {
            _master.onValueChanged.AddListener(v => Edit(s => { s.Master = v; return s; }));
            _sfx.onValueChanged.AddListener(v => Edit(s => { s.Sfx = v; return s; }));
            _bgm.onValueChanged.AddListener(v => Edit(s => { s.Bgm = v; return s; }));
            _previousResolution.onClick.AddListener(() => Edit(s => { s.Resolution--; return s; }));
            _nextResolution.onClick.AddListener(() => Edit(s => { s.Resolution++; return s; }));
            _fullscreenButton.onClick.AddListener(() => Edit(s => { s.Fullscreen = !s.Fullscreen; return s; }));
            if (_playTimeButton != null)
                _playTimeButton.onClick.AddListener(() => Edit(s => { s.ShowPlayTime = !s.ShowPlayTime; return s; }));
            _resetButton.onClick.AddListener(ResetValues);
            _cancelButton.onClick.AddListener(Cancel);
            _confirmButton.onClick.AddListener(Confirm);
        }

        public void Open()
        {
            _session = new SettingsSession(GameSettings.Load(_data), SettingsValues.Defaults(_data));
            gameObject.SetActive(true);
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

        void ResetValues()
        {
            _session.ResetToDefaults();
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
            GameSettings.Save(_session.Editing);
            Close();
        }

        void Close()
        {
            _session = null;
            gameObject.SetActive(false);
        }

        // 막대를 코드로 옮길 때는 알림을 끈다(알림이 다시 Edit를 부르지 않게)
        void ShowValues()
        {
            SettingsValues v = _session.Editing;
            _master.SetValueWithoutNotify(v.Master);
            _sfx.SetValueWithoutNotify(v.Sfx);
            _bgm.SetValueWithoutNotify(v.Bgm);
            Vector2Int size = _data.Resolutions[v.Resolution];
            _resolutionLabel.text = $"{size.x} × {size.y}";
            _previousResolution.interactable = v.Resolution > 0;
            _nextResolution.interactable = v.Resolution < _data.Resolutions.Length - 1;
            _fullscreenLabel.text = v.Fullscreen ? _fullscreenOnText : _fullscreenOffText;
            if (_playTimeLabel != null) _playTimeLabel.text = v.ShowPlayTime ? _fullscreenOnText : _fullscreenOffText;
        }
    }
}
