using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>기본 공격 독침과 독니 사격의 준비·비행·적중을 기존 전투 알림에 연결합니다.</summary>
    public sealed class CobraFx : AnimalFxPart
    {
        readonly Dictionary<CobraVenomProjectile, FrameFx> _flights = new Dictionary<CobraVenomProjectile, FrameFx>();
        CobraShotSkill _shot;
        PlayerSkillController _skills;

        protected override void OnWatch(GameObject player)
        {
            _shot = player.GetComponent<CobraShotSkill>();
            _skills = player.GetComponent<PlayerSkillController>();
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
            CobraVenomProjectile.Launched += OnLaunched;
            CobraVenomProjectile.Ended += OnEnded;
        }

        protected override void OnUnwatch()
        {
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            CobraVenomProjectile.Launched -= OnLaunched;
            CobraVenomProjectile.Ended -= OnEnded;
            foreach (var flight in _flights)
                if (flight.Key != null) StopIfFollowing(flight.Value, flight.Key.transform);
            _flights.Clear();
        }

        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (_shot != null && skill == _shot) SpawnSkillFx(skill.CastElement, Fx.CobraFangCharge, Player.position);
        }

        void OnLaunched(CobraVenomProjectile projectile)
        {
            var slot = projectile.IsFangShot ? Fx.CobraFangFlight : Fx.CobraBasicFlight;
            var flight = SpawnSkillFx(projectile.CastElement, slot, projectile.transform.position, AngleOf(projectile.Direction),
                projectile.transform, holdLastFrame: true);
            if (flight == null) return;
            _flights[projectile] = flight;
            projectile.HideBaseVisual();
        }

        void OnEnded(CobraVenomProjectile projectile, bool collided)
        {
            if (_flights.TryGetValue(projectile, out FrameFx flight))
            {
                StopIfFollowing(flight, projectile.transform);
                _flights.Remove(projectile);
            }
            if (collided && projectile.IsFangShot)
                SpawnSkillFx(projectile.CastElement, Fx.CobraFangImpact, projectile.transform.position);
        }
    }
}
