using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>악어·전갈 패턴의 진행과 플레이어 상태를 읽어 공격 그림을 재생합니다.</summary>
    public sealed class BossWildlifeFx : AnimalFxPart
    {
        BossWildlifeFxData _data;
        PlayerBossEffects _status;
        PlayerHealth _health;
        FrameFx _binding, _silence;
        readonly Dictionary<BossBrain, FrameFx> _preparations = new Dictionary<BossBrain, FrameFx>();
        readonly List<BossBrain> _finished = new List<BossBrain>();
        readonly Dictionary<EnemyProjectile, FrameFx> _stings = new Dictionary<EnemyProjectile, FrameFx>();

        protected override void OnWatch(GameObject player)
        {
            _data = Resources.Load<BossWildlifeFxData>(BossWildlifeFxData.ResourceName);
            if (_data == null) return;
            _status = player.GetComponent<PlayerBossEffects>();
            _health = player.GetComponent<PlayerHealth>();
            BossBrain.AnyTelegraphed += OnTelegraphed;
            BossBrain.AnyBurrowTravelStarted += OnBurrowTravel;
            BossBrain.AnyAttackPerformed += OnAttack;
            BossGroundZone.AnyStarted += OnGroundStarted;
            BossGroundZone.AnyMudBurst += OnMudBurst;
            LobProjectile.AnyThrown += OnMudThrown;
            EnemyProjectile.AnyLaunched += OnStingLaunched;
            EnemyProjectile.AnyFinished += OnStingFinished;
        }

        protected override void OnUnwatch()
        {
            BossBrain.AnyTelegraphed -= OnTelegraphed;
            BossBrain.AnyBurrowTravelStarted -= OnBurrowTravel;
            BossBrain.AnyAttackPerformed -= OnAttack;
            BossGroundZone.AnyStarted -= OnGroundStarted;
            BossGroundZone.AnyMudBurst -= OnMudBurst;
            LobProjectile.AnyThrown -= OnMudThrown;
            EnemyProjectile.AnyLaunched -= OnStingLaunched;
            EnemyProjectile.AnyFinished -= OnStingFinished;
            foreach (var pair in _preparations)
                if (pair.Key != null) StopIfFollowing(pair.Value, pair.Key.transform);
            foreach (var pair in _stings)
                if (pair.Key != null) StopIfFollowing(pair.Value, pair.Key.transform);
            _preparations.Clear();
            _stings.Clear();
            StopIfFollowing(_binding, Player);
            StopIfFollowing(_silence, Player);
            _binding = _silence = null;
            _status = null;
            _health = null;
        }

        void LateUpdate()
        {
            // 경직·페이즈 전환 등으로 공격이 끊기면 준비 그림도 끝냅니다.
            foreach (var boss in _preparations.Keys)
                if (boss == null || !boss.isActiveAndEnabled || !boss.IsTelegraphing) _finished.Add(boss);
            foreach (var boss in _finished) StopPreparation(boss);
            _finished.Clear();

            bool alive = _status != null && _status.isActiveAndEnabled && _health != null && _health.IsAlive;
            if (_data == null) return;
            RefreshStatus(ref _binding, alive && _status.HasDeathRoll, _data.Binding, Vector2.zero);
            RefreshStatus(ref _silence, alive && _status.HasSilence, _data.SilenceIcon, Vector2.up * 1.65f);
        }

        void RefreshStatus(ref FrameFx current, bool active, FxSlot art, Vector2 offset)
        {
            if (!active)
            {
                StopIfFollowing(current, Player);
                current = null;
            }
            else if (current == null || !current.IsFollowing(Player))
                current = FrameFx.Spawn(art, (Vector2)Player.position + offset, follow: Player, followOffset: offset);
        }

        void OnTelegraphed(BossBrain boss, BossPatternData pattern, BossCast cast, float seconds)
        {
            if (pattern == _data.Ambush)
                FollowDuringPreparation(boss, _data.AmbushDive, hold: true);
            else if (pattern == _data.Sting && pattern is BossHomingPattern sting)
                FollowDuringPreparation(boss, _data.VenomCharge, AngleOf(cast.Dir), cast.Dir * sting.Muzzle,
                    hold: true, seconds: seconds);
        }

        void OnBurrowTravel(BossBrain boss, BossAreaPattern pattern)
        {
            if (pattern == _data.Ambush) FollowDuringPreparation(boss, _data.AmbushTravel);
        }

        void FollowDuringPreparation(BossBrain boss, FxSlot art, float angle = 0f, Vector2 offset = default,
            bool hold = false, float seconds = 0f)
        {
            StopPreparation(boss);
            if (art.Prefab == null) return;
            float speed = seconds > 0f ? art.Prefab.Duration / seconds : 1f;
            _preparations[boss] = FrameFx.Spawn(art, boss.Position + offset, angle, boss.transform,
                followOffset: offset, holdLastFrame: hold, speed: speed);
        }

        void StopPreparation(BossBrain boss)
        {
            if (_preparations.Remove(boss, out FrameFx fx) && boss != null)
                StopIfFollowing(fx, boss.transform);
        }

        void OnAttack(BossBrain boss, BossPatternData pattern, BossCast cast)
        {
            StopPreparation(boss);
            if (pattern == _data.Tail && pattern is BossTailSweepPattern tail)
                FrameFx.Spawn(_data.TailSwipe, boss.Position, AngleOf(cast.Dir), scaleMultiplier: tail.Radius);
            else if (pattern == _data.Sting && pattern is BossHomingPattern sting)
                FrameFx.Spawn(_data.ChargedSting, boss.Position + cast.Dir * sting.Muzzle, AngleOf(cast.Dir));
            else if (pattern is BossAreaPattern area)
                ShowAreaAttack(boss, area, cast);
        }

        void ShowAreaAttack(BossBrain boss, BossAreaPattern area, BossCast cast)
        {
            float direction = AngleOf(cast.Dir);
            if (area == _data.Bite)
                FrameFx.Spawn(_data.BiteHit, boss.Position, direction - 90f, scaleMultiplier: area.Radius);
            else if (area == _data.Roll)
                FrameFx.Spawn(_data.DeathRoll, boss.Position, direction - 90f, scaleMultiplier: area.Radius);
            else if (area == _data.Ambush)
                FrameFx.Spawn(_data.AmbushEmerge, cast.Aim, scaleMultiplier: area.Radius);
            else if (area == _data.SandLaunch || area == _data.SandBurrow)
                FrameFx.Spawn(_data.SandBurst, cast.Aim, scaleMultiplier: area.Radius * 1.3f);
            else if (area == _data.Silence)
                FrameFx.Spawn(_data.SilenceFan, boss.Position, direction, scaleMultiplier: area.Radius * .7f);
        }

        void OnMudThrown(LobProjectile lob)
        {
            if (_data.Mud == null || lob.Data != _data.Mud.Lob) return;
            Vector2 direction = lob.LandPoint - (Vector2)lob.Drop.position;
            // 투사체 원본은 오른쪽 위를 향합니다.
            float angle = direction.sqrMagnitude > 0f ? AngleOf(direction) - 25f : 0f;
            if (FrameFx.Spawn(_data.MudFlight, lob.Drop.position, angle, follow: lob.Drop) != null &&
                lob.Drop.TryGetComponent(out SpriteRenderer placeholder))
                placeholder.enabled = false;
        }

        void OnGroundStarted(BossGroundZone zone, BossAreaPattern pattern)
        {
            FxSlot art = pattern == _data.Mud ? _data.MudPuddle : pattern == _data.Spread ? _data.PoisonPuddle : null;
            if (art == null) return;
            // 장판의 범위와 폭발 예고는 기존 원이 표시합니다.
            float scale = pattern == _data.Mud ? pattern.ZoneRadius : pattern.ZoneRadius * 1.5f;
            FrameFx.Spawn(art, zone.transform.position, follow: zone.transform, scaleMultiplier: scale, holdLastFrame: true);
        }

        void OnMudBurst(BossGroundZone zone, BossAreaPattern pattern)
        {
            if (pattern == _data.Mud)
                FrameFx.Spawn(_data.MudBurst, zone.transform.position, scaleMultiplier: pattern.ZoneRadius);
        }

        void OnStingLaunched(EnemyProjectile shot)
        {
            if (!IsSting(shot)) return;
            if (_stings.Remove(shot, out FrameFx old)) StopIfFollowing(old, shot.transform);
            // 약해짐 상태에서는 같은 유도 독침을 보라색 그림으로 구분합니다.
            FxSlot slot = shot.Source != null && shot.Source.TryGetComponent(out BossBrain boss) && boss.IsWeakened
                ? _data.HomingSting : _data.SandSting;
            FrameFx art = FrameFx.Spawn(slot, shot.transform.position, shot.transform.eulerAngles.z,
                shot.transform, followRotation: true);
            if (art == null) return;
            if (shot.TryGetComponent(out SpriteRenderer placeholder)) placeholder.enabled = false;
            _stings[shot] = art;
        }

        void OnStingFinished(EnemyProjectile shot, Vector2? at)
        {
            if (!_stings.Remove(shot, out FrameFx art)) return;
            StopIfFollowing(art, shot.transform);
            if (shot.HitTarget && at.HasValue) FrameFx.Spawn(_data.PoisonSplash, at.Value);
        }

        bool IsSting(EnemyProjectile shot) => _data.Sting != null &&
            ProjectilePool.PrefabOf(shot) == _data.Sting.Projectile;
    }
}
