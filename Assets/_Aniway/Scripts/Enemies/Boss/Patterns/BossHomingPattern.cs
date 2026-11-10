using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/보스 독침 패턴")]
    public sealed class BossHomingPattern : BossPatternData
    {
        public EnemyProjectile Projectile;
        public int Damage = 18;
        public float Speed = 9f, FlightSeconds = 5f, TurnRate = 85f, PoisonSeconds = 4f;
        public float MaximumDistance = 16f, Muzzle = .65f;

        public override bool CanUse(BossBrain boss)
        {
            Vector2 from = Vector2.MoveTowards(boss.Position, boss.TargetPosition, Muzzle);
            return Projectile != null && Vector2.Distance(from, boss.TargetPosition) <= MaximumDistance &&
                WallCheck.IsClear(from, boss.TargetPosition, Projectile.Radius, 0f, boss.WallLayers);
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            Vector2 dir = (boss.TargetPosition - boss.Position).normalized;
            if (dir == Vector2.zero) dir = Vector2.right;
            boss.Telegraphs[0].ShowLine(boss.Position, dir, MaximumDistance, Projectile.Radius * 2f);
            return new BossCast { Dir = dir };
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            ProjectileShot shot = MakeShot(boss, Damage, Speed, Speed * FlightSeconds);
            shot.HomingDegreesPerSecond = TurnRate;
            shot.Target = boss.Target;
            shot.BossEffect = BossPlayerEffect.Poison;
            shot.BossEffectSeconds = PoisonSeconds;
            var projectile = ProjectilePool.Get(Projectile);
            projectile.Launch(shot, boss.Position + cast.Dir * Muzzle, cast.Dir);
            boss.Hazards.AddProjectile(projectile);
        }
    }
}
