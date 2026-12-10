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
        private FieldGuideWindow _guide;

        void Awake()
        {
            _startButton.onClick.AddListener(StartGame);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(Quit);
            if (_achievementsButton != null) _achievementsButton.onClick.AddListener(AchievementUi.Open);
            _guide = FieldGuideWindow.Install((RectTransform)transform, Vector2.one, new Vector2(-51f, -48f), 54f);
        }

        void OnEnable() => RunSetup.Clear();
        void OnDisable() => _guide?.Close();

        void StartGame()
        {
            if (SceneFader.IsBusy) return;
            SceneFader.Switch(() =>
            {
                _selectScreen.SetActive(true);
                gameObject.SetActive(false);
                // 영상이 옅어질 때 바로 동물 선택 화면이 보이도록 먼저 화면을 바꿉니다.
                CutscenePlayer.PlayOpeningOnce(null);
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
