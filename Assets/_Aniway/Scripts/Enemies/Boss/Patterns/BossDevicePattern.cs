using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>탄막 장치: 방에 정한 자리에서 일반 상태에는 한 개, 격앙하면 떨어진 두 곳에 설치한다. 장치가 남아 있으면 고르지 않는다.</summary>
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
        [SerializeField, Min(0.1f), Tooltip("격앙 시 두 장치 사이의 최소 거리(m)")]
        float _enragedDeviceSpacing = 6f;
        [Tooltip("플레이어에게서 이 거리(m) 이상 떨어진 자리 중에서 고른다. 그런 자리가 없으면 가장 먼 자리")]
        public float MinPlayerDistance = 4f;
        [Tooltip("고른 표지 자리에서 이 반지름(m) 안으로 살짝 옮겨 놓는다. 0이면 표지 자리 그대로")]
        public float JitterRadius = 1f;
        [Tooltip("옮긴 자리는 벽·장애물·물과 이 거리(m) 이상 떨어져야 한다")]
        public float WallClearance = 1f;
        [Tooltip("옮긴 자리는 기둥 자리와 이 거리(m) 이상 떨어져야 한다")]
        public float PillarClearance = 2.5f;
        [Tooltip("옮길 자리를 찾아보는 횟수. 모두 맞지 않으면 표지 자리 그대로")]
        [Min(0)] public int JitterAttempts = 5;

        [Header("탄")]
        public EnemyProjectile ShotPrefab;
        public float ShotSpeed = 5f;
        public float ShotRange = 14f;
        public int Damage = 7;

        readonly List<Vector2> _farSpots = new List<Vector2>();
        static readonly Collider2D[] _overlap = new Collider2D[1];

        public override bool CanUse(BossBrain boss) =>
            DevicePrefab != null && ShotPrefab != null && !boss.Hazards.DeviceRunning && boss.Room.DeviceSpots.Length > 0;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            Vector2? previous = null;
            int count = Mathf.Min(boss.Telegraphs.Length, boss.IsEnraged ? 2 : 1);
            for (int i = 0; i < count; i++)
            {
                if (!TryPickSpot(boss.Room.DeviceSpots, cast.Aim, boss.Rng, previous, out Vector2 spot)) break;
                Vector2 point = Jitter(boss, spot, cast.Aim, previous);
                cast.Spots.Add(point);
                boss.Telegraphs[i].ShowCircle(point, TelegraphRadius, followBody: false);
                previous = point;
            }
            if (cast.Spots.Count > 0) cast.Dir = (cast.Aim - cast.Spots[0]).normalized;
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            foreach (Vector2 spot in cast.Spots)
            {
                var device = Instantiate(DevicePrefab, spot, Quaternion.identity);
                Vector2 facing = (cast.Aim - spot).normalized;
                if (facing == Vector2.zero) facing = Vector2.right;
                // 각 장치의 첫 팔은 플레이어 옆을 향합니다.
                device.Play(this, MakeShot(boss, Damage, ShotSpeed, ShotRange), MathUtil.Rotate(facing, 90f));
                boss.Hazards.AddDevice(device);
            }
        }

        // 플레이어 바로 옆에 놓이지 않게 먼 자리 중에서 무작위로 고른다(늘 같은 자리만 나오지 않게). 먼 자리가 없으면 가장 먼 곳
        bool TryPickSpot(Vector2[] spots, Vector2 player, System.Random rng, Vector2? previous, out Vector2 result)
        {
            _farSpots.Clear();
            result = default;
            float farthest = -1f;
            foreach (Vector2 spot in spots)
            {
                if (!HasDeviceClearance(spot, previous)) continue;
                float distance = Vector2.Distance(spot, player);
                if (distance >= MinPlayerDistance) _farSpots.Add(spot);
                if (distance <= farthest) continue;
                farthest = distance;
                result = spot;
            }
            if (_farSpots.Count > 0) result = _farSpots[rng.Next(_farSpots.Count)];
            return farthest >= 0f;
        }

        bool HasDeviceClearance(Vector2 point, Vector2? previous) =>
            !previous.HasValue || Vector2.Distance(point, previous.Value) >= _enragedDeviceSpacing;

        // 늘 같은 점에 놓이지 않게 표지 자리 둘레 원 안에서 살짝 옮긴다. 조건에 맞는 점이 없으면 표지 자리 그대로
        Vector2 Jitter(BossBrain boss, Vector2 spot, Vector2 player, Vector2? previous)
        {
            for (int i = 0; i < JitterAttempts && JitterRadius > 0f; i++)
            {
                float angle = (float)boss.Rng.NextDouble() * 360f;
                float length = Mathf.Sqrt((float)boss.Rng.NextDouble()) * JitterRadius;   // 제곱근: 원 안에 고르게 흩어지게
                Vector2 point = spot + MathUtil.Rotate(Vector2.right, angle) * length;
                if (HasDeviceClearance(point, previous) && IsClear(boss, point, player)) return point;
            }
            return spot;
        }

        // 플레이어와 멀고, 기둥 가는 길을 막지 않고, 벽·장애물·물에서 떨어진 바닥인가
        bool IsClear(BossBrain boss, Vector2 point, Vector2 player)
        {
            if (Vector2.Distance(point, player) < MinPlayerDistance) return false;
            foreach (Vector2 pillar in boss.Room.PillarSpots)
                if (Vector2.Distance(point, pillar) < PillarClearance) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(boss.GroundObstacleLayers);
            return Physics2D.OverlapCircle(point, WallClearance, filter, _overlap) == 0;
        }
    }
}
