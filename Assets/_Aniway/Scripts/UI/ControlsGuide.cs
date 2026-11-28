using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>처음 하는 사람을 위한 조작 안내 한 장. 스테이지가 처음 열릴 때 한 번만 띄우고, 그동안 게임을 멈춘다.
    /// Space나 클릭으로 닫고, 닫으면 이 PC에 '봤음'을 저장해서(PlayerPrefs) 다음 판부터는 뜨지 않는다.
    /// 씬·프리팹을 고치지 않으려고, 씬이 열릴 때마다 스스로 확인해서 실행 중에 만든다(HudScreenBands와 같은 방식).</summary>
    public sealed class ControlsGuide : MonoBehaviour
    {
        const string SeenKey = "AniWay.ControlsGuideSeen";
        const int SortingOrder = 700;   // 일시정지 창(600) 위, 장면 전환 막(1000) 아래 — 밝아지면서 보인다
        static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.08f, 0.055f, 0.04f, 0.95f);   // 조작키 입력 대기 판과 같은 색
        static readonly Color FrameColor = new Color(0.84f, 0.66f, 0.36f);

        PlayerInputReader _input;
        float _previousTimeScale = 1f;
        bool _pressed;   // 안내가 떠 있는 동안 Space·클릭을 눌렀나

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;   // 플레이를 여러 번 눌러도 한 번만 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // 스테이지 씬(플레이어 입력과 진행 HUD가 있는 씬)이고 아직 안 봤으면 띄운다
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (PlayerPrefs.GetInt(SeenKey, 0) == 1 || FindAnyObjectByType<ControlsGuide>() != null) return;
            var input = FindAnyObjectByType<PlayerInputReader>();
            if (input == null || FindAnyObjectByType<StageHudProgress>() == null) return;
            new GameObject("Controls Guide").AddComponent<ControlsGuide>().Open(input);
        }

        void Open(PlayerInputReader input)
        {
            _input = input;
            Build(Body());
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            _input.SetGameplayBlocked(this, true);
        }

        // 누를 때가 아니라 뗄 때 닫는다. 누른 순간 닫으면 같은 입력이 공격·정화로 이어질 수 있어서
        void Update()
        {
            if (SceneFader.IsBusy) return;   // 화면이 밝아지는 동안에는 닫지 않는다(보기 전에 닫히지 않게)
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if ((keyboard != null && keyboard.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                _pressed = true;
            else if (_pressed && ((keyboard != null && keyboard.spaceKey.wasReleasedThisFrame) || (mouse != null && mouse.leftButton.wasReleasedThisFrame)))
                Close();
        }

        void Close()
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            Destroy(gameObject);   // 시간과 입력은 OnDestroy에서 되돌린다
        }

        void OnDestroy()
        {
            if (_input != null) _input.SetGameplayBlocked(this, false);
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
        }

        // 키 이름은 지금 설정된 키로 쓴다(조작키를 바꿨으면 바뀐 키가 나온다)
        string Body()
        {
            return "<align=center><size=54><b>조작 안내</b></size></align>\n\n" +
                Line("정화", $"{Key("Player/Purify")} 길게 누르기 — 약해진 적 가까이에서") +
                Line("대시", $"{Key("Player/Dash")} — 잠깐 무적") +
                Line("교대", $"{Key("Player/Swap1")} · {Key("Player/Swap2")} · {Key("Player/Swap3")}") +
                Line("스킬", $"{Key("Player/Skill")} · {Key("Player/CycleSkill")}로 바꾸기") +
                Line("음식", Key("Player/EatFood")) +
                "\n<align=center><size=28><color=#B8A890>Space 또는 클릭으로 닫기</color></size></align>";
        }

        static string Line(string name, string keys) => $"<color=#FFD27A>{name}</color><pos=24%>{keys}\n";

        string Key(string action)
        {
            string name = _input.KeyName(action);
            if (string.IsNullOrEmpty(name)) name = "미지정";
            else if (name == "LMB") name = "좌클릭";
            else if (name == "RMB") name = "우클릭";
            return $"<b><color=#FFFFFF>{name}</color></b>";
        }

        // 화면 전체를 어둡게 덮는 판 + 가운데 안내 판 + 글자. 뒤 HUD 버튼이 눌리지 않게 덮개가 클릭을 받는다
        void Build(string body)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform dim = Box("Dim", transform, DimColor);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;

            RectTransform panel = Box("Panel", dim, PanelColor);
            panel.sizeDelta = new Vector2(980f, 560f);
            var frame = panel.gameObject.AddComponent<Outline>();
            frame.effectColor = FrameColor;
            frame.effectDistance = new Vector2(3f, -3f);

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)label.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(80f, 44f);
            rect.offsetMax = new Vector2(-80f, -44f);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = body;
            text.fontSize = 34f;
            text.lineSpacing = 18f;
            text.color = new Color(1f, 0.92f, 0.76f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
        }

        static RectTransform Box(string name, Transform parent, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)box.transform;
            rect.SetParent(parent, false);
            box.GetComponent<Image>().color = color;
            return rect;
        }
    }
}
