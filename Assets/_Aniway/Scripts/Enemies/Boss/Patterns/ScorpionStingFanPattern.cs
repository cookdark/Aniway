using System.Collections;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/부채꼴 독침")]
    public sealed class ScorpionStingFanPattern : ScorpionSequencePattern
    {
        public EnemyProjectile ShotPrefab;
        public FxSlot FlightArt;
        public FxSlot WindupArt;
        [Min(1)] public int HitDamage = 11;
        [Min(0.1f)] public float ShotSpeed = 6.8f;
        [Min(0.1f)] public float ShotRange = 14f;
        [Min(0f)] public float TailBackOffset = 0.65f;
        [Min(0f)] public float TailHeightOffset = 0.4f;
        [Min(0f)] public float MinimumDistance = 3.5f;
        [Range(1f, 45f)] public float LaneSpacing = 22f;
        [Range(1f, 30f)] public float SecondRotation = 11f;
        [Min(0.4f)] public float BetweenVolleys = 0.90f;

        public override bool CanUse(BossBrain boss) =>
            ShotPrefab != null && Vector2.Distance(boss.Position, boss.TargetPosition) >= MinimumDistance &&
            WallCheck.IsClear(boss.Position, boss.TargetPosition, ShotPrefab.Radius, 0f, boss.WallLayers);

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            // 네 발 모두 꼬리 끝 한 자리에서 출발합니다. 몸이 벽에 붙었을 때는
            // 벽을 가로질러 탄을 생성하지 않도록 꼬리 쪽 이동을 제한합니다.
            Vector2 offset = Vector2.up * TailHeightOffset - cast.Dir * TailBackOffset;
            float distance = offset.magnitude;
            Vector2 direction = offset.normalized;
            RaycastHit2D wall = Physics2D.CircleCast(cast.Origin, ShotPrefab.Radius, direction, distance, boss.WallLayers);
            cast.Origin += direction * (wall.collider == null ? distance : Mathf.Max(0f, wall.distance - 0.02f));
            Vector2 aim = (cast.Aim - cast.Origin).normalized;
            if (aim != Vector2.zero) cast.Dir = aim;
            Warn(boss, cast, 0f, TelegraphSeconds);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Fire(boss, cast, 0f);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            boss.BeginSequenceWarning(cast.Dir);
            Warn(boss, cast, SecondRotation, BetweenVolleys);
            yield return new WaitForSeconds(BetweenVolleys);
            boss.EndSequenceWarning();
            Fire(boss, cast, SecondRotation);
            yield return new WaitForSeconds(Active);
        }

        void Warn(BossBrain boss, BossCast cast, float rotation, float seconds)
        {
            boss.SequencePose.Follow(WindupArt, boss.transform, cast.Origin, cast.Dir, seconds);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Direction(cast, i, rotation);
                Vector2 start = cast.Origin;
                // 벽에서 사라지는 탄이라 예고 선도 벽 앞까지만 보여 줍니다.
                RaycastHit2D wall = Physics2D.CircleCast(start, ShotPrefab.Radius, dir, ShotRange, boss.WallLayers);
                float length = wall.collider == null ? ShotRange : wall.distance;
                boss.Telegraphs[i].ShowLine(start, dir, length, ShotPrefab.Radius * 2f);
            }
            boss.FillTelegraphs(seconds);   // 예고 안쪽이 이번 독침이 나가는 순간 꽉 차게
        }

        void Fire(BossBrain boss, BossCast cast, float rotation)
        {
            boss.SequencePose.StopEffect();
            ProjectileShot shot = MakeShot(boss, HitDamage, ShotSpeed, ShotRange);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Direction(cast, i, rotation);
                var projectile = ProjectilePool.Get(ShotPrefab);
                projectile.Launch(shot, cast.Origin, dir);
                // 독침 그림의 폭은 0.36m인 기본 탄에 맞춰 두었습니다.
                projectile.ApplyFlightArt(FlightArt, ShotPrefab.Radius * 2f / 0.36f);
                boss.Hazards.AddProjectile(projectile);
            }
        }

        Vector2 Direction(BossCast cast, int lane, float rotation) =>
            MathUtil.Rotate(cast.Dir, (lane - 1.5f) * LaneSpacing + rotation);
    }
}
