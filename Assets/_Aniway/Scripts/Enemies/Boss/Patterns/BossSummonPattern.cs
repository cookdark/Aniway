using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>경비 드론: 방의 빈 자리에 부하를 부른다. 드론이 살아 있거나 소환 뒤 재사용 대기가 안 끝났으면 고르지 않는다.
    /// 드론은 일반 EnemyBrain이다(몸 반지름·거리 지도·맞힐 수 있을 때만 쏘기를 그대로 쓴다).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 소환", fileName = "Pattern_Drones")]
    public class BossSummonPattern : BossPatternData
    {
        [Header("소환")]
        public EnemyBrain MinionPrefab;
        [Min(1)] public int Count = 2;
        [Tooltip("소환한 뒤 다시 부를 수 있을 때까지(초)")]
        public float Cooldown = 8f;
        [Tooltip("나올 자리의 고리. 웨이브와 같은 프리팹")]
        public SpawnRing RingPrefab;

        public override bool CanUse(BossBrain boss) =>
            MinionPrefab != null && boss.Hazards.AliveMinions == 0 && Time.time >= boss.Hazards.NextSummonAt && boss.Room.DroneSpots.Length > 0;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            var occupied = new List<Vector2> { boss.Position };
            cast.Spots.AddRange(SpawnSpotPicker.Pick(boss.Room.DroneSpots, cast.Aim, Count, occupied, boss.Settings.SpotRules, boss.Rng));
            if (RingPrefab != null)
                foreach (Vector2 spot in cast.Spots) Instantiate(RingPrefab, spot, Quaternion.identity).Play(Telegraph);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            boss.Hazards.NextSummonAt = Time.time + Cooldown;
            foreach (Vector2 spot in cast.Spots) boss.AddMinion(Instantiate(MinionPrefab, spot, Quaternion.identity));
        }
    }
}
