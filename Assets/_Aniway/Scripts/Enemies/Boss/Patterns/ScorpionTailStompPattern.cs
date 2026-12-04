using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/꼬리 세 번 찍기")]
    public sealed class ScorpionTailStompPattern : ScorpionSequencePattern
    {
        const float StrikePoseSeconds = 0.12f;
        const float FinalPoseReturnSeconds = 0.20f;

        public FxSlot ImpactArt;
        public FxSlot SecondImpactArt;
        public FxSlot HeavyImpactArt;
        [Min(1)] public int LightDamage = 12;
        [Min(1)] public int HeavyDamage = 22;
        [Min(0.1f)] public float LightRadius = 1.05f;
        [Min(0.1f)] public float HeavyRadius = 2.05f;
        [Min(0.4f)] public float SecondWarning = 0.64f;
        [Min(0.4f)] public float HeavyWarning = 1.05f;

        internal override bool KeepsFullRecovery => true;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            Warn(boss, cast, false, TelegraphSeconds);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Strike(boss, cast, 0);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            yield return new WaitForSeconds(Active);
            for (int i = 1; i <= 2; i++)
            {
                bool heavy = i == 2;
                float seconds = heavy ? HeavyWarning : SecondWarning;
                // 매 타격의 예고가 시작되는 순간 발밑을 새로 고정합니다.
                cast = LockAim(boss);
                boss.BeginSequenceWarning(cast.Dir);
                Warn(boss, cast, heavy, seconds);
                yield return new WaitForSeconds(seconds);
                boss.EndSequenceWarning();
                Strike(boss, cast, i);
                if (!heavy) yield return new WaitForSeconds(Active);
            }
            // 마지막 판정이 난 프레임에 곧바로 공통 회복으로 들어갑니다.
        }

        void Warn(BossBrain boss, BossCast cast, bool heavy, float seconds)
        {
            boss.Telegraphs[0].ShowCircle(cast.Aim, heavy ? HeavyRadius : LightRadius, followBody: false);
            if (heavy) boss.Telegraphs[0].ShowLockOutline(boss.Settings.Fx != null ? boss.Settings.Fx.RingSprite : null);
            boss.FillTelegraphs(seconds);   // 예고 안쪽이 이번 찍기가 떨어지는 순간 꽉 차게
            SpawnPose(boss, cast, 0f, heavy ? -30f : -12f, seconds);
        }

        void Strike(BossBrain boss, BossCast cast, int strike)
        {
            bool heavy = strike == 2;
            float radius = heavy ? HeavyRadius : LightRadius;
            // 타격 자세는 반격 시간이 끝나기 전에 원래 각도로 돌아갑니다.
            SpawnPose(boss, cast, heavy ? -30f : -12f, heavy ? 24f : 12f, StrikePoseSeconds,
                heavy ? FinalPoseReturnSeconds : 0f);
            var hits = new List<IDamageable>();
            HitScan.Circle(cast.Aim, radius, boss.TargetLayers, hits);
            Damage(boss, hits, heavy ? HeavyDamage : LightDamage);
            FxSlot art = heavy ? HeavyImpactArt : strike == 1 && SecondImpactArt?.Prefab != null ? SecondImpactArt : ImpactArt;
            if (art?.Prefab == null) return;
            float seconds = heavy ? StrikePoseSeconds + FinalPoseReturnSeconds : Active;
            // 세 그림 모두 원형 테두리의 반경을 1m로 가져옵니다.
            FrameFx.Spawn(art, cast.Aim, MathUtil.AngleOf(cast.Dir), scaleMultiplier: radius,
                speed: art.Prefab.Duration / Mathf.Max(0.01f, seconds));
        }

        static void SpawnPose(BossBrain boss, BossCast cast, float from, float to, float seconds, float returnSeconds = 0f)
        {
            float side = cast.Dir.x < 0f ? -1f : 1f;
            boss.SequencePose.Turn(boss.BodySprite, from * side, to * side, seconds, returnSeconds);
        }
    }
}
