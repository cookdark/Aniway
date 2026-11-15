using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>화면 끝 UI 띠의 높이를 월드 거리(m)로 잰다 → 카메라가 그만큼 벽 너머로 더 가서, 벽에 붙은 플레이어가 UI 밑에 가려지지 않는다(StageLabFlow가 읽는다).
    /// 아래 = 파티 칸·스킬 칸(큰 원·대시·습성) 중 가장 높은 윗변, 위 = 위쪽 판(여정·방 순서·웨이브 띠·보스 체력바) 중 가장 아래로 내려오는 아랫변 — 모든 방이 같다.
    /// 다음 스킬 원·기둥 칸은 넣지 않는다(반투명으로 처리). 꺼져 있는 판(웨이브 띠·보스 체력바)도 크기는 잰다.
    /// 실제 UI 크기를 화면 픽셀로 재서 바꾸므로(픽셀 ÷ 화면 높이 × 카메라 높이) 1280×720·1600×900·1920×1080 어디서나 같은 거리다.
    /// 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad) 씬마다 HUD를 찾는다. HUD가 없는 씬이면 0.</summary>
    public sealed class HudScreenBands : MonoBehaviour
    {
        const string ObjectName = "HudScreenBands (화면 끝 UI 띠 · 자동 생성)";

        static HudScreenBands _instance;
        static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>아래 UI 띠 높이(m). 모든 방.</summary>
        public static float Bottom { get; private set; }
        /// <summary>위 UI 띠 높이(m). 모든 방.</summary>
        public static float Top { get; private set; }

        RectTransform[] _bottom = new RectTransform[0];   // 아래 띠를 이루는 칸들(씬마다 한 번 모은다)
        RectTransform[] _top = new RectTransform[0];      // 위 띠를 이루는 판들

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            Bottom = Top = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<HudScreenBands>();
            _instance.FindHud();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindHud();

        void FindHud()
        {
            var party = FindAnyObjectByType<StageHudParty>();
            var combat = FindAnyObjectByType<StageHudCombat>();
            var progress = FindAnyObjectByType<StageHudProgress>();
            _bottom = party != null ? Concat(party.PartyRects, party.SkillRects, party.HabitRects) : new RectTransform[0];
            var top = new System.Collections.Generic.List<RectTransform>();
            if (combat != null)
            {
                GameObject[] panels = combat.TopPanels;   // 보스 체력바 · 기둥 칸 · 웨이브 띠 — 기둥 칸은 빼고 반투명으로
                if (panels[0] != null) top.Add((RectTransform)panels[0].transform);
                if (panels[2] != null) top.Add((RectTransform)panels[2].transform);
            }
            if (progress != null) top.AddRange(progress.CornerPanels);   // 여정 칸 · 방 순서 표시
            _top = top.ToArray();
        }

        static RectTransform[] Concat(params RectTransform[][] groups)
        {
            var all = new System.Collections.Generic.List<RectTransform>();
            foreach (RectTransform[] group in groups) all.AddRange(group);
            return all.ToArray();
        }

        // 카메라(StageLabFlow의 LateUpdate)보다 먼저 잰다
        void Update()
        {
            Bottom = Top = 0f;
            Camera cam = Camera.main;
            if (cam == null || Screen.height <= 0) return;
            float metersPerPixel = 2f * cam.orthographicSize / Screen.height;
            float top = 0f;
            foreach (RectTransform rect in _bottom)
                if (rect != null) top = Mathf.Max(top, ScreenRect(rect).yMax);
            Bottom = top * metersPerPixel;
            float down = 0f;   // 위 판들 중 화면 위에서 가장 아래로 내려온 곳(픽셀)
            foreach (RectTransform rect in _top)
                if (rect != null) down = Mathf.Max(down, Screen.height - ScreenRect(rect).yMin);
            Top = down * metersPerPixel;
        }

        /// <summary>UI 칸 하나가 화면에서 차지하는 사각형(픽셀, 왼쪽 아래가 0). 오버레이 캔버스는 칸의 모서리가 곧 화면 픽셀이다.</summary>
        public static Rect ScreenRect(RectTransform rect)
        {
            rect.GetWorldCorners(Corners);
            Canvas canvas = rect.GetComponentInParent<Canvas>(true);   // 꺼진 판(보스 체력바)도 크기를 잰다
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, Corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
