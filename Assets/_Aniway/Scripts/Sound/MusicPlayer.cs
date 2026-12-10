using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>배경 음악: 게임이 시작되면 스스로 하나 생긴다(DontDestroyOnLoad). 매 프레임 '지금 틀 곡'을 고르고, 바뀌면 두 목소리로 엇갈려(크로스페이드) 바꾼다.
    /// 곡 고르기: 타이틀 씬 → 타이틀 / 스테이지 → 실험실·늪·사막(1·2·3스테이지) / 보스 방에서 싸우는 동안 → 보스 /
    /// 마지막(3스테이지) 보스를 끝낸 뒤 → 엔딩 / 게임 오버 → 줄어들어 멈춤. 믹서의 배경 음악 그룹으로 나가 설정 창 음량을 따른다.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const string ObjectName = "MusicPlayer (배경 음악 · 자동 생성)";
        const string TitleScene = "Title";
        const int LastStage = 3;

        static MusicPlayer _instance;

        SoundData _data;
        AudioSource _current, _previous;   // 지금 커지는 곡 / 줄어드는 곡
        float _fade = 1f, _fadeSeconds = 1f, _previousStart;
        AudioClip _playing;
        bool _started;

        StageLabFlow _flow;
        PlayerPartyController _party;
        BossRoom _room;            // 지금 방의 보스 방(없으면 null)
        bool _bossStarted, _bossDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            SoundData data = SoundData.Load();
            if (data == null) return;   // 경고는 SfxPlayer가 한 번 낸다
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MusicPlayer>();
            _instance._data = data;
            _instance._current = _instance.Voice(go);
            _instance._previous = _instance.Voice(go);
            _instance.FindScene();
        }

        AudioSource Voice(GameObject go)
        {
            AudioSource voice = go.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = true;
            voice.volume = 0f;
            voice.outputAudioMixerGroup = _data.BgmGroup;
            return voice;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindScene();

        void FindScene()
        {
            _flow = FindAnyObjectByType<StageLabFlow>();
            _party = FindAnyObjectByType<PlayerPartyController>();
            WatchRoom(null);
        }

        void Update()
        {
            AudioClip want = ChooseTrack();
            if (!_started || want != _playing)
            {
                bool gameOver = _party != null && _party.IsGameOver;
                StartFade(want, gameOver ? _data.GameOverFadeSeconds : _data.CrossfadeSeconds);
            }
            AdvanceFade(Time.unscaledDeltaTime);   // 일시정지(시간 0) 중에도 바뀐다
        }

        AudioClip ChooseTrack()
        {
            if (CutscenePlayer.IsPlaying) return null;   // 컷씬 중엔 배경 음악을 멈춘다(끝나면 다시 고른다)
            if (_flow == null) return SceneManager.GetActiveScene().name == TitleScene ? _data.MusicTitle : null;
            if (_party != null && _party.IsGameOver) return null;
            StageLabRoom room = _flow.CurrentRoom;
            WatchRoom(room != null ? room.Boss : null);
            if (_room != null)
            {
                bool done = _bossDone || (_bossStarted && _room.Boss == null);   // 개발자 건너뛰기는 알림 없이 보스를 지운다
                if (_bossStarted && !done) return _data.MusicBoss;
                if (done && _flow.StageNumber >= LastStage) return _data.MusicEnding;
            }
            switch (_flow.StageNumber)
            {
                case 1: return _data.MusicLab;
                case 2: return _data.MusicSwamp;
                default: return _data.MusicDesert;
            }
        }

        // 방이 바뀌면 그 방의 보스 시작·끝 알림을 듣는다(보스 방이 아니면 null)
        void WatchRoom(BossRoom room)
        {
            if (room == _room) return;
            if (_room != null)
            {
                _room.OnBossStarted.RemoveListener(OnBossStarted);
                _room.OnBossKilled.RemoveListener(OnBossDone);
                _room.OnBossPurified.RemoveListener(OnBossDone);
            }
            _room = room;
            _bossStarted = room != null && room.Boss != null;
            _bossDone = false;
            if (room == null) return;
            room.OnBossStarted.AddListener(OnBossStarted);
            room.OnBossKilled.AddListener(OnBossDone);
            room.OnBossPurified.AddListener(OnBossDone);
        }

        void OnBossStarted() => _bossStarted = true;
        void OnBossDone() => _bossDone = true;

        // 지금 곡을 '줄어드는 쪽'으로 넘기고, 다른 목소리로 새 곡을 0에서 키운다(new가 null이면 줄어들기만)
        void StartFade(AudioClip next, float seconds)
        {
            _started = true;
            _playing = next;
            (_current, _previous) = (_previous, _current);
            _previousStart = _previous.volume;
            _current.Stop();
            _current.clip = next;
            _current.volume = 0f;
            if (next != null) _current.Play();
            _fadeSeconds = Mathf.Max(0.01f, seconds);
            _fade = 0f;
        }

        void AdvanceFade(float dt)
        {
            if (_fade >= 1f)
            {
                if (_playing != null) _current.volume = _data.MusicVolume;   // 플레이 중에 Inspector에서 음량을 바꿔도 바로 들리게
                return;
            }
            _fade = Mathf.Min(1f, _fade + dt / _fadeSeconds);
            _current.volume = _playing != null ? _data.MusicVolume * _fade : 0f;
            _previous.volume = _previousStart * (1f - _fade);
            if (_fade >= 1f) _previous.Stop();
        }
    }
}
