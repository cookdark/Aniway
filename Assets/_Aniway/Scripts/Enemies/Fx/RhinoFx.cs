using UnityEngine;

namespace AniWay
{
    /// <summary>코뿔소 이펙트: 기본 공격 → 공격 방향의 흙 베기 / 대지 돌진 준비 → 발밑 먼지, 돌진 중 → 지나간 자리의 흙먼지,
    /// 내려찍기 → 바닥 균열과 바위 / 습성 탄력 공격 → 충격파. 돌진은 다른 동물이 물려받아 써도 같은 부품의 알림이 오므로 같이 보인다.</summary>
    public sealed class RhinoFx : AnimalFxPart
    {
        PlayerMeleeAttack _attack;
        RhinoChargeSkill _charge;
        RhinoChargeHits _chargeHits;
        RhinoImpactTrait _impact;
        PlayerMovement _movement;
        PlayerSkillController _skills;
        bool _charging;
        Vector2 _lastTrail;

        protected override void OnWatch(GameObject player)
        {
            _attack = AttackOf(player, "Rhino") as PlayerMeleeAttack;
            _charge = player.GetComponent<RhinoChargeSkill>();
            _chargeHits = player.GetComponent<RhinoChargeHits>();
            if (_chargeHits != null) _chargeHits.RootApplied += OnRootApplied;
            _impact = player.GetComponent<RhinoImpactTrait>();
            _movement = player.GetComponent<PlayerMovement>();
            _skills = player.GetComponent<PlayerSkillController>();
            if (_attack != null) _attack.AttackPerformed += OnSlash;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
            if (_movement != null)
            {
                _movement.MotionStarted += OnMotionStarted;
                _movement.MotionEnded += OnMotionEnded;
            }
            if (_charge != null) _charge.Slammed += OnSlam;
            if (_impact != null) _impact.ImpactTriggered += OnImpact;
        }

        protected override void OnUnwatch()
        {
            if (_attack != null) _attack.AttackPerformed -= OnSlash;
            if (_chargeHits != null) _chargeHits.RootApplied -= OnRootApplied;
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            if (_movement != null)
            {
                _movement.MotionStarted -= OnMotionStarted;
                _movement.MotionEnded -= OnMotionEnded;
            }
            if (_charge != null) _charge.Slammed -= OnSlam;
            if (_impact != null) _impact.ImpactTriggered -= OnImpact;
            _charging = false;
        }

        void OnSlash()
        {
            Vector2 direction = _attack.LastAttackDirection;
            Vector2 at = _attack.LastAttackPosition + direction * (_attack.Data.Range * Fx.SlashReach);
            FrameFx.Spawn(Fx.RhinoSlash, at, AngleOf(direction));
        }

        // 스킬을 쓴 순간(돌진 준비가 시작될 때) 발밑에 먼지가 모인다
        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (_charge != null && skill == _charge) FrameFx.Spawn(Fx.RhinoChargePrep, Player.position);
        }

        // 돌진이 몸을 움직이는 동안만 자취를 남긴다(움직임의 주인이 돌진 스킬일 때)
        void OnMotionStarted(MonoBehaviour owner)
        {
            if (owner != _charge) return;
            _charging = true;
            _lastTrail = Player.position;
        }

        void OnMotionEnded(MonoBehaviour owner)
        {
            if (owner == _charge) _charging = false;
        }

        void Update()
        {
            if (Player == null || !_charging) return;
            Vector2 here = Player.position;
            if (Vector2.Distance(here, _lastTrail) < Fx.TrailSpacing) return;
            // 흙먼지는 바닥 그림이라 돌리지 않고, 왼쪽으로 달리면 좌우만 뒤집는다
            FrameFx.Spawn(Fx.RhinoChargeTrail, here, 0f, null, here.x < _lastTrail.x);
            _lastTrail = here;
        }

        void OnSlam() => FrameFx.Spawn(Fx.RhinoSlam, _charge.LastSlamPosition);

        void OnRootApplied(Vector2 center) => FrameFx.Spawn(Fx.RhinoBindRocks, center);

        void OnImpact() => FrameFx.Spawn(Fx.RhinoElastic, _impact.LastImpactPosition);
    }
}
