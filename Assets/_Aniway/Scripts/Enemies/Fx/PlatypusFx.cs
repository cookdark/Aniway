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
            }
            if (_traits != null) _traits.OpeningHitConfirmed += ShowOpening;
        }

        protected override void OnUnwatch()
        {
            if (_pulse != null)
            {
                _pulse.Performed -= ShowPulse;
            }
            if (_traits != null) _traits.OpeningHitConfirmed -= ShowOpening;
        }

        void ShowPulse() => SpawnSkillFx(_pulse.CastElement, Fx.PlatypusDetectionWave, _pulse.LastCenter,
            scaleMultiplier: _pulse.LastRadius * 2f);

        void ShowOpening(IDamageable target, Vector2 center)
        {
            center.y += 0.7f;
            Transform follow = null;
            if (target is Component component && component != null)
            {
                var enemy = component.GetComponentInParent<EnemyBrain>();
                var boss = enemy == null ? component.GetComponentInParent<BossBrain>() : null;
                SpriteRenderer body = enemy != null ? enemy.BodySprite : boss != null ? boss.BodySprite : null;
                if (body != null && body.sprite != null)
                {
                    Bounds bounds = body.bounds;
                    center = ElectricHead(bounds);
                    if (boss != null) center.x += boss.RenderedFacing.x * bounds.size.x * 0.20f;
                }
                if (target.IsAlive) follow = body != null ? body.transform : component.transform;
            }

            Vector2 offset = follow != null ? center - (Vector2)follow.position : Vector2.zero;
            FrameFx.Spawn(Fx.PlatypusWeaknessSense, center, follow: follow, followOffset: offset, scaleMultiplier: 1.15f);
        }

        internal static Vector2 ElectricHead(Bounds body) => new Vector2(body.center.x, body.max.y + 0.46f);
    }
}
