using System;
using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 두뇌 = 상태 머신. 잡몹 두뇌(EnemyBrain)와 따로 두어 잡몹을 복잡하게 만들지 않는다. HP·상태 효과는 잡몹과 같은 코드(EnemyHealth·EnemyStatus)를 쓴다.
    /// Intro(무적) → Move → Telegraph → Attack → Recover → Move …
    /// 35% 아래로 내려가는 피해 → 바로 아래에서 멈춤 → Transition(1초 무적) → 격앙·기둥 → 기둥을 다 끝내면 Stunned(영구 기절) → 본체 정화.
    /// HP가 0이면 언제든 Dead(처치). 경직은 Stagger.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth), typeof(EnemyStatus))]
    public class BossBrain : MonoBehaviour, IEnemyBody, IPullReceiver, ICombatState
    {
        public enum State { Intro, Move, Telegraph, Attack, Recover, Stagger, Transition, Stunned, Dead }
        enum MotionDirection { Front, Back, Left, Right }

        const float TargetSearchInterval = 0.5f;

        [SerializeField] EnemyData _data;
        [SerializeField] BossData _settings;
        [Tooltip("예고 그림들. 주사기 3줄처럼 여러 개를 함께 쓴다")]
        [SerializeField] AttackTelegraph[] _telegraphs = new AttackTelegraph[0];
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Animator _motionAnimator;
        [SerializeField] LayerMask _targetLayers;
        [SerializeField] LayerMask _wallLayers;

        readonly BossPillarSet _pillars = new BossPillarSet();
        readonly BossHazards _hazards = new BossHazards();
        readonly EnemyStuckWatch _stuck = new EnemyStuckWatch();
        Rigidbody2D _rb;
        Collider2D _body;
        EnemyHealth _health;
        EnemyStatus _status;
        BossMover _mover;
        BossPatternChooser _chooser;
        float _nextTargetSearch;
        float _pendingStagger;
        bool _enraged;
        BossBurrowEffect _burrowEffect;
        MotionDirection _motionDirection;
        bool _motionWalking;
        Vector2 _attackFacing;

        public State Current { get; private set; }
        public BossRoom Room { get; private set; }
        public Transform Target { get; private set; }
        public System.Random Rng { get; private set; }
        public BossPatternData CurrentPattern { get; private set; }
        public EnemyData Data => _data;
        /// <summary>몸 그림(머리 위 표시의 높이를 잴 때 쓴다). 없을 수 있다.</summary>
        public SpriteRenderer BodySprite => _sprite;
        public BossData Settings => _settings;
        public EnemyHealth Health => _health;
        public EnemyStatus Status => _status;
        public BossHazards Hazards => _hazards;
        public BossPillarSet Pillars => _pillars;
        public BossPatternChooser Chooser => _chooser;
        public AttackTelegraph[] Telegraphs => _telegraphs;
        public LayerMask TargetLayers => _targetLayers;
        public LayerMask WallLayers => _wallLayers;
        public Vector2 Position => _rb.position;
        public Vector2 TargetPosition => Target != null ? (Vector2)Target.position : Position;

        // 다른 담당이 읽는 값(읽기 전용)
        public bool IsBoss => true;
        public bool IsSuperArmor => false;
        public bool IsTelegraphing => Current == State.Telegraph;
        public bool IsWeakened { get; private set; }
        public bool IsBurrowed { get; private set; }
        private BossPurifyChannel _purifyChannel;
        private Vector2 _stillCenter;
        private float _stillSince;
        public float StationarySeconds => _purifyChannel != null && _purifyChannel.IsChannelingPillar
            ? 0f : Time.time - _stillSince;
        public bool IsEnraged => _enraged;
        public bool IsPermanentlyStunned => Current == State.Stunned;
        public int PillarCount => _pillars.Count;
        public float PillarProgress(int index) => _pillars.ProgressOf(index);

        // 다른 담당이 듣는 알림. 방(BossRoom)이 Inspector용 이벤트로 넘긴다
        public event Action Weakened, PermanentlyStunned, Killed, Purified, MinionKilled;
        /// <summary>35% 아래로 내려간 바로 그 순간(1초 무적 전환이 시작될 때). Weakened는 전환이 끝나고 기둥이 생길 때 온다.</summary>
        public event Action WeakenStarted;

        // 격앙 때 패턴 사이 시간에 곱하는 값
        float Haste => _enraged ? 1f / _settings.EnragedSpeed : 1f;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _body = GetComponent<Collider2D>();
            _health = GetComponent<EnemyHealth>();
            _status = GetComponent<EnemyStatus>();
            _purifyChannel = GetComponent<BossPurifyChannel>();
            _stillSince = Time.time;
            if (_data == null || _settings == null || _data.BodyRadius <= 0f || _data.MoveRules == null)
            {
                Debug.LogError($"{name}: BossBrain의 데이터가 비어 있다. 메뉴 AniWay → 연구원 보스 시험 씬 만들기를 누른다", this);
                enabled = false;
                return;
            }
            // 몸의 반지름과 재질은 잡몹과 같이 데이터 값을 쓴다. 콜라이더는 끄지 않는다(정화 판정이 쓴다)
            if (_body is CircleCollider2D circle) circle.radius = _data.BodyRadius;
            if (_body != null) _body.sharedMaterial = _data.MoveRules.BodyMaterial;
            Rng = new System.Random(_settings.Seed);
            _mover = new BossMover(_settings, _data, _wallLayers, Rng);
            _chooser = new BossPatternChooser(Rng);
        }

        /// <summary>방이 보스를 만든 직후 부른다. 자리(장치·기둥·드론)는 방에 있다.</summary>
        public void Setup(BossRoom room) => Room = room;

        void Start()
        {
            // 35% 바로 아래를 HP의 바닥으로 둔다 → 큰 피해 한 번에 전환을 건너뛰지 못한다
            _health.HpFloor = Mathf.CeilToInt(_health.MaxHp * _data.WeakenRatio) - 1;
            _health.DamageReported += OnDamageReported;
            _health.OnDied.AddListener(() => Killed?.Invoke());
            _health.OnPurified.AddListener(() => Purified?.Invoke());
            _pillars.AllDone += EnterPermanentStun;
            FindTarget();
            StartCoroutine(IntroRoutine());
        }

        void Update()
        {
            if (Target == null && Time.time >= _nextTargetSearch) FindTarget();
            if (Target == null) return;
            Vector2 offset = TargetPosition - _stillCenter;
            if (Mathf.Abs(offset.x) > 1f || Mathf.Abs(offset.y) > 1f ||
                (_purifyChannel != null && _purifyChannel.IsChannelingPillar))
            {
                _stillCenter = TargetPosition;
                _stillSince = Time.time;
            }
        }

        void FindTarget()
        {
            _nextTargetSearch = Time.time + TargetSearchInterval;
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) Target = go.transform;
        }

        void FixedUpdate()
        {
            bool walking = Current == State.Move && Target != null;
            Vector2 v = walking ? _mover.Velocity(Position, Target.position, _data.MoveSpeed * _status.MoveSpeedMultiplier) : Vector2.zero;
            RigidbodyUtil.SetVelocity(_rb, v);
            WatchStuck(walking && v.sqrMagnitude > 0f);
        }

        void WatchStuck(bool walking)
        {
            var rules = _data.MoveRules;
            bool pressingWall = walking && _body != null && _body.IsTouchingLayers(_wallLayers);
            if (_stuck.Update(Position, pressingWall, Time.time, rules.StuckSeconds, rules.StuckMinMove))
                EnemyMoveLog.Stuck(_data.DisplayName, Position, rules.StuckSeconds, rules.FieldOnlySeconds);
        }

        void LateUpdate()
        {
            if (_motionAnimator == null)
            {
                if (_sprite != null && Target != null) _sprite.flipX = Target.position.x < transform.position.x;
                return;
            }

            Vector2 velocity = _rb.linearVelocity;
            bool walking = Current == State.Move && Target != null && velocity.sqrMagnitude > 0.0001f;
            Vector2 facing = walking ? velocity : TargetPosition - Position;
            if (Current == State.Telegraph || Current == State.Attack) facing = _attackFacing;

            MotionDirection direction = _motionDirection;
            if (facing.sqrMagnitude > 0.0001f)
            {
                direction = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                    ? (facing.x < 0f ? MotionDirection.Left : MotionDirection.Right)
                    : (facing.y > 0f ? MotionDirection.Back : MotionDirection.Front);
            }
            if (direction == _motionDirection && walking == _motionWalking) return;

            float progress = walking && _motionWalking
                ? _motionAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f
                : 0f;
            _motionAnimator.Play($"Base Layer.{(walking ? "Walk" : "Idle")}{direction}", 0, progress);
            _motionDirection = direction;
            _motionWalking = walking;
        }

        IEnumerator IntroRoutine()
        {
            Current = State.Intro;
            Protect(true);
            yield return new WaitForSeconds(_settings.IntroSeconds);
            Protect(false);
            yield return MainLoop();
        }

        // 평소의 흐름: 움직이고 → 패턴을 고르고 → 예고 → 공격 → 회복
        IEnumerator MainLoop()
        {
            while (true)
            {
                Current = State.Move;
                float t = (float)Rng.NextDouble();
                yield return new WaitForSeconds(Mathf.Lerp(_settings.MoveMin, _settings.MoveMax, t) * Haste);
                if (Target == null) continue;
                BossPatternData pattern = _chooser.Pick(this, Vector2.Distance(Position, Target.position));
                if (pattern == null) continue;
                yield return PatternRoutine(pattern);
                if (_pendingStagger <= 0f) continue;
                float wait = _pendingStagger;
                _pendingStagger = 0f;
                Current = State.Stagger;
                yield return new WaitForSeconds(wait);
            }
        }

        IEnumerator PatternRoutine(BossPatternData pattern)
        {
            CurrentPattern = pattern;
            _chooser.MarkUsed(pattern);
            Current = State.Telegraph;
            _attackFacing = TargetPosition - Position;
            BossCast cast = pattern.ShowTelegraph(this);
            float telegraphSeconds = Mathf.Max(EnemyAttackData.MinTelegraph, pattern.Telegraph);
            if (pattern is BossAreaPattern area && area.Burrow)
            {
                float riseSeconds = Mathf.Min(BossBurrowEffect.Duration, telegraphSeconds * 0.5f);
                yield return new WaitForSeconds(telegraphSeconds - riseSeconds);
                // Move only while completely hidden; finish rising exactly when the warning ends.
                if (_burrowEffect != null) _burrowEffect.Sample(1f);
                _rb.position = cast.Aim;
                transform.position = cast.Aim;
                if (_burrowEffect != null) _burrowEffect.Rise(riseSeconds);
                yield return new WaitForSeconds(riseSeconds);
            }
            else yield return new WaitForSeconds(telegraphSeconds);
            HideTelegraphs();

            Current = State.Attack;
            pattern.Perform(this, cast);
            yield return new WaitForSeconds(pattern.Active);

            Current = State.Recover;
            CurrentPattern = null;
            yield return new WaitForSeconds(pattern.Recover * Haste);
        }

        /// <summary>경직(EnemyStatus가 게이지가 찼을 때 부른다). 하던 패턴을 끊는다. 돌고 있는 장치와 드론은 그대로다(데이터로 바꿀 수 있다).</summary>
        public void Stun(float seconds, EnemyBrain.StunReason reason)
        {
            if (Current == State.Intro || Current == State.Transition || Current == State.Stunned || Current == State.Dead) return;
            if (!_settings.StaggerCancelsPattern && (Current == State.Telegraph || Current == State.Attack))
            {
                _pendingStagger = Mathf.Max(_pendingStagger, seconds);
                return;
            }
            InterruptAll();
            if (_settings.StaggerClearsHazards) _hazards.ClearAll();
            StartCoroutine(StaggerRoutine(seconds));
        }

        IEnumerator StaggerRoutine(float seconds)
        {
            Current = State.Stagger;
            yield return new WaitForSeconds(seconds);
            yield return MainLoop();
        }

        // 처음 35% 아래로 내려간 순간 한 번만 전환한다
        void OnDamageReported(EnemyDamageReport report)
        {
            if (IsWeakened || !report.Weakened) return;
            IsWeakened = true;
            _health.HpFloor = 0;
            InterruptAll();
            StartCoroutine(TransitionRoutine());
            WeakenStarted?.Invoke();
        }

        IEnumerator TransitionRoutine()
        {
            Current = State.Transition;
            Protect(true);
            yield return new WaitForSeconds(_settings.TransitionSeconds);
            Protect(false);
            _enraged = true;
            if (Room != null && _settings.PillarPrefab != null) _pillars.Spawn(_settings.PillarPrefab, Room.PillarSpots, _settings);
            Weakened?.Invoke();
            yield return MainLoop();
        }

        // 기둥을 다 끝내면 영구 기절: 공격·피해 없음, 장치·드론·장판을 없앤다
        void EnterPermanentStun()
        {
            InterruptAll();
            _hazards.ClearAll();
            Protect(true);
            Current = State.Stunned;
            PermanentlyStunned?.Invoke();
        }

        /// <summary>쓰러짐·정화 완료(EnemyHealth가 부른다). 처치여도 정화여도 한 번만 온다.</summary>
        public void OnDied()
        {
            InterruptAll();
            _hazards.ClearAll();
            _pillars.Clear();
            if (_body != null) _body.enabled = false;              // 쓰러진 몸이 길을 막지 않게
            Current = State.Dead;
            RigidbodyUtil.SetVelocity(_rb, Vector2.zero);
            if (_motionAnimator != null) _motionAnimator.enabled = false;
            enabled = false;
        }

        // 끌어모으기는 보스를 끌어오지 않고 경직 게이지만 채운다
        public bool TryPull(Vector2 center, float duration, GameObject source, float bossStaggerGauge = -1f) =>
            _status.ApplyPullStagger(bossStaggerGauge, source);

        /// <summary>부른 부하를 등록한다. 부하가 처치되면 알림을 낸다.</summary>
        public void AddMinion(EnemyBrain minion)
        {
            var health = minion.GetComponent<EnemyHealth>();
            health.OnDied.AddListener(() => MinionKilled?.Invoke());
            _hazards.AddMinion(health);
        }

        internal Vector2 FindEmergence(Vector2 target)
        {
            if (Physics2D.OverlapCircle(target, _data.BodyRadius, _wallLayers) == null) return target;
            for (int i = 0; i < 8; i++)
            {
                Vector2 candidate = target + MathUtil.Rotate(Vector2.right, i * 45f) * _data.BodyRadius;
                if (Physics2D.OverlapCircle(candidate, _data.BodyRadius, _wallLayers) == null &&
                    Physics2D.Linecast(target, candidate, _wallLayers).collider == null) return candidate;
            }
            return Position;
        }

        internal void EmergeAt(Vector2 position)
        {
            _rb.position = position;
            transform.position = position;
            SetBurrow(false);
        }

        internal void SetBurrow(bool hidden)
        {
            if (IsBurrowed == hidden) return;
            IsBurrowed = hidden;
            Protect(hidden);
            _body.enabled = !hidden;
            if (hidden && _sprite != null)
            {
                if (_burrowEffect == null) _burrowEffect = gameObject.AddComponent<BossBurrowEffect>();
                float seconds = Mathf.Min(BossBurrowEffect.Duration,
                    Mathf.Max(EnemyAttackData.MinTelegraph, CurrentPattern != null ? CurrentPattern.Telegraph : 1f) * 0.5f);
                if (!_burrowEffect.Sink(_sprite, _settings.Fx, seconds)) _sprite.enabled = false;
            }
            else
            {
                if (_burrowEffect != null) _burrowEffect.Cancel();
                if (_sprite != null) _sprite.enabled = true;
            }
        }

        void Protect(bool on)
        {
            _health.Invulnerable = on;
            _status.GaugeLocked = on;
        }

        void InterruptAll()
        {
            StopAllCoroutines();
            SetBurrow(false);
            HideTelegraphs();
            CurrentPattern = null;
            _pendingStagger = 0f;
        }

        void HideTelegraphs()
        {
            foreach (AttackTelegraph telegraph in _telegraphs)
                if (telegraph != null) telegraph.Hide();
        }
    }
}
