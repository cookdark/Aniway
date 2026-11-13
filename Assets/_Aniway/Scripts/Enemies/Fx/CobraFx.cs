using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>코브라 이펙트(고유 스킬 '독니 사격'): 준비 → 독이 모인다 / 비행 → 날아가는 독니(반복) / 부딪힘 → 독 폭발.
    /// 기본 공격·독 중첩·중독 지속 그림은 약하거나 다른 표시와 헷갈려 쓰지 않는다(다시 만들 것).
    /// 독니와 기본 공격은 같은 투사체를 써서, 독니 사격의 Fired 알림이 탄을 쏜 '바로 뒤'(같은 프레임)에 온다는 것으로 독니를 알아본다.</summary>
    public sealed class CobraFx : AnimalFxPart
    {
        readonly Dictionary<CobraVenomProjectile, FrameFx> _flights = new Dictionary<CobraVenomProjectile, FrameFx>();
        CobraShotSkill _shot;
        PlayerSkillController _skills;
        CobraVenomProjectile _lastLaunched;
        int _lastLaunchFrame = -1;

        protected override void OnWatch(GameObject player)
        {
            _shot = player.GetComponent<CobraShotSkill>();
            _skills = player.GetComponent<PlayerSkillController>();
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
            if (_shot != null) _shot.Fired += OnFangFired;
            CobraVenomProjectile.Launched += OnLaunched;
            CobraVenomProjectile.Ended += OnEnded;
        }

        protected override void OnUnwatch()
        {
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            if (_shot != null) _shot.Fired -= OnFangFired;
            CobraVenomProjectile.Launched -= OnLaunched;
            CobraVenomProjectile.Ended -= OnEnded;
            foreach (KeyValuePair<CobraVenomProjectile, FrameFx> flight in _flights)
                if (flight.Key != null) StopIfFollowing(flight.Value, flight.Key.transform);
            _flights.Clear();
            _lastLaunched = null;
        }

        // 독니 사격을 쓴 순간(0.2초 준비) 몸 앞에 독이 모인다
        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (_shot != null && skill == _shot) FrameFx.Spawn(Fx.CobraFangCharge, Player.position);
        }

        // 모든 독 투사체(기본 공격 포함)가 날 때 기억만 해 둔다
        void OnLaunched(CobraVenomProjectile projectile)
        {
            _lastLaunched = projectile;
            _lastLaunchFrame = Time.frameCount;
        }

        // 독니 사격은 탄을 쏜 바로 뒤에 알린다 → 이 프레임에 방금 난 탄이 독니다. 그 탄을 따라 독니 그림을 날린다
        void OnFangFired()
        {
            if (_lastLaunched == null || _lastLaunchFrame != Time.frameCount) return;
            CobraVenomProjectile fang = _lastLaunched;
            _flights[fang] = FrameFx.Spawn(Fx.CobraFangFlight, fang.transform.position, AngleOf(fang.Direction), fang.transform);
        }

        void OnEnded(CobraVenomProjectile projectile, bool collided)
        {
            if (!_flights.TryGetValue(projectile, out FrameFx flight)) return;   // 기본 공격 탄은 이펙트가 없다
            StopIfFollowing(flight, projectile.transform);
            _flights.Remove(projectile);
            if (collided) FrameFx.Spawn(Fx.CobraFangImpact, projectile.transform.position);
        }
    }
}
