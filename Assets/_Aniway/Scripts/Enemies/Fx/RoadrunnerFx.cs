using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(60)]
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
        FrameFx _speedStreak;
        Vector2 _speedDirection;
        Vector2 _lastTrail;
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
            StopSpeedStreak();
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
            if (Player == null || !Player.gameObject.activeInHierarchy || _movement == null || _dash == null || _traits == null)
            {
                StopSpeedStreak();
                return;
            }
            if (!_dash.IsDashing || !_traits.HasTrait(PlayerTraitKind.WindStep))
            {
                _tracking = false;
                ShowSpeedStreak();
                return;
            }

            StopSpeedStreak();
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
            float bonus = _traits.Data != null ? _traits.Data.AfterDashSpeedBonus : 0f;
            float strength = _wind != null && bonus > 0f && !_movement.IsPerformingAction
                ? Mathf.Clamp01((_wind.MoveSpeedMultiplier - 1f) / bonus) : 0f;
            if (strength <= 0f)
            {
                StopSpeedStreak();
                return;
            }

            SpriteRenderer body = _party != null ? _party.BodyRenderer : null;
            if (_speedStreak == null)
            {
                _speedDirection = _dash.LastDashDirection;
                _speedStreak = FrameFx.Spawn(Fx.WindStepBoost, Player.position, follow: Player, holdLastFrame: true);
                if (_speedStreak == null) return;
                if (body != null) _speedStreak.SortRelativeTo(body, -1);
            }

            // 실제 이동 방향으로 바람을 돌리고, 제자리에서는 같은 방향에 작은 바람만 남깁니다.
            bool moving = _movement.PendingControlledDistance > .002f && _movement.Velocity.sqrMagnitude > .0001f;
            if (moving) _speedDirection = _movement.Velocity.normalized;
            Vector2 foot = _movement.VisualAttackOrigin + Vector2.down * .10f;
            if (body != null && body.sprite != null)
            {
                Bounds bounds = body.bounds;
                foot = new Vector2(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.center.y, .30f));
            }
            Vector2 position = foot - _speedDirection * (moving ? .23f : .15f);
            _speedStreak.MoveFollowOffset(position - (Vector2)Player.position);
            _speedStreak.transform.rotation = Quaternion.Euler(0f, 0f, AngleOf(_speedDirection));
            _speedStreak.SetNormalizedFrame(1f - strength);
            _speedStreak.SetOpacity((moving ? .78f : .38f) * strength);
        }

        void StopSpeedStreak()
        {
            StopIfFollowing(_speedStreak, Player);
            _speedStreak = null;
        }
    }
}
