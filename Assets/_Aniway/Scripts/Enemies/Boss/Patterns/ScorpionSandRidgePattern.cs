using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/모래 가르기")]
    public sealed class ScorpionSandRidgePattern : ScorpionSequencePattern
    {
        public FxSlot TravelArt;
        public FxSlot EruptionArt;
        [Min(1)] public int TravelDamage = 14;
        [Min(1)] public int EruptionDamage = 18;
        [Min(1f)] public float MinimumDistance = 6.2f;
        [Min(1f)] public float MaximumTravel = 11.5f;
        [Min(0f)] public float AimPastTarget = 0.5f;
        [Min(0.1f)] public float LaneWidth = 2f;
        [Min(0.4f)] public float EruptionWarning = 0.55f;

        public override bool CanUse(BossBrain boss)
        {
            Vector2 offset = boss.TargetPosition - boss.Position;
            return offset.magnitude >= MinimumDistance &&
                Vector2.Distance(boss.Position, EndPoint(boss, boss.Position, offset)) > LaneWidth;
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            cast.Aim = EndPoint(boss, cast.Origin, cast.Aim - cast.Origin);
            boss.SetBurrow(true);
            DrawLane(boss, cast);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            boss.SequencePose.Follow(TravelArt, boss.transform, cast.Origin, cast.Dir, Active, fitAnimation: true);
            boss.SequencePose.FitTravel(cast.Origin, cast.Origin, LaneWidth);
            DrawLane(boss, cast);
        }

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            var hits = new List<IDamageable>();
            var alreadyHit = new HashSet<IDamageable>();
            float started = Time.time;
            float duration = Mathf.Max(0.01f, Active);
            Vector2 previous = cast.Origin;
            while (true)
            {
                yield return null;
                float progress = Mathf.Clamp01((Time.time - started) / duration);
                Vector2 next = Vector2.Lerp(cast.Origin, cast.Aim, progress);
                float step = Vector2.Distance(previous, next);
                if (step > 0f)
                {
                    HitScan.Box(previous, cast.Dir, step, LaneWidth, boss.TargetLayers, hits);
                    hits.RemoveAll(target => !alreadyHit.Add(target));
                    Damage(boss, hits, TravelDamage);
                    boss.MoveSequenceBody(next);
                    boss.SequencePose.FitTravel(cast.Origin, next, LaneWidth);
                    previous = next;
                }
                if (progress >= 1f) break;
            }

            boss.SequencePose.StopEffect();
            boss.BeginSequenceWarning(cast.Dir);
            DrawLane(boss, cast);
            boss.FillTelegraphs(EruptionWarning);   // 분출 예고 안쪽이 분출하는 순간 꽉 차게
            yield return new WaitForSeconds(EruptionWarning);
            boss.EndSequenceWarning();
            float length = Vector2.Distance(cast.Origin, cast.Aim);
            HitScan.Box(cast.Origin, cast.Dir, length, LaneWidth, boss.TargetLayers, hits);
            Damage(boss, hits, EruptionDamage);
            boss.EmergeAt(cast.Aim);
            FrameFx eruption = FrameFx.Spawn(EruptionArt, (cast.Origin + cast.Aim) * 0.5f, MathUtil.AngleOf(cast.Dir));
            if (eruption != null) eruption.Fit(new Vector2(length, LaneWidth));
        }

        Vector2 EndPoint(BossBrain boss, Vector2 origin, Vector2 offset)
        {
            float distance = Mathf.Min(MaximumTravel, offset.magnitude + AimPastTarget);
            return boss.FindStepEnd(origin, origin + offset.normalized * distance, includeTargets: false);
        }

        void DrawLane(BossBrain boss, BossCast cast)
        {
            boss.Telegraphs[0].ShowLine(cast.Origin, cast.Dir,
                Vector2.Distance(cast.Origin, cast.Aim), LaneWidth, followBody: false);
            boss.Telegraphs[1].ShowCircle(cast.Aim, 0.33f, followBody: false);
            boss.Telegraphs[1].ShowLockOutline(boss.Settings.Fx != null ? boss.Settings.Fx.RingSprite : null);
        }
    }
}
