using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AniWay
{
    /// <summary>적의 행동 = 상태 머신. 한 번에 한 상태에만 있고, 정해진 조건에서만 다음 상태로 간다.
    /// Spawn(0.5초 무해) → Chase(다가감) → Telegraph(예고) → Attack(실행) → Recover(빈틈) → Chase …
    /// 맞기만 해서는 예고·공격이 끊기지 않는다. 끊는 것은 마비와 약해지는 순간의 비틀거림(D17, 보스는 경직) — 모두 Stun을 부른다. 맞아도 밀리지 않는다 — 넉백은 바람 상태 효과(SFR-008)라서 EnemyStatus가 받고, 하던 공격은 끊지 않는다.
    /// 따라가기 계산은 EnemyChase(곧장 못 가면 거리 지도를 따라 돌아간다). 공격은 실제로 맞힐 수 있을 때만 고른다(EnemyAttackChooser).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBrain : MonoBehaviour, IEnemyBody, IPullReceiver, ICombatState
    {
        public enum State { Spawn, Chase, Telegraph, Attack, Recover, Stunned, Dead }
        /// <summary>멈춘(Stunned) 이유: 마비 · 약해짐 비틀거림(D17) · 보스 경직 · 돌진 벽 박힘.</summary>
        public enum StunReason { Paralyze, WeakenStagger, BossStagger, WallHit }
        const float TargetSearchInterval = 0.5f;
        static readonly int Moving = Animator.StringToHash("Moving");
        [SerializeField] EnemyData _data;
        [SerializeField] AttackTelegraph _telegraph;
        [SerializeField] SpriteRenderer _sprite;              // 바라보는 쪽으로 뒤집기용 (없어도 된다)
        [SerializeField] LayerMask _targetLayers;             // 플레이어 층
        [SerializeField] LayerMask _wallLayers;               // 벽 층 (투사체가 사라지는 곳)
        /// <summary>살아 있는 적 전부 (개발자 모드·웨이브 판정용). FindObjectsOfType을 매번 부르지 않으려고 직접 관리한다.</summary>
        public static readonly List<EnemyBrain> All = new List<EnemyBrain>();
        Rigidbody2D _rb;
        Animator _animator;
        EnemyAttackMotion _attackMotion;
        bool _walking;
        Collider2D _body;
        RaycastHit2D[] _chargeObstacles;
        EnemyStatus _status;          // 상태 효과(젖음·속박). 없어도 된다
        EnemyHealth _health;
        EnemyPullMotion _pull;
        EnemyChase _chase;            // 따라가기 계산(벽 돌아가기·물러나기)
        EnemyAttackChooser _attacks;  // 공격 고르기와 재사용 대기
        float _stateUntil;            // Spawn·Stunned가 끝나는 시각
        float _moveStartAt;           // 스폰 뒤 움직이기 시작하는 시각(공격은 Spawn이 끝나야 한다)
        float _nextTargetSearch;
        float _pendingStun;           // 공격이 끝난 뒤 걸릴 빈틈(돌진이 벽에 부딪힌 경우) — 행동 불가 시간
        Coroutine _attackRoutine;
        EnemyAttackData _currentAttack;   // 지금 하는 공격(돌진·도약 중엔 넉백을 받지 않는다 — D14)
        int _currentIndex = -1;       // 지금 하는 공격의 번호(끊겼을 때 재사용 대기를 걸 공격)
        float _attackRestUntil;       // 끊긴 뒤 이 시각까지는 새 공격을 고르지 않는다(걷기는 한다)
        Collider2D _passingBody;      // 돌진 중 잠깐 통과하는 몸 (끝나면 되돌린다)
        public EnemyData Data => _data;
        /// <summary>몸 그림(머리 위 표시의 높이를 잴 때 쓴다). 없을 수 있다.</summary>
        public SpriteRenderer BodySprite => _sprite;
        public State Current { get; private set; }
        public bool IsBoss => _data != null && _data.IsBoss;
        public bool IsTelegraphing => Current == State.Telegraph;
        /// <summary>마지막 멈춤의 이유. 여러 정지가 겹치면 가장 늦게 끝나는 쪽.</summary>
        public StunReason LastStunReason { get; private set; }
        /// <summary>예고·공격 중인 공격의 이름(없으면 빈 글자).</summary>
        public string CurrentAttackName => _currentAttack != null ? _currentAttack.AttackName : "";
        public Transform Target { get; private set; }
        // 소환한 보스가 클리어될 때 비행 중인 탄도 회수할 수 있게 연결합니다.
        internal BossHazards SummonerHazards { get; set; }
        public LayerMask TargetLayers => _targetLayers;
        public LayerMask WallLayers => _wallLayers;
        public LayerMask GroundObstacleLayers => _wallLayers.value | SwampTerrain.Mask;
        /// <summary>예고 그림. 공격 데이터가 실행 중에도 표시를 이어 가고 싶을 때(껍질 숨기) 쓴다.</summary>
        public AttackTelegraph Telegraph => _telegraph;
        public Vector2 Position => _rb.position;
        /// <summary>바라보는 방향(길이 1). 예고를 시작하면 조준 방향으로 고정된다.</summary>
        public Vector2 Facing { get; private set; } = Vector2.right;
        /// <summary>공격(Attack 상태) 중에 공격 데이터가 몸을 움직이고 싶을 때 정하는 속도(돌진). FixedUpdate가 적용한다.</summary>
        public Vector2 AttackVelocity { get; set; }
        /// <summary>마지막으로 벽 층에 부딪힌 시각. 돌진이 '이번 돌진 중에 벽에 닿았나'를 본다.</summary>
        public float WallHitTime { get; private set; } = -1f;
        /// <summary>지금 공격의 예고를 시작한 자리. 바닥 지점 공격(포물선 착탄·도약 착지)은 넉백으로 밀려도 이 자리 기준으로 떨어진다.</summary>
        public Vector2 AttackOrigin { get; private set; }
        /// <summary>지금 공격의 예고를 시작한 뒤 지난 시간(초). 던진 탄·껍질의 원이 예고에서 찬 만큼 이어서 차게 넘긴다.</summary>
        internal float TelegraphElapsed => Time.time - _telegraphStartedAt;
        float _telegraphStartedAt;
        /// <summary>돌진·도약처럼 몸이 움직이는 공격을 하는 중 — 넉백을 받지 않는다(D14, 밸런스표 초기값).</summary>
        public bool IsSuperArmor => Current == State.Attack && _currentAttack != null && _currentAttack.MovesBody;
        /// <summary>공격 피해에 곱하는 난이도 배율. 보스 공격에는 곱하지 않는다.</summary>
        private EnemyDifficulty _spawnDifficulty;
        internal EnemyDifficulty Difficulty => _spawnDifficulty != null ? _spawnDifficulty : _data.Difficulty;
        public float DamageMultiplier => _data.IsBoss || Difficulty == null ? 1f : Difficulty.DamageMultiplier;

        internal void ApplySpawnDifficulty(EnemyDifficulty difficulty)
        {
            if (difficulty == null) return;
            _spawnDifficulty = difficulty;
            GetComponent<EnemyHealth>().RefreshSpawnHp();
        }

        internal bool CanGuard => _health != null && _health.CanGuard;
        bool IsRooted => _status != null && _status.IsRooted;
        bool IsWeakened => _health != null && _health.IsWeakened;
        // D17: 약해진 잡몹은 예고·회복·재사용 시간이 ×1/공격 속도로 길어진다(0.7 → 약 1.43배). 보스는 그대로
        float AttackTimeScale => IsWeakened && !_data.IsBoss ? 1f / _data.WeakenedAttackSpeed : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _body = GetComponent<Collider2D>();
            _status = GetComponent<EnemyStatus>();
            _health = GetComponent<EnemyHealth>();
            if (_sprite != null) _sprite.TryGetComponent(out _animator);
            if (_data == null || _telegraph == null)
            {
                Debug.LogError($"{name}: EnemyBrain의 Data·Telegraph를 인스펙터에서 연결해야 한다", this);
                enabled = false;
                return;
            }
            if (_data.BodyRadius <= 0f || _data.MoveRules == null)
            {
                Debug.LogError($"{name}: {_data.name}의 몸 반지름·이동 규칙이 비어 있다. 메뉴 AniWay → 이동 시험 코스 만들기를 한 번 누른다", this);
                enabled = false;
                return;
            }
            // 몸의 반지름과 재질은 데이터 값을 쓴다. 콜라이더는 끄지 않는다(정화 판정이 쓴다)
            if (_body is CircleCollider2D circle) circle.radius = _data.BodyRadius;
            if (_body != null) _body.sharedMaterial = _data.MoveRules.BodyMaterial;
            _pull = new EnemyPullMotion(this, _rb, _body, _health, _status);
            _chase = new EnemyChase(_body, GroundObstacleLayers, _data);
            _attacks = new EnemyAttackChooser(this, _data);
            if (!_data.IsBoss && _animator != null) _attackMotion = new EnemyAttackMotion(_animator);
            Current = State.Spawn;
            _stateUntil = Time.time + _data.SpawnGrace;
            _moveStartAt = Time.time + Random.Range(_data.MoveStartDelayMin, _data.MoveStartDelayMax);
        }

        void OnEnable() => All.Add(this);
        void OnDisable()
        {
            All.Remove(this);
            _attackMotion?.Stop(false);
        }

        void Update()
        {
            if (Target == null && Time.time >= _nextTargetSearch) FindTarget();

            switch (Current)
            {
                case State.Spawn:
                case State.Stunned:
                    if (Time.time >= _stateUntil) Current = State.Chase;
                    break;
                case State.Chase:
                    TryStartAttack();
                    break;
            }
        }

        // 물리 이동은 FixedUpdate에서. 걸을 수 있으면 다가가고(젖음이면 느리게), 공격 중에는 공격 데이터가 정한 속도(돌진)로, 나머지는 멈춘다
        void FixedUpdate()
        {
            Vector2 v = Vector2.zero;
            bool walking = CanWalk();
            if (walking) v = ChaseVelocity();
            else if (Current == State.Attack) v = AttackVelocity;   // 돌진은 도중에 속박이 걸려도 끝까지 간다
            bool beingPulled = _pull.TryGetVelocity(out Vector2 pulled);
            bool beingPurified = _health != null && _health.PurificationSpeed < 1f;
            if (beingPulled) v = pulled;
            else if (_health != null) v *= _health.PurificationSpeed;
            if (!beingPulled && Current == State.Attack && _currentAttack is ChargeAttackData && v.sqrMagnitude > 0f)
                v = LimitChargeAgainstTerrain(v);
            _walking = walking && !beingPulled && v.sqrMagnitude > 0.0001f;
            // 끌려가거나 정화로 느려진 동안은 끼임으로 세지 않는다
            _chase.WatchStuck(Position, walking && v.sqrMagnitude > 0f && !beingPulled && !beingPurified);
            RigidbodyUtil.SetVelocity(_rb, v);
            // 끼임 구조(잡몹만): 추격 중 오래 못 움직이면 가까운 빈칸으로. 등장·속박·예고·공격·당김·정화 중은 세지 않는다
            _chase.Rescue(_rb, Target, walking && Current == State.Chase && !IsBoss && !beingPulled && !beingPurified, v.sqrMagnitude > 0f);
        }

        // 걷기: 추격 중이거나, 스폰 중이라도 움직이기 시작할 시각이 지났으면. 속박 중엔 못 걷는다(남은 속박 시간 동안)
        bool CanWalk() => Target != null && !IsRooted && (Current == State.Chase || (Current == State.Spawn && Time.time >= _moveStartAt));

        // 따라가기 속도(EnemyChase가 계산한다). 젖음이면 느리게, 약해지면 물러나지 않는다(D17)
        Vector2 ChaseVelocity()
        {
            Vector2 to = (Vector2)Target.position - Position;
            if (to.sqrMagnitude > 0.0001f) Facing = to.normalized;
            float speed = _data.MoveSpeed * (_status != null ? _status.MoveSpeedMultiplier : 1f);
            bool canAttack = to.sqrMagnitude <= _data.StopDistance * _data.StopDistance &&
                _attacks.HasReachableAttack(Target.position);
            return _chase.Velocity(Position, Target.position, Facing, speed, !IsWeakened, canAttack);
        }

        /// <summary>나와 point 사이에 벽이 있나(가는 선 하나로 본다). 근접·직선·파동처럼 굵기 없이 판정하는 공격이 쓴다.</summary>
        public bool WallBetween(Vector2 point) => Physics2D.Linecast(Position, point, _wallLayers).collider != null;

        void TryStartAttack()
        {
            if (Target == null || Time.time < _attackRestUntil) return;
            int pick = _attacks.Pick(Target.position, IsRooted);
            if (pick >= 0) _attackRoutine = StartCoroutine(AttackRoutine(pick));
        }

        // 공격 한 번의 흐름. 조준은 예고를 시작하는 순간 고정한다 → 플레이어가 보고 피할 수 있다
        IEnumerator AttackRoutine(int index)
        {
            var atk = _data.Attacks[index];
            _currentAttack = atk;
            _currentIndex = index;
            float startedAt = Time.time;
            yield return TelegraphAndPerform(atk, atk.Telegraph);
            // 엘리트 돌진 2연속: 벽에 안 박혔고 그 순간 다시 쓸 수 있으면 짧은 예고로 한 번 더(EliteEnemy가 정한다)
            if (EliteEnemy.ChargesAgain(this, atk, startedAt, out float again)) yield return TelegraphAndPerform(atk, again, isFollowupCharge: true);
            _currentAttack = null;
            _currentIndex = -1;
            _attacks.StartCooldown(index, atk.Cooldown * AttackTimeScale);   // 재사용 대기는 공격이 끝난 순간부터 센다

            if (_pendingStun > 0f)                              // 돌진이 벽에 부딪힘 → 회복 대신 빈틈(행동 불가)
            {
                float s = _pendingStun;
                _pendingStun = 0f;
                _attackRoutine = null;
                Stun(s, StunReason.WallHit);
                yield break;
            }

            Current = State.Recover;
            yield return new WaitForSeconds(atk.Recovery * AttackTimeScale);

            _attackRoutine = null;
            Current = State.Chase;
        }

        // 예고(조준을 이때 고정) → 실행. 엘리트 돌진은 이 둘을 한 번 더 한다
        IEnumerator TelegraphAndPerform(EnemyAttackData atk, float telegraphSeconds, bool isFollowupCharge = false)
        {
            AttackOrigin = Position;
            Vector2 aimPoint = Target.position;
            Vector2 aimDir = aimPoint - Position;
            aimDir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : Facing;
            Facing = aimDir;

            Current = State.Telegraph;
            _telegraphStartedAt = Time.time;
            _telegraph.SetAnimalWarning(_data.Element, bossPreview: _data.IsBoss);
            atk.ShowTelegraph(_telegraph, this, aimDir, aimPoint);
            float windupDuration = telegraphSeconds * AttackTimeScale;
            _telegraph.FillOver(windupDuration + atk.HitDelay);   // 예고 안쪽이 실제로 맞는 순간에 한 번 꽉 차게(포물선·껍질은 그 뒤 원이 이어서 찬다)
            _attackMotion?.PlayWindup(atk, windupDuration, isFollowupCharge);
            yield return new WaitForSeconds(windupDuration);
            if (!atk.KeepsTelegraphUntilHit)
            {
                if (atk.HitDelay <= 0f) _telegraph.CompleteAnimalWarning();
                else _telegraph.Hide();
            }

            Current = State.Attack;
            AttackVelocity = Vector2.zero;
            if (!(atk is ShellAttackData)) PlayAttackMotion(atk);
            yield return atk.Perform(this, aimDir, aimPoint);
            AttackVelocity = Vector2.zero;
            RestoreBody();
        }

        /// <summary>공격 데이터가 "이 공격이 끝나면 잠깐 행동 불가로 만들어 달라"고 요청한다(벽 충돌). 공격 코루틴 안에서 Stun을 직접 부르면 자기 자신이 끊기므로 이렇게 한다.</summary>
        public void RequestStun(float seconds) => _pendingStun = Mathf.Max(_pendingStun, seconds);

        /// <summary>도약처럼 공격 데이터가 몸을 직접 옮길 때.</summary>
        public void MoveTo(Vector2 position) => _rb.MovePosition(position);

        /// <summary>돌진 중에 대상의 몸을 통과한다(서로 밀지 않는다). 공격이 끝나거나 끊기면 RestoreBody로 되돌린다.</summary>
        public void PassThrough(Collider2D other)
        {
            RestoreBody();
            if (_body == null || other == null) return;
            Physics2D.IgnoreCollision(_body, other, true);
            _passingBody = other;
        }

        public void RestoreBody()
        {
            if (_body != null && _passingBody != null) Physics2D.IgnoreCollision(_body, _passingBody, false);
            _passingBody = null;
        }

        /// <summary>몸 충돌 켜고 끄기. 공중(도약)에서는 끈다.</summary>
        public void SetBodySolid(bool solid)
        {
            if (_body != null) _body.enabled = solid;
        }

        /// <summary>연출용 높이. 스프라이트가 자식 오브젝트면 위로 띄우고, 루트에 있으면 커졌다 작아지는 것으로 대신한다.</summary>
        public void SetVisualHeight(float height)
        {
            if (_sprite == null) return;
            if (_sprite.transform != transform) _sprite.transform.localPosition = new Vector3(0f, height, 0f);
            else _sprite.transform.localScale = Vector3.one * (1f + height * 0.25f);
        }

        Vector2 LimitChargeAgainstTerrain(Vector2 velocity)
        {
            if (_body == null || !_body.enabled) return velocity;

            const float padding = 0.01f;
            float speed = velocity.magnitude;
            float distance = speed * Time.fixedDeltaTime;
            Vector2 direction = velocity / speed;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(GroundObstacleLayers);
            _chargeObstacles ??= new RaycastHit2D[8];
            int count = _body.Cast(direction, filter, _chargeObstacles, distance + padding);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = _chargeObstacles[i];
                if (hit.distance <= 0f)
                {
                    // A cast beginning at a wall can report a hit even when moving along it.
                    Vector2 center = _body.bounds.center;
                    Vector2 towardWall = hit.collider.ClosestPoint(center) - center;
                    if (towardWall.sqrMagnitude > 0.000001f &&
                        Vector2.Dot(direction, towardWall.normalized) <= 0.01f) continue;
                }
                WallHitTime = Time.time;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - padding));
            }
            return direction * (distance / Time.fixedDeltaTime);
        }

        // 벽 층에 부딪힌 시각을 기록한다 (돌진이 본다)
        void OnCollisionEnter2D(Collision2D collision)
        {
            if ((GroundObstacleLayers.value & (1 << collision.gameObject.layer)) != 0) WallHitTime = Time.time;
        }

        /// <summary>행동 정지: 예고·공격을 즉시 취소하고 seconds 동안 아무것도 못 한다.
        /// 마비(상태 효과·감지 파동), 약해짐 비틀거림(D17), 보스 경직, 돌진 벽 빈틈이 부른다. reason은 시험 화면에 보여 줄 이유.</summary>
        public void Stun(float seconds, StunReason reason)
        {
            if (Current == State.Dead) return;
            InterruptAttack(Time.time + seconds);
            AttackVelocity = Vector2.zero;
            SetBodySolid(true);
            SetVisualHeight(0f);
            float until = Time.time + seconds;   // 이미 멈춰 있으면 긴 쪽을 따르고, 그 정지의 이유를 기록한다
            if (Current != State.Stunned || until >= _stateUntil) { _stateUntil = until; LastStunReason = reason; }
            Current = State.Stunned;
        }

        /// <summary>쓰러짐·정화 완료(EnemyHealth가 부른다, D5): 모든 행동을 멈추고 몸 충돌을 끈다. 흐려지며 사라지는 것은 EnemyHealth가 한다.</summary>
        public void OnDied()
        {
            CancelAttack();
            AttackVelocity = Vector2.zero;
            SetBodySolid(false);                              // 몸 충돌을 바로 끈다 — 쓰러진 몸이 길을 막거나 밀려 미끄러지지 않게
            SetVisualHeight(0f);
            Current = State.Dead;
            RigidbodyUtil.SetVelocity(_rb, Vector2.zero);     // 부딪힐 몸이 없으니 사라질 때까지 그 자리에 있다
            if (_animator != null) _animator.enabled = false;
            enabled = false;
        }

        public bool TryPull(Vector2 center, float duration, GameObject source, float bossStaggerGauge = -1f) => _pull != null && _pull.TryStart(center, duration, source, bossStaggerGauge);

        public void SetTarget(Transform target) => Target = target;

        internal void PlayAttackMotion(EnemyAttackData attack) => _attackMotion?.Play(attack);

        internal void CancelShellAttack()
        {
            if (_currentAttack is not ShellAttackData) return;
            InterruptAttack(Time.time);
            Current = State.Chase;
        }

        // 끊긴 공격도 재사용 대기를 시작하고, 멈춤이 끝난 뒤 그 공격의 회복 시간만큼은 새 공격을 고르지 않는다
        // (마비가 풀리자마자 같은 예고를 다시 시작하지 않게). resumeAt = 멈춤이 끝나는 시각
        void InterruptAttack(float resumeAt)
        {
            if (_currentAttack != null && _currentIndex >= 0)
            {
                _attacks.StartCooldown(_currentIndex, _currentAttack.Cooldown * AttackTimeScale);
                _attackRestUntil = Mathf.Max(_attackRestUntil, resumeAt + _currentAttack.Recovery * AttackTimeScale);
            }
            CancelAttack();
        }

        void CancelAttack()
        {
            if (_attackRoutine != null)
            {
                StopAllCoroutines();   // 바깥 공격 코루틴과, Unity가 따로 돌리는 안쪽 Perform까지 같이 멈춘다(두뇌의 코루틴은 공격뿐)
                _attackRoutine = null;
            }
            _currentAttack = null;
            _currentIndex = -1;
            _attackMotion?.Stop(false);
            if (_telegraph != null) _telegraph.Hide();
            RestoreBody();
        }

        // 대상 = "Player" 태그가 붙은 공통 플레이어 몸체(교대해도 같은 오브젝트 — 팀 기준 5.3).
        // 대상이 없을 때만 0.5초마다 찾는다(플레이어가 적보다 늦게 생겨도 찾아낸다)
        void FindTarget()
        {
            _nextTargetSearch = Time.time + TargetSearchInterval;
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) Target = go.transform;
        }

        void LateUpdate()
        {
            if (_sprite != null && Mathf.Abs(Facing.x) > 0.01f) _sprite.flipX = Facing.x < 0f;
            bool moving = _walking && CanWalk() && _rb.linearVelocity.sqrMagnitude > 0.0001f;
            _attackMotion?.Tick(moving);
            if (_animator != null) _animator.SetBool(Moving, moving);
        }

        // 씬 뷰에서 선택하면 멈춤 거리(노랑)와 공격 사거리(빨강)를 보여 준다
        void OnDrawGizmosSelected() => EnemyGizmos.DrawRanges(transform.position, _data);
    }
}
