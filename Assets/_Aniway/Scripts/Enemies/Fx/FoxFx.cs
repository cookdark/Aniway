using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>여우 이펙트: 기본 공격 → 공격 방향의 불꽃 베기 / 도약 중 → 지나간 자리의 불꽃 자취, 착지 → 바닥 불꽃 폭발 /
    /// 여우불 준비 → 몸 둘레를 도는 불꽃(반복) / 여우불 비행 → 날아가는 불꽃 구슬(반복), 부딪힘 → 불꽃 소용돌이.
    /// 도약·여우불은 다른 동물이 물려받아 써도 같은 부품의 알림이 오므로 같이 보인다. 범위 선 같은 기존 표시는 그대로 두고 위에 얹는다.</summary>
    public sealed class FoxFx : AnimalFxPart
    {
        readonly Dictionary<FoxFireProjectile, FrameFx> _flights = new Dictionary<FoxFireProjectile, FrameFx>();
        PlayerMeleeAttack _attack;
        FoxLeapSkill _leap;
        FoxFireTrait _fire;
        PlayerTraits _traits;
        FrameFx _ready;
        bool _leaping;
        Vector2 _leapDirection, _lastTrail;

        protected override void OnWatch(GameObject player)
        {
            _attack = AttackOf(player, "Fox") as PlayerMeleeAttack;
            _leap = player.GetComponent<FoxLeapSkill>();
            _fire = player.GetComponent<FoxFireTrait>();
            _traits = player.GetComponent<PlayerTraits>();
            if (_attack != null) _attack.AttackPerformed += OnSlash;
            if (_leap != null)
            {
                _leap.LeapStarted += OnLeapStarted;
                _leap.LeapEnded += OnLeapEnded;
                _leap.Landed += OnLanded;
            }
            FoxFireProjectile.Launched += OnFireLaunched;
            FoxFireProjectile.Ended += OnFireEnded;
        }

        protected override void OnUnwatch()
        {
            if (_attack != null) _attack.AttackPerformed -= OnSlash;
            if (_leap != null)
            {
                _leap.LeapStarted -= OnLeapStarted;
                _leap.LeapEnded -= OnLeapEnded;
                _leap.Landed -= OnLanded;
            }
            FoxFireProjectile.Launched -= OnFireLaunched;
            FoxFireProjectile.Ended -= OnFireEnded;
            StopIfFollowing(_ready, Player);
            _ready = null;
            foreach (KeyValuePair<FoxFireProjectile, FrameFx> flight in _flights)
                if (flight.Key != null) StopIfFollowing(flight.Value, flight.Key.transform);
            _flights.Clear();
            _leaping = false;
        }

        // 베기는 몸에서 공격 방향으로 '사거리 × SlashReach'만큼 앞에 놓고, 그림(오른쪽을 봄)을 공격 방향으로 돌린다
        void OnSlash()
        {
            Vector2 direction = _attack.LastAttackDirection;
            Vector2 at = _attack.LastAttackPosition + direction * (_attack.Data.Range * Fx.SlashReach);
            FrameFx.Spawn(Fx.FoxSlash, at, AngleOf(direction));
        }

        void OnLeapStarted()
        {
            _leaping = true;
            _lastTrail = Player.position;
            Vector2 toTarget = _leap.LastTargetPosition - _lastTrail;
            _leapDirection = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;
        }

        void OnLeapEnded() => _leaping = false;

        void OnLanded()
        {
            DrawLeapTrail(_leap.LastLandingPosition);
            SpawnSkillFx(_leap.CastElement, Fx.FoxLanding, _leap.LastLandingPosition);
        }

        void Update()
        {
            if (Player == null) return;
            // 도약 자취: 시간이 아니라 움직인 거리마다 하나(TrailSpacing m)
            if (_leaping) DrawLeapTrail(Player.position);
            ShowReady();
        }

        void DrawLeapTrail(Vector2 here)
        {
            Vector2 offset = here - _lastTrail;
            if (Vector2.Dot(offset, _leapDirection) <= 0f) return;
            float spacing = Mathf.Max(0.05f, Fx.TrailSpacing);
            Vector2 step = offset.normalized * spacing;
            for (float remaining = offset.magnitude; remaining >= spacing; remaining -= spacing)
            {
                _lastTrail += step;
                SpawnSkillFx(_leap.CastElement, Fx.FoxLeapTrail, _lastTrail, AngleOf(_leapDirection));
            }
        }

        // 여우불이 준비되면(그 습성을 가진 동물일 때만) 몸 둘레를 도는 불꽃을 켜고, 쏘거나 습성이 없는 동물로 바뀌면 끈다
        void ShowReady()
        {
            if (_ready != null && !_ready.IsFollowing(Player)) _ready = null;   // 다른 이유로 이미 꺼졌다
            bool ready = _fire != null && _traits != null && _traits.HasTrait(PlayerTraitKind.FoxFire) && _fire.IsReady;
            if (ready && _ready == null) _ready = FrameFx.Spawn(Fx.FoxFireReady, Player.position, 0f, Player);
            else if (!ready && _ready != null)
            {
                _ready.Stop();
                _ready = null;
            }
        }

        void OnFireLaunched(FoxFireProjectile projectile) =>
            _flights[projectile] = FrameFx.Spawn(Fx.FoxFireFlight, projectile.transform.position, 0f, projectile.transform);

        void OnFireEnded(FoxFireProjectile projectile, bool collided)
        {
            if (_flights.TryGetValue(projectile, out FrameFx flight))
            {
                StopIfFollowing(flight, projectile.transform);
                _flights.Remove(projectile);
            }
            if (collided) FrameFx.Spawn(Fx.FoxFireHit, projectile.transform.position);
        }
    }
}
