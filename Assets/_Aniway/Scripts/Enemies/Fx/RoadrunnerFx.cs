using UnityEngine;

namespace AniWay
{
    public sealed class RoadrunnerFx : AnimalFxPart
    {
        RoadrunnerBasicAttack _attack;
        WindGatherSkill _gather;
        WindStepTrait _wind;
        PlayerDash _dash;
        PlayerMovement _movement;
        PlayerTraits _traits;
        PlayerPartyController _party;
        Material _trailMaterial;
        Vector2 _lastTrail;
        float _nextSpeedStreak;
        bool _tracking;

        protected override void OnWatch(GameObject player)
        {
            _attack = AttackOf(player, "Roadrunner") as RoadrunnerBasicAttack;
            _gather = player.GetComponent<WindGatherSkill>();
            _wind = player.GetComponent<WindStepTrait>();
            _dash = player.GetComponent<PlayerDash>();
            _movement = player.GetComponent<PlayerMovement>();
            _traits = player.GetComponent<PlayerTraits>();
            _party = player.GetComponent<PlayerPartyController>();
            _trailMaterial = Resources.Load<Material>("WindTrailTint");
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
            if (_wind != null) _wind.HitConfirmed += ShowDashHit;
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
            if (_wind != null) _wind.HitConfirmed -= ShowDashHit;
            _tracking = false;
            _nextSpeedStreak = 0f;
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

        void ShowDashHit(Vector2 center)
        {
            Color tint = Fx.RoadrunnerDashColor;
            tint.a = 0.9f;
            FrameFx.Spawn(StatusFx.Get(StatusFxKind.Knockback), center, AngleOf(-_dash.LastDashDirection),
                scaleMultiplier: 1.28f, materialOverride: _trailMaterial, colorOverride: tint);
        }

        void ShowGatherHit(Vector2 center) => SpawnSkillFx(_gather.CastElement, Fx.WindImpact, center);

        void ShowGather() => SpawnSkillFx(_gather.CastElement, Fx.WindGather, _gather.LastCenter,
            scaleMultiplier: _gather.LastRadius * 2f, duration: _gather.Data.PullDuration);

        void LateUpdate()
        {
            if (Player == null || _movement == null || _dash == null || _traits == null) return;
            if (!_dash.IsDashing || !_traits.HasTrait(PlayerTraitKind.WindStep))
            {
                _tracking = false;
                ShowSpeedStreak();
                return;
            }

            Vector2 here = _movement.VisualAttackOrigin;
            if (_tracking && (here - _lastTrail).sqrMagnitude < Fx.TrailSpacing * Fx.TrailSpacing) return;
            _tracking = true;
            _lastTrail = here;
            PlayerAnimalSlot slot = _party != null ? _party.CurrentSlot : null;
            Element element = slot != null && slot.Data != null ? slot.Data.Element : Element.Wind;
            FrameFx.Spawn(Fx.WindTrail, here, AngleOf(_dash.LastDashDirection),
                materialOverride: _trailMaterial, colorOverride: _trailMaterial != null ? Fx.DashColor(element) : (Color?)null);
        }

        void ShowSpeedStreak()
        {
            if (_wind == null || _movement.IsPerformingAction || Time.time < _nextSpeedStreak ||
                _movement.PendingControlledDistance <= 0.002f) return;

            float speedBonus = _wind.MoveSpeedMultiplier - 1f;
            if (speedBonus <= 0f) return;

            float strength = Mathf.Clamp01(speedBonus / _traits.Data.AfterDashSpeedBonus);
            Vector2 direction = _movement.Velocity.normalized;
            Vector2 position = _movement.VisualAttackOrigin - direction * 0.50f + Vector2.down * 0.08f;
            Color tint = Color.Lerp(Fx.RoadrunnerDashColor, Color.white, 0.24f);
            tint.a = 0.78f * strength;

            const float playbackSpeed = 1.25f;
            float remaining = strength * _traits.Data.AfterDashSpeedSeconds;
            FrameFx.Spawn(Fx.WindTrail, position, AngleOf(direction),
                scaleMultiplier: Mathf.Lerp(0.47f, 0.84f, strength), duration: remaining * playbackSpeed,
                speed: playbackSpeed, materialOverride: _trailMaterial, colorOverride: tint);

            _nextSpeedStreak = Time.time + Mathf.Lerp(0.14f, 0.072f, strength);
        }
    }
}
