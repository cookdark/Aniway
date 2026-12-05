using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/엇갈리는 집게")]
    public sealed class ScorpionClawsPattern : ScorpionSequencePattern
    {
        public FxSlot LeftArt;
        public FxSlot RightArt;
        [Min(1)] public int HitDamage = 14;
        [Min(0.1f)] public float Radius = 3.1f;
        [Range(1f, 90f)] public float SideOffset = 45f;
        [Range(1f, 90f)] public float HalfAngle = 47f;
        [Min(0.4f)] public float SecondWarning = 0.62f;

        public override bool CanUse(BossBrain boss)
        {
            float startRange = Radius + 0.45f;
            if (MaxRange >= 0f) startRange = Mathf.Min(startRange, MaxRange);
            return Vector2.Distance(boss.Position, boss.TargetPosition) <= startRange;
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            float side = boss.Rng.Next(2) == 0 ? -SideOffset : SideOffset;
            cast.Aim = MathUtil.Rotate(cast.Dir, side);
            Warn(boss, cast, cast.Aim, TelegraphSeconds);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Strike(boss, cast, cast.Aim);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            yield return new WaitForSeconds(Active);
            // 첫 집게가 지나간 뒤에도 같은 방향을 기준으로 반대쪽을 벱니다.
            Vector2 opposite = MathUtil.Rotate(cast.Dir, -Vector2.SignedAngle(cast.Dir, cast.Aim));
            boss.BeginSequenceWarning(cast.Dir);
            Warn(boss, cast, opposite, SecondWarning);
            yield return new WaitForSeconds(SecondWarning);
            boss.EndSequenceWarning();
            Strike(boss, cast, opposite);
            yield return new WaitForSeconds(Active);
        }

        void Warn(BossBrain boss, BossCast cast, Vector2 direction, float seconds)
        {
            boss.Telegraphs[0].ShowSector(cast.Origin, direction, Radius, HalfAngle);
            boss.FillTelegraphs(seconds);   // 예고 안쪽이 이번 집게가 나가는 순간 꽉 차게
            float side = Mathf.Sign(Vector2.SignedAngle(cast.Dir, direction));
            boss.SequencePose.Turn(boss.BodySprite, 0f, side * 13f, seconds);
        }

        void Strike(BossBrain boss, BossCast cast, Vector2 direction)
        {
            float side = Mathf.Sign(Vector2.SignedAngle(cast.Dir, direction));
            boss.SequencePose.Turn(boss.BodySprite, side * 13f, -side * 16f, Active);
            FxSlot art = side > 0f ? LeftArt : RightArt;
            if (art?.Prefab != null)
            {
                FrameFx effect = FrameFx.Spawn(art, cast.Origin, MathUtil.AngleOf(direction),
                    speed: art.Prefab.Duration / Mathf.Max(0.01f, Active));
                // 원본 그림은 반경 3m, 중심 방향 양옆 47도로 맞춰 두었습니다.
                float radiusScale = Radius / 3f;
                float angleScale = Mathf.Sin(HalfAngle * Mathf.Deg2Rad) / Mathf.Sin(47f * Mathf.Deg2Rad);
                effect.transform.localScale = Vector3.Scale(effect.transform.localScale,
                    new Vector3(radiusScale, radiusScale * angleScale, 1f));
            }
            var hits = new List<IDamageable>();
            HitScan.Sector(cast.Origin, direction, Radius, HalfAngle, boss.TargetLayers, hits);
            Damage(boss, hits, HitDamage);
        }
    }
}
