using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace AniWay
{
    /// <summary>컷씬 재생기: 오프닝·엔딩(나중에 스테이지 사이 컷씬도)을 같은 방법으로 튼다. 처음 부를 때 스스로 생겨 씬이 바뀌어도 남는다(씬·프리팹은 그대로).
    /// 흐름: 미리 읽기(검정) → 재생(소리는 배경음 그룹 × 영상 음량) → 멈출 시각(StopAt)에 영상을 멈춰 그 장면을 남김(그 뒤 검은 부분은 안 튼다)
    /// → 제목이 있으면 멈추기 TitleLead초 전부터 제목·한 줄(아래쪽 어두운 띠와 함께), 멈춘 장면에 TitleHold초 → 옅어지며 닫고 onDone.
    /// 건너뛰기: 시작하고 SkipDelay초 뒤에 '새로 누른' Space·Enter·클릭만 받는다 → 게임 시작 클릭이나 마지막 방에서 누르던 키로 바로 넘어가지 않는다.
    /// 재생 중(IsPlaying)에는 배경 음악이 멈추고(MusicPlayer) 업적 알림이 미뤄지며(AchievementUi), 키보드가 밑 화면 버튼을 누르지 않게 UI 키 이동을 끈다.
    /// 시간(timeScale)과 상관없이 돈다 — 엔딩은 시간이 멈춘 채 튼다(플레이 시간이 안 늘어난다).</summary>
    public sealed class CutscenePlayer : MonoBehaviour
    {
        enum Phase { Preparing, Playing, Holding, Closing }
        const float SoundFadeSeconds = 0.3f;   // 멈추기 직전 이만큼 소리를 줄여 뚝 끊기지 않게
        const float TitleFadeSeconds = 0.5f;   // 제목이 나타나는 데 걸리는 시간

        static CutscenePlayer _instance;
        static bool _openingShown;   // 앱을 켜고 오프닝을 이미 틀었나 — 다시 하기·동물 다시 고르기 땐 안 나온다

        CutsceneData _data;
        VideoPlayer _video;
        AudioSource _voice;
        RenderTexture _texture;
        CutsceneScreen _screen;
        CutsceneData.Entry _entry;   // 지금 트는 컷씬(없으면 null)
        Action _onDone;
        Phase _phase;
        float _startedAt, _phaseAt;
        bool _videoShown;
        EventSystem _events;         // UI 키 이동을 꺼 둔 EventSystem(끝나면 원래 값으로 되돌린다)
        bool _navigation;

        /// <summary>컷씬을 트는 중인가(닫히며 옅어지는 동안 포함).</summary>
        public static bool IsPlaying => _instance != null && _instance._entry != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _openingShown = false;
        }

        /// <summary>오프닝: 앱을 켜고 처음 한 번만 튼다. 이미 틀었으면 바로 onDone.</summary>
        public static void PlayOpeningOnce(Action onDone)
        {
            if (_openingShown)
            {
                onDone?.Invoke();
                return;
            }
            _openingShown = true;
            Play(CutsceneData.Opening, onDone);
        }

        /// <summary>id 컷씬을 튼다. 데이터나 영상이 없으면 경고 뒤 바로 onDone(게임은 멈추지 않는다).</summary>
        public static void Play(string id, Action onDone)
        {
            CutsceneData data = CutsceneData.Load();
            CutsceneData.Entry entry = data != null ? data.Find(id) : null;
            if (entry == null || entry.Clip == null)
            {
                Debug.LogWarning($"[컷씬] '{id}' 영상이 없어 건너뛴다 — 메뉴 AniWay → 컷씬 데이터 만들기");
                onDone?.Invoke();
                return;
            }
            if (_instance == null) _instance = Create(data);
            _instance.Begin(entry, onDone);
        }

        static CutscenePlayer Create(CutsceneData data)
        {
            var go = new GameObject("[컷씬]");
            DontDestroyOnLoad(go);
            var player = go.AddComponent<CutscenePlayer>();
            player._data = data;
            player._voice = go.AddComponent<AudioSource>();
            player._voice.playOnAwake = false;
            SoundData sound = SoundData.Load();
            if (sound != null) player._voice.outputAudioMixerGroup = sound.BgmGroup;   // 설정의 마스터·배경음 음량을 따른다
            player._video = go.AddComponent<VideoPlayer>();
            player._video.playOnAwake = false;
            player._video.isLooping = false;
            player._video.renderMode = VideoRenderMode.RenderTexture;
            player._video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player._video.controlledAudioTrackCount = 1;
            player._video.EnableAudioTrack(0, true);
            player._video.SetTargetAudioSource(0, player._voice);
            player._video.timeUpdateMode = VideoTimeUpdateMode.DSPTime;   // 소리 시계를 따른다 → timeScale 0이어도 돈다
            player._video.prepareCompleted += player.OnPrepared;
            player._video.loopPointReached += player.OnEnded;
            player._video.errorReceived += player.OnError;
            player._screen = CutsceneScreen.Create(go.transform, data.Font);
            return player;
        }

        void Begin(CutsceneData.Entry entry, Action onDone)
        {
            if (_entry != null) Finish();   // 트는 중에 또 부르면 앞의 것을 끝내고 새로 튼다
            _entry = entry;
            _onDone = onDone;
            _startedAt = Time.unscaledTime;
            _phase = Phase.Preparing;
            _videoShown = false;
            _voice.volume = entry.Volume;
            _screen.Open(entry.Title, entry.Line);
            _events = EventSystem.current;
            if (_events != null)
            {
                _navigation = _events.sendNavigationEvents;
                _events.sendNavigationEvents = false;   // 건너뛰는 Enter·Space가 밑 화면 버튼을 누르지 않게
            }
            PrepareTexture((int)entry.Clip.width, (int)entry.Clip.height);
            _video.clip = entry.Clip;
            _video.Prepare();
        }

        // 영상 크기의 그림판(RenderTexture). 크기가 같으면 다시 쓴다
        void PrepareTexture(int width, int height)
        {
            if (_texture != null && _texture.width == width && _texture.height == height) return;
            if (_texture != null) _texture.Release();
            _texture = new RenderTexture(Mathf.Max(16, width), Mathf.Max(16, height), 0);
            _video.targetTexture = _texture;
        }

        void OnPrepared(VideoPlayer source)
        {
            if (_entry == null || _phase != Phase.Preparing) return;
            _phase = Phase.Playing;
            _video.Play();
        }

        // 멈출 시각이 없거나 영상이 그보다 짧으면 영상 끝에서 멈춘 것으로 친다
        void OnEnded(VideoPlayer source)
        {
            if (_entry != null && _phase == Phase.Playing) Hold();
        }

        // 영상을 멈춰 지금 장면을 그림판에 남긴다. 제목이 있으면 그 위에 머물고, 없으면 바로 닫는다(Update가 본다)
        void Hold()
        {
            _video.Pause();
            _phase = Phase.Holding;
            _phaseAt = Time.unscaledTime;
        }

        // 멈출 시각: 칸(StopAt)이 있으면 그 시각, 없으면 영상 끝
        float EndTime => _entry.StopAt > 0f ? Mathf.Min(_entry.StopAt, (float)_entry.Clip.length) : (float)_entry.Clip.length;

        // 영상을 못 읽으면(코덱이 없는 컴퓨터 등) 경고하고 닫는다 → 게임은 그대로 이어진다
        void OnError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[컷씬] 영상을 틀지 못했다: {message}");
            if (_entry != null && _phase != Phase.Closing) Close();
        }

        void Update()
        {
            if (_entry == null) return;
            float now = Time.unscaledTime;
            if (_phase == Phase.Closing)
            {
                float left = 1f - (now - _phaseAt) / Mathf.Max(0.01f, _data.FadeOutSeconds);
                _screen.SetAlpha(left);
                _voice.volume = _entry.Volume * Mathf.Max(0f, left);
                if (left <= 0f) Finish();
                return;
            }
            if (!_videoShown && _phase != Phase.Preparing && _video.frame > 0)   // 첫 장이 그려진 뒤에 보인다(검은 깜빡임 없이)
            {
                _screen.ShowVideo(_texture, (float)_entry.Clip.width / Mathf.Max(1, (int)_entry.Clip.height));
                _videoShown = true;
            }
            if (_phase == Phase.Playing)
            {
                float left = EndTime - (float)_video.time;
                _voice.volume = _entry.Volume * Mathf.Clamp01(left / SoundFadeSeconds);
                if (left <= 0f) Hold();
            }
            bool skippable = now - _startedAt >= _data.SkipDelay;
            _screen.SetHint(skippable);
            if (skippable && SkipPressed())
            {
                Close();
                return;
            }
            _screen.SetTitleAlpha(TitleAlpha());
            bool hasTitle = !string.IsNullOrEmpty(_entry.Title);
            if (_phase == Phase.Holding && (!hasTitle || now - _phaseAt >= _data.TitleHold)) Close();
        }

        // 제목·한 줄(과 어두운 띠): 멈추기 TitleLead초 전부터 0.5초에 걸쳐 나타나고, 멈춘 장면에서는 그대로
        float TitleAlpha()
        {
            if (string.IsNullOrEmpty(_entry.Title) || _phase == Phase.Preparing) return 0f;
            if (_phase == Phase.Holding) return 1f;
            float left = EndTime - (float)_video.time;
            return Mathf.Clamp01((_data.TitleLead - left) / TitleFadeSeconds);
        }

        // 이번 프레임에 '새로 누른' 것만: 시작 전부터 누르고 있던 키·버튼은 누른 순간이 지나서 잡히지 않는다
        internal static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            return (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                       || keyboard.numpadEnterKey.wasPressedThisFrame))
                   || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        void Close()
        {
            _phase = Phase.Closing;
            _phaseAt = Time.unscaledTime;
            _screen.SetHint(false);
        }

        // 닫기: 영상을 멈추고 화면을 끄고, 밑 화면의 키 이동을 되돌린 뒤 onDone
        void Finish()
        {
            _video.Stop();
            _screen.Close();
            if (_events != null) _events.sendNavigationEvents = _navigation;
            _events = null;
            Action done = _onDone;
            _entry = null;
            _onDone = null;
            done?.Invoke();
        }

        void OnDestroy()
        {
            if (_texture != null) _texture.Release();
        }
    }
}
