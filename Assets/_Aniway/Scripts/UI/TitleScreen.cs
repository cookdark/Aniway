using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 화면(SFR-033): 게임 시작 · 설정 · 업적 · 종료.
    /// 타이틀에 들어오면 지난 판의 선택(RunSetup)을 지운다.</summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] Button _startButton;
        [SerializeField] Button _settingsButton;
        [SerializeField] Button _quitButton;
        [SerializeField] Button _achievementsButton;
        [SerializeField] GameObject _selectScreen;
        [SerializeField] SettingsWindow _settingsWindow;

        void Awake()
        {
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(Quit);
            if (_achievementsButton != null) _achievementsButton.onClick.AddListener(AchievementUi.Open);
        }

        void OnEnable() => RunSetup.Clear();

        // 앱을 켜고 처음 한 번: 타이틀이 보이기 전에 오프닝(끝나면 옅어지며 타이틀이 드러난다). 다시 하기·타이틀로 돌아올 땐 안 나온다
        void Start() => CutscenePlayer.PlayOpeningOnce(null);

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
