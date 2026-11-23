using UnityEngine;

namespace AniWay
{
    /// <summary>보스전의 정화 키(R — 명세서는 E, 팀 결정 대기): 기둥과 기절한 본체를 정화한다. 잡몹 정화(PlayerPurification)와 조건을 똑같이 맞췄다 —
    /// 같은 입력, 멈춰 있어야 함, 공격·스킬 중이 아님, 몸 가장자리에서 정화 거리 안. 거리와 본체 시간은 같은 데이터에서 읽는다.
    /// 좌클릭 입력·스킬 발동·교대·직접 피격(보호막에 막혀도)·대상 이탈이면 취소하고, 취소 뒤에는 정화 키를 다시 눌러야 시작한다. 정화 대상은 잡몹 정화와 같은 흰 선으로 잇는다.
    /// 플레이어 코드는 공개된 값만 읽고 고치지 않는다. 잡몹 정화가 대상을 잡고 있으면 시작하지 않는다.
    /// 공격(100)과 잡몹 정화(125)보다 늦게 돈다 → 같은 프레임이면 처치가 먼저다.</summary>
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(BossBrain))]
    public class BossPurifyChannel : MonoBehaviour
    {
        BossBrain _boss;
        PlayerInputReader _input;
        PlayerMovement _movement;
        PlayerHealth _health;
        PlayerPartyController _party;
        PlayerSkillController _skills;
        PlayerPurification _purification;
        LineRenderer _line;
        BossPillar _pillar;
        PurificationFx _visual;
        bool _onBody;
        float _bodyStartedAt;
        bool _needsRelease;

        public bool IsChanneling => _pillar != null || _onBody;
        public bool IsChannelingPillar => _pillar != null;
        /// <summary>안내 글자용: 정화 중인 기둥, 아니면 플레이어의 정화 거리 안에 있는 끝나지 않은 기둥(없으면 null).</summary>
        public BossPillar PillarInReach => _pillar != null ? _pillar
            : enabled && _movement != null && _boss.Health.IsAlive && !_boss.IsPermanentlyStunned
                ? _boss.Pillars.NearestOpen(_movement.Position, _boss.Settings.Purification.Radius) : null;
        /// <summary>지금 정화하는 대상의 진행도(0~1).</summary>
        public float Progress => _pillar != null ? _pillar.Progress
            : _onBody ? Mathf.Clamp01((Time.time - _bodyStartedAt) * SpeedMultiplier / Mathf.Max(0.01f, _boss.Settings.Purification.Duration)) : 0f;

        float SpeedMultiplier => _purification != null ? _purification.SpeedMultiplier : 1f;

        void Start()
        {
            _boss = GetComponent<BossBrain>();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _input = player.GetComponent<PlayerInputReader>();
                _movement = player.GetComponent<PlayerMovement>();
                _health = player.GetComponent<PlayerHealth>();
                _party = player.GetComponent<PlayerPartyController>();
                _skills = player.GetComponent<PlayerSkillController>();
                _purification = player.GetComponent<PlayerPurification>();
                _line = player.GetComponent<LineRenderer>();   // 몸에 바로 붙은 선이 정화 연결선이다. 자식의 선은 공격 미리보기다
            }
            if (_input == null || _movement == null || _health == null || _party == null || _boss.Settings.Purification == null)
            {
                Debug.LogWarning($"{name}: 진짜 플레이어(PlayerBase)나 정화 데이터가 없어 보스 정화를 쓰지 않는다", this);
                enabled = false;
                return;
            }
            _health.HitAccepted += Stop;
            _party.Swapped += OnSwapped;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        void OnDestroy()
        {
            if (_health != null) _health.HitAccepted -= Stop;
            if (_party != null) _party.Swapped -= OnSwapped;
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
        }

        void OnDisable() => Stop();

        void LateUpdate()
        {
            UpdateChannel();
            DrawLine();
        }

        void UpdateChannel()
        {
            // 같은 프레임에 처치되었으면 끝이다. Destroy는 프레임 끝에 일어나서 기둥이 아직 남아 있으므로 여기서 막는다
            if (!_boss.Health.IsAlive)
            {
                Stop();
                return;
            }
            if (!_input.PurifyHeld)
            {
                Stop();
                _needsRelease = false;
                return;
            }
            if (!CanChannel())
            {
                Stop();
                return;
            }
            if (!IsChanneling)
            {
                if (!_needsRelease) FindAndStart();
                return;
            }
            Advance();
        }

        // 잡몹 정화의 조건과 같다
        bool CanChannel() =>
            _health.IsAlive && (_movement.BossEffects == null || !_movement.BossEffects.BlocksMovement) && _input.isActiveAndEnabled && _movement.isActiveAndEnabled && !_party.SwappedThisFrame && !_input.AttackHeld &&
            _input.MoveInput == Vector2.zero && !_movement.IsPerformingAction && (_skills == null || !_skills.IsBusy) &&
            (_purification == null || !_purification.IsChanneling);

        void FindAndStart()
        {
            float radius = _boss.Settings.Purification.Radius;
            Vector2 feet = _movement.Position;
            if (_boss.IsPermanentlyStunned)
            {
                if (Vector2.Distance(_boss.Health.ClosestBodyPoint(feet), feet) > radius) return;
                _onBody = true;
                _bodyStartedAt = Time.time;
                _visual.Begin(_boss.Health, _boss.BodySprite);
            }
            else
            {
                _pillar = _boss.Pillars.NearestOpen(feet, radius);
                if (_pillar == null) return;
            }
            _needsRelease = true;
        }

        void Advance()
        {
            float radius = _boss.Settings.Purification.Radius;
            Vector2 feet = _movement.Position;
            if (_onBody)
            {
                if (Vector2.Distance(_boss.Health.ClosestBodyPoint(feet), feet) > radius) Stop();
                else if (Progress >= 1f)
                {
                    Stop();
                    if (_boss.Health.Purify()) PurificationFx.Finish(_boss.Health, _boss.BodySprite);
                }
                else _visual.AlignToFeet();
                return;
            }
            if (_pillar.IsDone || _pillar.EdgeDistance(feet) > radius)
            {
                Stop();
                return;
            }
            _pillar.Advance(Time.deltaTime * SpeedMultiplier);
        }

        // 잡몹 정화 표시(실행 순서 130)가 매 프레임 선을 끈 뒤에 여기(200)서 켠다 → 정화하는 동안만 보인다
        void DrawLine()
        {
            if (_line == null || !IsChanneling) return;
            _line.enabled = true;
            _line.SetPosition(0, _line.transform.position);
            _line.SetPosition(1, _pillar != null ? _pillar.transform.position : transform.position);
        }

        void Stop()
        {
            _visual.Stop();
            _pillar = null;
            _onBody = false;
        }

        void OnSwapped(int previous, int current, bool automatic) => Stop();
        void OnSkillUsed(PlayerSkillBehaviour skill) => Stop();
    }
}
