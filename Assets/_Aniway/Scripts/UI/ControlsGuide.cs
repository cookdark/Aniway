using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>새 판의 조작 안내와 늪 시작방의 팁을 표시한다. Space나 클릭으로 닫을 때까지 게임을 멈춘다.</summary>
    public sealed class ControlsGuide : MonoBehaviour
    {
        const int SortingOrder = 700;   // 일시정지 창(600) 위, 장면 전환 막(1000) 아래 — 밝아지면서 보인다
        static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color PanelColor = new Color(0.08f, 0.055f, 0.04f, 0.95f);   // 조작키 입력 대기 판과 같은 색
        static readonly Color FrameColor = new Color(0.84f, 0.66f, 0.36f);
        const string CloseHint = "\n<align=center><size=28><color=#B8A890>Space 또는 클릭으로 닫기</color></size></align>";

        PlayerInputReader _input;
        float _previousTimeScale = 1f;
        bool _pressed;   // 안내가 떠 있는 동안 Space·클릭을 눌렀나

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;   // 플레이를 여러 번 눌러도 한 번만 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // 스테이지 씬(플레이어 입력과 진행 HUD가 있는 씬)이 열리면 띄운다. 이미 떠 있으면 하나 더 만들지 않는다
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<ControlsGuide>() != null) return;
            var input = FindAnyObjectByType<PlayerInputReader>();
            if (input == null || FindAnyObjectByType<StageHudProgress>() == null) return;
            Show(input, swampTip: false);
        }

        internal static bool TryShowSwampTip(PlayerInputReader input)
        {
            if (input == null || input.GameplayBlocked || Time.timeScale <= 0f || SceneFader.IsBusy) return false;
            Show(input, swampTip: true);
            return true;
        }

        static void Show(PlayerInputReader input, bool swampTip)
        {
            var guide = new GameObject(swampTip ? "Stage 2 Tip" : "Controls Guide").AddComponent<ControlsGuide>();
            guide._input = input;
            guide.Build(swampTip ? SwampTipBody() : guide.ControlsBody(), swampTip ? 560f : 640f);
            guide._previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            input.SetGameplayBlocked(guide, true);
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

        void Close() => Destroy(gameObject);   // 시간과 입력은 OnDestroy에서 되돌린다

        void OnDestroy()
        {
            if (_input != null) _input.SetGameplayBlocked(this, false);
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
        }

        // 키 이름은 지금 설정된 키로 쓴다(조작키를 바꿨으면 바뀐 키가 나온다)
        string ControlsBody()
        {
            return Heading("조작 안내") +
                Line("정화", $"{Key("Player/Purify")} 길게 누르기 — 약해진 적 가까이에서") +
                Line("대시", $"{Key("Player/Dash")} — 잠깐 무적") +
                Line("교대", $"{Key("Player/Swap1")} · {Key("Player/Swap2")} · {Key("Player/Swap3")}") +
                Line("스킬", $"{Key("Player/Skill")} · {Key("Player/CycleSkill")}로 바꾸기") +
                Line("음식", Key("Player/EatFood")) +
                Line("도움말", Key(PlayerInputReader.HelpAction)) +
                CloseHint;
        }

        static string SwampTipBody() => Heading("Tip") +
            "<color=#FFD27A>오염 구역 생성</color> — 구역 안에서 공격력과 이동 속도 저하\n" +
            "<color=#FFD27A>엘리트 잡몹 등장</color> — 강화된 체력과 공격 패턴으로 공격\n" + CloseHint;

        static string Heading(string title) => $"<align=center><size=54><b>{title}</b></size></align>\n\n";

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
        void Build(string body, float panelHeight)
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
            panel.sizeDelta = new Vector2(980f, panelHeight);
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
