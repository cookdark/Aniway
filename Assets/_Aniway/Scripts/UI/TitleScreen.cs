using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 화면(SFR-033): 게임 시작 · 설정 · 종료.
    /// 업적 버튼은 SFR-041(선택)을 만들 때 더한다(명세: 업적을 구현한 경우에만 버튼을 둔다).
    /// 타이틀에 들어오면 지난 판의 선택(RunSetup)을 지운다.</summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] Button _startButton;
        [SerializeField] Button _settingsButton;
        [SerializeField] Button _quitButton;
        [SerializeField] GameObject _selectScreen;
        [SerializeField] SettingsWindow _settingsWindow;

        void Awake()
        {
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(Quit);
        }

        void OnEnable() => RunSetup.Clear();

        void StartGame()
        {
            if (SceneFader.IsBusy) return;
            SceneFader.Switch(() =>
            {
                _selectScreen.SetActive(true);
                gameObject.SetActive(false);
            });
        }

        void OpenSettings()
        {
            if (!SceneFader.IsBusy) _settingsWindow.Open();
        }

        // 빌드에서는 게임을 끄고, 에디터에서는 플레이를 멈춘다
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
