using UnityEngine;

namespace AniWay
{
    public sealed class PlatypusFx : AnimalFxPart
    {
        PlatypusPulseSkill _pulse;
        PlayerTraits _traits;

        protected override void OnWatch(GameObject player)
        {
            _pulse = player.GetComponent<PlatypusPulseSkill>();
            _traits = player.GetComponent<PlayerTraits>();
            if (_pulse != null)
            {
                _pulse.Performed += ShowPulse;
                _pulse.AttackCancelled += ShowCancel;
            }
            if (_traits != null) _traits.OpeningHitConfirmed += ShowOpening;
        }

        protected override void OnUnwatch()
        {
            if (_pulse != null)
            {
                _pulse.Performed -= ShowPulse;
                _pulse.AttackCancelled -= ShowCancel;
            }
            if (_traits != null) _traits.OpeningHitConfirmed -= ShowOpening;
        }

        void ShowPulse() => FrameFx.Spawn(Fx.PlatypusDetectionWave, _pulse.LastCenter,
            scaleMultiplier: _pulse.LastRadius * 2f);

        void ShowCancel(Vector2 center) => FrameFx.Spawn(Fx.PlatypusAttackCancel, center);

        void ShowOpening(Vector2 center) => FrameFx.Spawn(Fx.PlatypusWeaknessSense, center);
    }
}
