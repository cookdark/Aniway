using UnityEngine;

namespace AniWay
{
    public sealed class RoadrunnerFx : AnimalFxPart
    {
        RoadrunnerBasicAttack _attack;
        WindGatherSkill _gather;
        WindStepTrait _wind;

        protected override void OnWatch(GameObject player)
        {
            _attack = AttackOf(player, "Roadrunner") as RoadrunnerBasicAttack;
            _gather = player.GetComponent<WindGatherSkill>();
            _wind = player.GetComponent<WindStepTrait>();
            if (_attack != null)
            {
                _attack.AttackPerformed += ShowThrust;
                _attack.HitConfirmed += ShowHit;
            }
            if (_gather != null)
            {
                _gather.Performed += ShowGather;
                _gather.HitConfirmed += ShowGatherHit;
            }
            if (_wind != null) _wind.HitConfirmed += ShowHit;
        }

        protected override void OnUnwatch()
        {
            if (_attack != null)
            {
                _attack.AttackPerformed -= ShowThrust;
                _attack.HitConfirmed -= ShowHit;
            }
            if (_gather != null)
            {
                _gather.Performed -= ShowGather;
                _gather.HitConfirmed -= ShowGatherHit;
            }
            if (_wind != null) _wind.HitConfirmed -= ShowHit;
        }

        void ShowThrust()
        {
            var slot = _attack.LastAttackIsFinisher ? Fx.WindFinisher : Fx.WindThrust;
            Vector2 direction = _attack.LastAttackDirection;
            float range = _attack.LastAttackRange;
            Vector2 center = _attack.LastAttackPosition + direction * (range * 0.45f);
            FrameFx.Spawn(slot, center, AngleOf(direction), scaleMultiplier: range);
        }

        void ShowHit(Vector2 center) => FrameFx.Spawn(Fx.WindHit, center);

        void ShowGatherHit(Vector2 center) => FrameFx.Spawn(Fx.WindImpact, center);

        void ShowGather() => FrameFx.Spawn(Fx.WindGather, _gather.LastCenter,
            scaleMultiplier: _gather.LastRadius * 2f, duration: _gather.Data.PullDuration);

    }
}
