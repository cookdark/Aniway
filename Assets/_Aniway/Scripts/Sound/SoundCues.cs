using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>소리 연결의 시작점: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad), 씬을 부를 때마다 그 씬의 플레이어를 찾아
    /// 담당 둘에게 넘긴다 — 플레이어 쪽(PlayerSoundCues: 공격·스킬·교대·정화·음식·작별)과 세계 쪽(WorldSoundCues: 적·예고·보스·드론·문·스테이지).
    /// 씬·프리팹에 붙이지 않는다(AnimalFxFeedback과 같은 방식). 다시 하기·타이틀로처럼 씬을 다시 불러도 하나만 있다.</summary>
    public sealed class SoundCues : MonoBehaviour
    {
        const string ObjectName = "SoundCues (소리 연결 · 자동 생성)";

        static SoundCues _instance;

        SoundData _data;
        SoundCuePart[] _parts = new SoundCuePart[0];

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
            _instance = go.AddComponent<SoundCues>();
            _instance._data = data;
            _instance._parts = new SoundCuePart[] { go.AddComponent<PlayerSoundCues>(), go.AddComponent<WorldSoundCues>() };
            _instance.WatchScene();   // 첫 씬은 이미 불린 뒤라 여기서 한 번 찾는다
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            foreach (SoundCuePart part in _parts) part.Unwatch();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => WatchScene();

        void WatchScene()
        {
            var party = FindAnyObjectByType<PlayerPartyController>();
            GameObject player = party != null ? party.gameObject : null;
            foreach (SoundCuePart part in _parts) part.Watch(player, _data);
        }
    }
}
