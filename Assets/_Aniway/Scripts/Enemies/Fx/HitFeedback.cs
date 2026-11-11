using UnityEngine;

namespace AniWay
{
    /// <summary>맞음 연출: 플레이어나 적이 '진짜로 맞은' 순간 몸을 하얗게 번쩍이고 잠깐 찌그러뜨린다.
    /// 게임 규칙은 바꾸지 않고 알림만 듣는다(관찰자). 플레이어 = PlayerHealth.HitAccepted(무적이면 오지 않는다),
    /// 적 = EnemyHealth.AnyDamageReported 중 직접 피해·껍질 피해만. 상태 효과 피해(화상·중독 틱 등)는 번쩍이지 않는다 —
    /// 틱마다 번쩍이면 몸의 상태 색이 가려지고, '내가 때렸다'는 느낌도 흐려지기 때문이다. 수치는 CombatFxData에 있다.</summary>
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class HitFeedback : MonoBehaviour
    {
        [SerializeField] CombatFxData _fx;

        PlayerHealth _health;
        PlayerPartyController _party;

        void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _party = GetComponent<PlayerPartyController>();
        }

        void OnEnable()
        {
            _health.HitAccepted += OnPlayerHit;
            EnemyHealth.AnyDamageReported += OnEnemyHit;
        }

        void OnDisable()
        {
            _health.HitAccepted -= OnPlayerHit;
            EnemyHealth.AnyDamageReported -= OnEnemyHit;
        }

        void OnPlayerHit()
        {
            if (_party != null) Punch(_party.BodyRenderer, transform);
        }

        void OnEnemyHit(EnemyDamageReport report)
        {
            if (report.Type == EnemyDamageReport.Kind.Status) return;
            // 깎인 양이 0인 직접 피해 = 개발자 모드에서 HP를 올린 경우. 껍질은 0이어도 '막았다'를 보이려고 번쩍인다
            if (report.Type == EnemyDamageReport.Kind.Direct && report.Amount <= 0) return;
            Punch(EnemyBody(report.Enemy), report.Enemy.transform);
        }

        static SpriteRenderer EnemyBody(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent(out EnemyBrain brain)) return brain.BodySprite;
            if (enemy.TryGetComponent(out BossBrain boss)) return boss.BodySprite;
            return null;
        }

        // 몸 그림을 번쩍이고, 그림이 자식이면 찌그러뜨린다(루트면 충돌 크기까지 바뀌므로 번쩍임만)
        void Punch(SpriteRenderer body, Transform root)
        {
            if (_fx == null || body == null) return;
            SpriteFlash flash = SpriteFlash.On(body, _fx.FlashMaterial);
            if (flash != null) flash.Flash(_fx.HitFlashColor, _fx.HitFlashSeconds);
            if (body.transform != root) SquashPunch.On(body.transform).Play(_fx.HitSquash, _fx.HitSquashSeconds);
        }
    }
}
