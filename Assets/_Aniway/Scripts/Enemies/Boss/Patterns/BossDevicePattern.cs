using UnityEngine;

namespace AniWay
{
    /// <summary>탄막 장치: 방에 정한 자리 중 플레이어에게 가까운 곳에 장치를 놓는다. 장치가 돌고 있으면 고르지 않는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 탄막 장치", fileName = "Pattern_Barrage")]
    public class BossDevicePattern : BossPatternData
    {
        [Header("장치")]
        public BarrageDevice DevicePrefab;
        [Tooltip("장치가 도는 시간(초)")]
        public float Duration = 4f;
        [Min(1)] public int Arms = 4;
        [Tooltip("팔이 도는 속도(도/초)")]
        public float AngularSpeed = 50f;
        [Tooltip("팔마다 한 발씩 쏘는 간격(초)")]
        public float Interval = 0.22f;
        public float TelegraphRadius = 0.8f;

        [Header("탄")]
        public EnemyProjectile ShotPrefab;
        public float ShotSpeed = 5f;
        public float ShotRange = 14f;
        public int Damage = 7;

        public override bool CanUse(BossBrain boss) =>
            DevicePrefab != null && ShotPrefab != null && !boss.Hazards.DeviceRunning && boss.Room.DeviceSpots.Length > 0;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            cast.Spots.Add(NearestSpot(boss.Room.DeviceSpots, cast.Aim));
            cast.Dir = (cast.Aim - cast.Spots[0]).normalized;
            boss.Telegraphs[0].ShowCircle(cast.Spots[0], TelegraphRadius, followBody: false);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            var device = Instantiate(DevicePrefab, cast.Spots[0], Quaternion.identity);
            // 첫 팔은 플레이어 옆을 향한다 → 바로 맞지 않고 팔이 돌아오는 것을 보고 피한다
            device.Play(this, MakeShot(boss, Damage, ShotSpeed, ShotRange), MathUtil.Rotate(cast.Dir, 90f));
            boss.Hazards.Device = device;
            boss.Hazards.Add(device.gameObject);
        }

        static Vector2 NearestSpot(Vector2[] spots, Vector2 point)
        {
            Vector2 best = spots[0];
            foreach (Vector2 spot in spots)
                if (Vector2.Distance(spot, point) < Vector2.Distance(best, point)) best = spot;
            return best;
        }
    }
}
