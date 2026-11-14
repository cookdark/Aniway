using UnityEngine;

namespace AniWay
{
    public sealed class TurtleFx : AnimalFxPart
    {
        PlayerMovement _movement;
        PlayerHealth _health;
        TurtleShieldSkill _skill;
        TurtleShellTrait _shell;
        PlayerShield _shield;
        FrameFx _shieldVisual, _ripple;

        protected override void OnWatch(GameObject player)
        {
            _movement = player.GetComponent<PlayerMovement>();
            _health = player.GetComponent<PlayerHealth>();
            _skill = player.GetComponent<TurtleShieldSkill>();
            _shell = player.GetComponent<TurtleShellTrait>();
            _shield = player.GetComponent<PlayerShield>();
            if (_shield == null) return;
            _shield.Granted += OnShieldGranted;
            _shield.TurtleShieldDamaged += OnShieldDamaged;
        }

        protected override void OnUnwatch()
        {
            if (_shield != null)
            {
                _shield.Granted -= OnShieldGranted;
                _shield.TurtleShieldDamaged -= OnShieldDamaged;
            }
            StopVisual(ref _shieldVisual);
            StopVisual(ref _ripple);
        }

        void OnShieldGranted(Object source)
        {
            if (_skill != null && source == _skill) ShowShield(Fx.TurtleShieldCreate);
        }

        void OnShieldDamaged()
        {
            if (_shield.HasShieldFrom(_skill)) ShowShield(Fx.TurtleShieldHit);
            else
            {
                StopVisual(ref _shieldVisual);
                FrameFx.Spawn(Fx.TurtleShieldBreak, _movement.VisualAttackOrigin);
            }
        }

        void ShowShield(FxSlot slot)
        {
            StopVisual(ref _shieldVisual);
            _shieldVisual = FollowBody(slot, holdLastFrame: true);
        }

        void LateUpdate()
        {
            bool alive = Player != null && _movement != null && (_health == null || _health.IsAlive);
            if (!alive || _shield == null || _skill == null || !_shield.HasShieldFrom(_skill))
                StopVisual(ref _shieldVisual);
            else if (_shieldVisual == null)
                ShowShield(Fx.TurtleShieldCreate);

            if (!alive || _shell == null || !_shell.IsProtected) StopVisual(ref _ripple);
            else if (_ripple == null) _ripple = FollowBody(Fx.TurtlePassiveRipple);
        }

        FrameFx FollowBody(FxSlot slot, bool holdLastFrame = false) =>
            FrameFx.Spawn(slot, _movement.VisualAttackOrigin, follow: Player,
                followOffset: _movement.AttackOffset, holdLastFrame: holdLastFrame);

        void StopVisual(ref FrameFx visual)
        {
            StopIfFollowing(visual, Player);
            visual = null;
        }
    }
}
