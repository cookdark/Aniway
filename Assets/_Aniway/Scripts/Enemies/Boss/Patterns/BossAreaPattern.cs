using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/보스 범위 패턴")]
    public sealed class BossAreaPattern : BossPatternData
    {
        public enum Area { TargetCircle, Sector, FourSpots }
        public Area Shape;
        public int Damage;
        public float Radius = 1.5f, HalfAngle = 55f, ScatterDistance = 3f;
        public float MinimumDistance, MaximumDistance = 20f, StillSeconds;
        public bool Burrow;
        public BossPlayerEffect Effect;
        public float EffectSeconds, SecondaryEffect;
        public LobAttackData Lob;
        public BossGroundZone Zone;
        public float ZoneRadius = 1.5f, ZoneSeconds = 4f;
        public int ZoneDamagePerTick;
        public BossPlayerEffect ZoneEffect;
        public float ZoneSpeedMultiplier = .75f;
        public Color ZoneColor = new Color(.36f, .28f, .16f, .45f);

        public override bool CanUse(BossBrain boss)
        {
            float distance = Vector2.Distance(boss.Position, boss.TargetPosition);
            return distance >= MinimumDistance && distance <= MaximumDistance &&
                (StillSeconds <= 0f || boss.StationarySeconds >= StillSeconds);
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition, Dir = (boss.TargetPosition - boss.Position).normalized };
            if (cast.Dir == Vector2.zero) cast.Dir = Vector2.right;
            if (Burrow)
            {
                cast.Aim = boss.FindEmergence(cast.Aim);
                boss.SetBurrow(true);
            }

            if (Shape == Area.Sector)
            {
                boss.Telegraphs[0].ShowSector(boss.Position, cast.Dir, Radius, HalfAngle);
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
            else cast.Spots.Add(cast.Aim);
            for (int i = 0; i < cast.Spots.Count; i++)
                boss.Telegraphs[i].ShowCircle(cast.Spots[i], Lob != null ? Lob.LandRadius : Radius, followBody: false);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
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
                    projectile.Launch(Lob, 1f, boss.TargetLayers, boss.Position, spot);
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
                PlayerBossEffects.Hit(target, damage, Effect, EffectSeconds, SecondaryEffect, applyOnZeroDamage: true);
        }
    }
}
