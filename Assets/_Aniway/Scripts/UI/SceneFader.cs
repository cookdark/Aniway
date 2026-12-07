using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>모든 화면 전환을 같은 방식으로: 어두워짐 → (화면 바꾸기 또는 씬 불러오기) → 밝아짐.
    /// 씬이 바뀌어도 남는 오브젝트(DontDestroyOnLoad)에 하나만 둔다. 타이틀 씬을 다시 열면 새로 생긴 것은 스스로 지운다.
    /// 처음 켜질 때 저장된 설정(음량·해상도)을 적용한다. 시간은 일시정지와 상관없이 흐르는 시간(unscaled)을 쓴다.</summary>
    public class SceneFader : MonoBehaviour
    {
        [SerializeField] MenuData _data;
        [Tooltip("화면 전체를 덮는 검은 판. 투명도로 어두워짐을 만들고, 전환 중에는 클릭을 막는다")]
        [SerializeField] CanvasGroup _curtain;

        static SceneFader _instance;

        /// <summary>전환 중이면 true. 이때 들어온 버튼·키 입력은 무시한다.</summary>
        public static bool IsBusy => _instance != null && _instance._busy;

        bool _busy;
        Coroutine _displayCheck;
        Vector2Int _requestedSize;
        FullScreenMode _requestedMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            SetCurtain(0f, false);
        }

        // 믹서 값은 Awake에서 넣으면 무시될 때가 있어 Start에서 넣는다
        void Start()
        {
            if (_instance == this) GameSettings.Apply(GameSettings.Load(_data), _data);
        }

        internal static void ApplyDisplay(Vector2Int size, FullScreenMode mode)
        {
            if (_instance == null)
            {
                if (!DisplayMatches(size, mode)) Screen.SetResolution(size.x, size.y, mode);
                return;
            }
            _instance.RequestDisplay(size, mode);
        }

        private void RequestDisplay(Vector2Int size, FullScreenMode mode)
        {
            if (_displayCheck != null)
            {
                if (size == _requestedSize && mode == _requestedMode) return;
                StopCoroutine(_displayCheck);
            }
            else if (DisplayMatches(size, mode)) return;

            _requestedSize = size;
            _requestedMode = mode;
            Screen.SetResolution(size.x, size.y, mode);
            _displayCheck = StartCoroutine(VerifyDisplay(size, mode));
        }

        private IEnumerator VerifyDisplay(Vector2Int size, FullScreenMode mode)
        {
            // Unity가 프레임 끝에 전환하고 Windows가 창 크기를 다시 맞춘다. 잠시 안정될 시간을 준다.
            var interval = new WaitForSecondsRealtime(0.15f);
            int matchedChecks = 0;
            const int maxChecks = 6;
            for (int check = 1; check <= maxChecks; check++)
            {
                yield return interval;
                if (DisplayMatches(size, mode))
                {
                    if (++matchedChecks == 2) break;
                    continue;
                }
                matchedChecks = 0;
                if (check < maxChecks) Screen.SetResolution(size.x, size.y, mode);
            }
            _displayCheck = null;
        }

        private static bool DisplayMatches(Vector2Int size, FullScreenMode mode) =>
            Screen.width == size.x && Screen.height == size.y && Screen.fullScreenMode == mode;

        /// <summary>같은 씬 안에서 화면을 바꾼다(타이틀 ↔ 동물 선택). 어두울 때 change를 부른다.</summary>
        public static void Switch(Action change)
        {
            if (_instance == null) { change(); return; }   // 페이더 없이 시작한 씬: 바로 바꾼다
            if (!_instance._busy) _instance.StartCoroutine(_instance.Run(change, null));
        }

        /// <summary>씬을 불러온다. 씬 이름은 Build Settings에 들어 있어야 한다.</summary>
        public static void Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[전환] 씬 '{sceneName}'이 Build Settings에 없다");
                return;
            }
            if (_instance == null)
            {
                Time.timeScale = 1f;   // 멈춘 채(일시정지 창 등)로 새 씬이 시작되지 않게
                SceneManager.LoadScene(sceneName);
                return;
            }
            if (!_instance._busy) _instance.StartCoroutine(_instance.Run(null, sceneName));
        }

        IEnumerator Run(Action change, string sceneName)
        {
            _busy = true;
            float started = Time.realtimeSinceStartup;
            SetCurtain(0f, true);
            yield return Fade(0f, 1f);
            if (change != null) change();
            if (sceneName != null)
            {
                Time.timeScale = 1f;   // 어두워지는 동안은 멈춘 채로 두고(일시정지에서 떠날 때), 새 씬을 부르기 직전에 시간을 되돌린다
                yield return LoadScene(sceneName);
            }
            yield return Fade(1f, 0f);
            SetCurtain(0f, false);
            _busy = false;
            if (sceneName != null) Report(sceneName, Time.realtimeSinceStartup - started);
        }

        IEnumerator LoadScene(string sceneName)
        {
            float started = Time.realtimeSinceStartup;
            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
            while (!loading.isDone) yield return null;
            Debug.Log($"[전환] {sceneName} 불러오기 {Time.realtimeSinceStartup - started:0.00}초");
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < _data.FadeSeconds; t += Time.unscaledDeltaTime)
            {
                _curtain.alpha = Mathf.Lerp(from, to, t / _data.FadeSeconds);
                yield return null;
            }
            _curtain.alpha = to;
        }

        void SetCurtain(float alpha, bool blocking)
        {
            _curtain.alpha = alpha;
            _curtain.blocksRaycasts = blocking;
        }

        // 씬 넘기기 전체(어두워짐 + 불러오기 + 밝아짐)가 1초 안인지 남긴다(PER-004)
        static void Report(string sceneName, float seconds)
        {
            string message = $"[전환] {sceneName} 전체 {seconds:0.00}초 (기준 1초)";
            if (seconds <= 1f) Debug.Log(message);
            else Debug.LogWarning(message);
        }
    }
}
