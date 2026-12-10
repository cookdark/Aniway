using UnityEngine;

namespace AniWay
{
    /// <summary>오염 가스통: 첫 개는 플레이어 자리에, 나머지는 그 둘레에 던진다. 떨어진 자리에 가스 장판이 남는다.
    /// 던지는 값(피해·비행·착탄 반경)은 잡몹 포물선과 같은 LobAttackData에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 가스통", fileName = "Pattern_GasCan")]
    public class BossGasPattern : BossPatternData
    {
        [Header("가스통")]
        public LobAttackData Can;
        [Min(1)] public int Count = 2;

        internal override float HitDelay => Can != null ? Can.FlightTime : 0f;   // 떨어질 자리 원이 던지기 예고부터 착탄까지 한 번에 찬다
        [Tooltip("둘째 개부터 첫 자리에서 이만큼(m) 안에 떨어진다")]
        public float Scatter = 3f;
        [Tooltip("벽에서 이만큼(m) 떨어진 자리만 고른다")]
        public float WallClearance = 0.3f;
        [Tooltip("맞는 자리를 찾을 때까지 다시 뽑는 횟수. 못 찾으면 첫 자리에 떨어진다")]
        public int ScatterAttempts = 12;

        [Header("장판")]
        public GasZone ZonePrefab;
        public float ZoneRadius = 2f;
        public float ZoneSeconds = 4f;
        [Tooltip("플레이어가 중독을 받을 수 있을 때 쌓는 중첩과 간격(초)")]
        public int PoisonStacks = 1;
        public float PoisonInterval = 0.5f;
        [Tooltip("중독을 못 받을 때의 대체 피해와 간격(초). 피해는 정수라 1초마다 1이다")]
        public int FallbackDamage = 1;
        public float FallbackInterval = 1f;

        public override bool CanUse(BossBrain boss) => Can != null && Can.Prefab != null && ZonePrefab != null;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            cast.Spots.Add(cast.Aim);
            for (int i = 1; i < Count; i++) cast.Spots.Add(ScatterSpot(boss, cast.Aim));
            for (int i = 0; i < cast.Spots.Count && i < boss.Telegraphs.Length; i++)
                boss.Telegraphs[i].ShowCircle(cast.Spots[i], Can.LandRadius, followBody: false);
            return cast;
        }

        // 원 안의 무작위 자리. 벽 안이거나 벽 너머면 다시 뽑는다
        Vector2 ScatterSpot(BossBrain boss, Vector2 center)
        {
            for (int i = 0; i < ScatterAttempts; i++)
            {
                float angle = (float)boss.Rng.NextDouble() * 360f;
                float length = Mathf.Sqrt((float)boss.Rng.NextDouble()) * Scatter;   // 제곱근: 원 안에 고르게 흩어지게
                Vector2 spot = center + MathUtil.Rotate(Vector2.right, angle) * length;
                if (Physics2D.OverlapCircle(spot, WallClearance, boss.WallLayers) != null) continue;
                if (Physics2D.Linecast(center, spot, boss.WallLayers).collider != null) continue;
                return spot;
            }
            return center;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            var prefab = Can.Prefab.GetComponent<LobProjectile>();
            foreach (Vector2 land in cast.Spots)
            {
                var lob = Instantiate(prefab, land, Quaternion.identity);
                lob.Landed += at => SpawnZone(boss, at);
                lob.Launch(Can, 1f, boss.TargetLayers, boss.Position, land,
                    fillElapsed: boss.TelegraphElapsed, warningElement: boss.Data.Element, bossPreview: true);
                boss.Hazards.Add(lob.gameObject);
            }
        }

        void SpawnZone(BossBrain boss, Vector2 at)
        {
            var zone = Instantiate(ZonePrefab, at, Quaternion.identity);
            zone.Play(this, boss.TargetLayers, boss.gameObject);
            boss.Hazards.Add(zone.gameObject);
        }
    }
}
