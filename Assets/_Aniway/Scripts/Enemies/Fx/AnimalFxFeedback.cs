using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>동물 이펙트의 시작점: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad), 씬을 부를 때마다 그 씬의 플레이어를 찾아
    /// 동물별 담당(FoxFx·RhinoFx·CobraFx)에게 넘긴다. 씬·프리팹에 붙이지 않는다(HitFeedback과 같은 방식). 데이터는 Resources 폴더의 AnimalFxData.
    /// 다시 하기·타이틀로처럼 씬을 다시 불러도, 도메인 리로드를 끈 설정에서도 하나만 있다.</summary>
    public sealed class AnimalFxFeedback : MonoBehaviour
    {
        const string ObjectName = "AnimalFxFeedback (동물 이펙트 · 자동 생성)";

        static AnimalFxFeedback _instance;   // 하나만 있게 기억해 둔다

        AnimalFxData _fx;
        AnimalFxPart[] _parts = new AnimalFxPart[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            AnimalFxData fx = AnimalFxData.Load();
            if (fx == null)
            {
                Debug.LogWarning("AnimalFxFeedback: Resources 폴더에 AnimalFxData가 없어 동물 이펙트를 끈다. 메뉴 AniWay → 동물 이펙트 프리팹 만들기를 누른다");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AnimalFxFeedback>();
            _instance._fx = fx;
            _instance._parts = new AnimalFxPart[]
            {
                go.AddComponent<BossAttackFx>(),
                go.AddComponent<BossWildlifeFx>(),
                go.AddComponent<FoxFx>(), go.AddComponent<RhinoFx>(), go.AddComponent<CobraFx>(),
                go.AddComponent<RhinoImpactFx>(),
                go.AddComponent<RoadrunnerFx>(), go.AddComponent<TurtleFx>(), go.AddComponent<PlatypusFx>(),
                go.AddComponent<RangedAnimalFx>(), go.AddComponent<SwapFx>(), go.AddComponent<MatchupFx>(),
                go.AddComponent<PlayerStatusFx>(),
            };
            _instance.WatchPlayer();   // 첫 씬은 이미 불린 뒤라 여기서 한 번 찾는다
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            foreach (AnimalFxPart part in _parts) part.Unwatch();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => WatchPlayer();

        // 새 씬의 플레이어를 담당들에게 넘긴다. 플레이어가 없는 씬(타이틀·적 시험 씬)이면 듣기를 멈춘다
        internal static void WatchActivePlayer(PlayerPartyController party) => _instance?.WatchPlayer(party);

        void WatchPlayer() => WatchPlayer(FindAnyObjectByType<PlayerPartyController>());

        void WatchPlayer(PlayerPartyController party)
        {
            foreach (AnimalFxPart part in _parts)
            {
                if (party != null) part.Watch(party.gameObject, _fx);
                else part.Unwatch();
            }
        }
    }
}
