using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>맞음 연출: 적이나 플레이어가 '진짜로 맞은' 순간 몸을 하얗게 번쩍이고 잠깐 찌그러뜨린다.
    /// 게임 규칙은 바꾸지 않고 알림만 듣는다(관찰자). 적 = EnemyHealth.AnyDamageReported 중 직접 피해·껍질 피해만
    /// (상태 효과 틱에는 하지 않는다 — 틱마다 번쩍이면 몸의 상태 색이 가려진다). 플레이어 = PlayerHealth.HitAccepted(무적이면 오지 않는다).
    /// 씬·프리팹에 붙이지 않는다: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad), 데이터는 Resources 폴더에서 읽는다(HitFxData).
    /// 다시 하기·타이틀로처럼 씬을 다시 불러도 그대로 하나이고, 씬마다 새로 생긴 플레이어를 다시 찾아 듣는다. 수치는 HitFxData에 있다.</summary>
    public sealed class HitFeedback : MonoBehaviour
    {
        const string ObjectName = "HitFeedback (맞음 연출 · 자동 생성)";

        static HitFeedback _instance;   // 하나만 있게 기억해 둔다

        HitFxData _fx;
        PlayerHealth _player;           // 지금 씬의 플레이어(없는 씬도 있다 — 타이틀·적 시험 씬)
        PlayerPartyController _party;

        // 도메인 리로드를 끈 설정에서는 정적 값이 지난 플레이에서 남는다 → 플레이를 시작할 때 비운다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        // 플레이를 시작할 때 한 번(첫 씬을 부른 뒤) 불린다. 이미 있으면 만들지 않는다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            HitFxData fx = HitFxData.Load();
            if (fx == null)
            {
                Debug.LogWarning("HitFeedback: Resources 폴더에 HitFxData가 없어 맞음 연출을 끈다. 메뉴 AniWay → 맞음 연출 입히기를 누른다");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);   // 씬을 바꿔도 지워지지 않는다
            _instance = go.AddComponent<HitFeedback>();
            _instance._fx = fx;
            _instance.WatchPlayer();   // 첫 씬은 이미 불린 뒤라 여기서 한 번 찾는다
        }

        void OnEnable()
        {
            EnemyHealth.AnyDamageReported += OnEnemyHit;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            EnemyHealth.AnyDamageReported -= OnEnemyHit;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StopWatchingPlayer();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => WatchPlayer();

        // 새 씬의 플레이어를 찾아 듣는다. 앞 씬의 플레이어는 듣기를 멈춘다
        void WatchPlayer()
        {
            StopWatchingPlayer();
            _player = FindAnyObjectByType<PlayerHealth>();
            if (_player == null) return;
            _party = _player.GetComponent<PlayerPartyController>();
            _player.HitAccepted += OnPlayerHit;
            if (_party != null) _party.Swapped += OnSwapped;
        }

        void StopWatchingPlayer()
        {
            if (_player != null) _player.HitAccepted -= OnPlayerHit;
            if (_party != null) _party.Swapped -= OnSwapped;
            _player = null;
            _party = null;
        }

        void OnEnemyHit(EnemyDamageReport report)
        {
            if (_fx == null || report.Type == EnemyDamageReport.Kind.Status) return;
            // 깎인 양이 0인 직접 피해 = 개발자 모드에서 HP를 올린 경우. 껍질은 0이어도 '막았다'를 보이려고 번쩍인다
            if (report.Type == EnemyDamageReport.Kind.Direct && report.Amount <= 0) return;
            Punch(EnemyBody(report.Enemy), report.Enemy.transform);
        }

        void OnPlayerHit()
        {
            if (_fx != null && _party != null) Punch(_party.BodyRenderer, _party.transform);
        }

        // 교대는 몸 크기를 동물에 맞게 새로 정한다 → 맞음 찌그러뜨림이 도는 중이었다면 '원래 크기'를 다시 잰다
        void OnSwapped(int previous, int index, bool automatic)
        {
            SpriteRenderer body = _party.BodyRenderer;
            SquashPunch squash = body != null ? body.GetComponent<SquashPunch>() : null;
            if (squash != null) squash.Rebase();
        }

        // 몸 그림을 번쩍이고, 그림이 자식이면 찌그러뜨린다(루트면 충돌 크기까지 바뀌므로 번쩍임만)
        void Punch(SpriteRenderer body, Transform root)
        {
            if (body == null) return;
            SpriteFlash flash = SpriteFlash.On(body, _fx.FlashMaterial);
            if (flash != null) flash.Flash(_fx.FlashColor, _fx.FlashSeconds);
            if (body.transform != root) SquashPunch.On(body.transform).Play(_fx.Squash, _fx.SquashSeconds);
        }

        static SpriteRenderer EnemyBody(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent(out EnemyBrain brain)) return brain.BodySprite;
            if (enemy.TryGetComponent(out BossBrain boss)) return boss.BodySprite;
            return null;
        }
    }
}
