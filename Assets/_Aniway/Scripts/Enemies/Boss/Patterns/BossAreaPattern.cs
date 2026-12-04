using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/보스 범위 패턴")]
    public sealed class BossAreaPattern : BossPatternData
    {
        public enum Area { TargetCircle, Sector, FourSpots, ScatteredLobs }
        public Area Shape;
        public int Damage;
        public float Radius = 1.5f, HalfAngle = 55f, ScatterDistance = 3f;
        [Min(1)] public int ScatterMinCount = 3;
        [Min(1)] public int ScatterMaxCount = 5;
        [Min(0f)] public float ScatterMinDistance = 2f;
        public float MinimumDistance, MaximumDistance = 20f, StillSeconds;
        [Min(0f), Tooltip("보스가 등장한 뒤 이 시간이 지나야 패턴을 고를 수 있습니다.")]
        public float MinimumSecondsAfterSpawn;
        [Header("부채꼴 공격 전진")]
        [Tooltip("격앙 중에만 예고 마지막에 전진합니다.")]
        public bool StepOnlyEnraged;
        [Range(0f, 1f)] public float StepChance;
        [Min(0f)] public float StepDistance;
        [Min(0f)] public float StepSeconds;
        public bool Burrow;
        [Min(0f), Tooltip("매복 예고가 공격 몇 초 전에 고정되는지 정합니다. 0이면 처음부터 고정합니다.")]
        public float BurrowLockSeconds;
        [Min(0f), Tooltip("매복 위치가 고정된 뒤, 잠수한 자리에서 그 위치로 이동하는 시간(초)입니다.")]
        public float BurrowTravelSeconds;
        [Tooltip("이 패턴을 예고하는 동안 진흙을 빛나게 하고 타격하는 순간 터뜨립니다.")]
        public bool BurstsMud;
        [Min(0)] public int MudBurstDamage;
        [Min(0)] public int BurrowHealPerTick;
        [Min(0)] public int BurrowHealTickCount;
        [Min(0f), Tooltip("이동 중인 플레이어의 진행 방향으로 착지점을 이만큼 앞에 둡니다(m).")]
        public float LobLeadDistance;
        [Tooltip("조준 중과 투사체가 날아가는 동안 모두 착지 예고 원을 숨깁니다.")]
        public bool HideLobTelegraph;
        [Tooltip("오염 기둥을 정화하는 중에는 이 패턴을 고르지 않습니다.")]
        public bool SkipWhilePurifyingPillar;

        internal bool TracksBurrowTarget => Burrow && Shape == Area.TargetCircle && BurrowLockSeconds > 0f;
        internal bool TravelsWhileBurrowed => TracksBurrowTarget && BurrowTravelSeconds > 0f;
        public BossPlayerEffect Effect;
        public float EffectSeconds, SecondaryEffect;
        [Min(0)] public int DeathRollBleedDamage;
        public LobAttackData Lob;
        // 던진 탄의 떨어질 자리 원을 보이면, 원이 던지기 예고부터 착탄까지 한 번에 찬다(원을 숨기면 예고 끝에 꽉 찬다)
        internal override float HitDelay => Lob != null && !HideLobTelegraph ? Lob.FlightTime : 0f;
        public BossGroundZone Zone;
        public float ZoneRadius = 1.5f, ZoneSeconds = 4f;
        public int ZoneDamagePerTick;
        public BossPlayerEffect ZoneEffect;
        public float ZoneSpeedMultiplier = .75f;
        public Color ZoneColor = new Color(.36f, .28f, .16f, .45f);

        public override bool CanUse(BossBrain boss)
        {
            float distance = Vector2.Distance(boss.Position, boss.TargetPosition);
            return boss.SecondsSinceSpawn >= MinimumSecondsAfterSpawn &&
                distance >= MinimumDistance && distance <= MaximumDistance &&
                (StillSeconds <= 0f || boss.StationarySeconds >= StillSeconds) &&
                (!SkipWhilePurifyingPillar || !boss.IsChannelingPillar);
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            Vector2 target = boss.TargetPosition;
            var cast = new BossCast { Aim = target, Dir = (target - boss.Position).normalized };
            if (Shape == Area.TargetCircle && LobLeadDistance > 0f && Lob != null)
                cast.Aim = AimAheadOfTarget(boss, target);
            if (cast.Dir == Vector2.zero) cast.Dir = Vector2.right;
            if (Burrow)
            {
                cast.Aim = boss.FindEmergence(cast.Aim);
                boss.SetBurrow(true);
            }

            if (Shape == Area.Sector)
            {
                Vector2 origin = boss.Position;
                if ((!StepOnlyEnraged || boss.IsEnraged) && StepChance > 0f && StepDistance > 0f && StepSeconds > 0f &&
                    (StepChance >= 1f || boss.Rng.NextDouble() < StepChance))
                {
                    // 예고 중 플레이어가 비킬 수 있으므로 실제 전진할 때 플레이어 충돌을 확인합니다.
                    Vector2 destination = boss.FindStepEnd(origin, origin + cast.Dir * StepDistance, includeTargets: false);
                    if ((destination - origin).sqrMagnitude > 0.0001f) cast.StepDestination = destination;
                }
                boss.Telegraphs[0].ShowSector(origin, cast.Dir, Radius, HalfAngle);
                return cast;
            }

            if (Shape == Area.FourSpots)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector2 spot = boss.Position + MathUtil.Rotate(cast.Dir, i * 90f) * ScatterDistance;
                    if (Physics2D.OverlapCircle(spot, Radius, boss.WallLayers) == null &&
                        Physics2D.Linecast(boss.Position, spot, boss.WallLayers).collider == null)
                        cast.Spots.Add(spot);
                }
            }
            else if (Shape == Area.ScatteredLobs) ScatterAroundBoss(boss, cast);
            else cast.Spots.Add(cast.Aim);
            if (Lob != null && HideLobTelegraph) return cast;
            bool followBody = TravelsWhileBurrowed;
            for (int i = 0; i < Mathf.Min(cast.Spots.Count, boss.Telegraphs.Length); i++)
                boss.Telegraphs[i].ShowCircle(followBody ? boss.Position : cast.Spots[i],
                    Lob != null ? Lob.LandRadius : Radius, followBody);
            return cast;
        }

        private void ScatterAroundBoss(BossBrain boss, BossCast cast)
        {
            int minCount = Mathf.Max(1, ScatterMinCount);
            int maxCount = Mathf.Max(minCount, ScatterMaxCount);
            int count = boss.Rng.Next(minCount, maxCount + 1);
            float maxDistance = Mathf.Max(0f, ScatterDistance);
            float minDistance = Mathf.Clamp(ScatterMinDistance, 0f, maxDistance);
            float heading = (float)boss.Rng.NextDouble() * 360f;
            float step = 360f / count;
            Vector2 origin = boss.Position;

            for (int i = 0; i < count; i++)
            {
                // 전 방향으로 흩뿌리되 각각의 각도와 거리는 조금씩 다릅니다.
                float offset = Mathf.Lerp(-0.3f, 0.3f, (float)boss.Rng.NextDouble());
                Vector2 direction = MathUtil.Rotate(Vector2.right, heading + (i + offset) * step);
                float distance = Mathf.Lerp(minDistance, maxDistance, (float)boss.Rng.NextDouble());

                // 방 벽이 가로막으면 현재 방 안쪽에 떨어뜨립니다.
                RaycastHit2D wall = Physics2D.CircleCast(origin, 0.25f, direction, distance, boss.GroundObstacleLayers);
                if (wall.collider != null) distance = Mathf.Max(0f, wall.distance - 0.05f);
                cast.Spots.Add(origin + direction * distance);
            }
        }

        private Vector2 AimAheadOfTarget(BossBrain boss, Vector2 target)
        {
            if (boss.Target == null || !boss.Target.TryGetComponent(out Rigidbody2D body)) return target;
            Vector2 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude <= 0.0001f) return target;
            Vector2 lead = velocity.normalized * LobLeadDistance;

            // 직진 경로가 벽에 닿으면 벽 조금 앞을 착지점으로 사용합니다.
            RaycastHit2D wall = Physics2D.Linecast(target, target + lead, boss.WallLayers);
            return wall.collider == null ? target + lead : target + lead.normalized * Mathf.Max(0f, wall.distance - 0.1f);
        }

        internal void TrackBurrowTarget(BossBrain boss, BossCast cast)
        {
            if (boss.Target == null) return;
            cast.Aim = boss.FindEmergence(boss.TargetPosition);
            cast.Spots[0] = cast.Aim;
            boss.Telegraphs[0].MovePinnedCircle(cast.Aim);
        }

        internal void LockBurrowWarning(BossBrain boss)
        {
            var fx = boss.Settings.Fx;
            boss.Telegraphs[0].ShowLockOutline(fx != null ? fx.RingSprite : null);
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            if (BurstsMud) boss.Hazards.BurstMudZones(boss, MudBurstDamage);
            if (Burrow) boss.EmergeAt(cast.Aim);
            var hits = new List<IDamageable>();
            if (Shape == Area.Sector)
            {
                HitScan.Sector(boss.Position, cast.Dir, Radius, HalfAngle, boss.TargetLayers, hits);
                Deal(boss, hits);
                return;
            }

            foreach (Vector2 spot in cast.Spots)
            {
                if (Lob != null && Lob.Prefab != null)
                {
                    var projectile = Instantiate(Lob.Prefab.GetComponent<LobProjectile>(), spot, Quaternion.identity);
                    projectile.Landed += at => SpawnZone(boss, at);
                    projectile.Launch(Lob, 1f, boss.TargetLayers, boss.Position, spot, showLandingMarker: !HideLobTelegraph,
                        fillElapsed: boss.TelegraphElapsed, warningElement: boss.Data.Element, bossPreview: true);
                    boss.Hazards.Add(projectile.gameObject);
                    continue;
                }
                HitScan.Circle(spot, Radius, boss.TargetLayers, hits);
                Deal(boss, hits);
                SpawnZone(boss, spot);
            }
        }

        private void SpawnZone(BossBrain boss, Vector2 position)
        {
            if (Zone == null || !boss.Health.IsAlive || boss.IsPermanentlyStunned) return;
            BossGroundZone zone = Instantiate(Zone, position, Quaternion.identity);
            zone.Setup(boss, this);
            boss.Hazards.Add(zone.gameObject);
        }

        private void Deal(BossBrain boss, List<IDamageable> hits)
        {
            var damage = new DamageInfo
            {
                Amount = Damage, AttackName = PatternName, Element = boss.Data.Element, Source = boss.gameObject
            };
            foreach (IDamageable target in hits)
                PlayerBossEffects.Hit(target, damage, Effect, EffectSeconds, SecondaryEffect,
                    applyOnZeroDamage: true, deathRollBleedDamage: DeathRollBleedDamage);
        }
    }
}
