using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    public abstract class ScorpionSequencePattern : BossPatternData
    {
        internal virtual bool KeepsFullRecovery => false;
        internal abstract IEnumerator FinishSequence(BossBrain boss, BossCast cast);

        protected static BossCast LockAim(BossBrain boss)
        {
            Vector2 facing = (boss.TargetPosition - boss.Position).normalized;
            return new BossCast
            {
                Origin = boss.Position,
                Aim = boss.TargetPosition,
                Dir = facing == Vector2.zero ? boss.RenderedFacing : facing,
            };
        }

        protected void Damage(BossBrain boss, IEnumerable<IDamageable> targets, int amount)
        {
            var hit = new DamageInfo
            {
                Amount = amount,
                AttackName = PatternName,
                Element = boss.Data.Element,
                Source = boss.gameObject,
            };
            foreach (IDamageable target in targets) target.TakeDamage(hit);
        }
    }
}
