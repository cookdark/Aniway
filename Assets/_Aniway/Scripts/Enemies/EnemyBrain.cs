using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>적의 행동 = 상태 머신. 한 번에 한 상태에만 있고, 정해진 조건에서만 다음 상태로 간다.
    /// Spawn(0.5초 무해) → Chase(다가감) → Telegraph(예고) → Attack(실행) → Recover(빈틈) → Chase …
    /// 마비(Stun)는 예고·공격을 끊는다. 맞아도 밀리지 않는다 — 넉백은 바람 상태 효과(SFR-008)라서 따로 받는다.
    /// 따라가기: 벽이 가리지 않으면 직선으로, 가리면 방의 거리 지도(NavGrid)를 따라 돌아간다. 벽이 가리면 공격도 시작하지 않는다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBrain : MonoBehaviour
    {
        public enum State { Spawn, Chase, Telegraph, Attack, Recover, Stunned, Dead }

        const float TargetSearchInterval = 0.5f;

        [SerializeField] EnemyData _data;
        [SerializeField] AttackTelegraph _telegraph;
        [SerializeField] SpriteRenderer _sprite;              // 바라보는 쪽으로 뒤집기용 (없어도 된다)
        [SerializeField] LayerMask _targetLayers;             // 플레이어 층
        [SerializeField] LayerMask _wallLayers;               // 벽 층 (투사체가 사라지는 곳)

        /// <summary>살아 있는 적 전부 (개발자 모드·웨이브 판정용). FindObjectsOfType을 매번 부르지 않으려고 직접 관리한다.</summary>
        public static readonly List<EnemyBrain> All = new List<EnemyBrain>();

        Rigidbody2D _rb;
        Collider2D _body;
        float[] _cooldownUntil;       // 공격 목록과 같은 순서. 이 시각이 지나야 다시 쓸 수 있다
        float _stateUntil;            // Spawn·Stunned가 끝나는 시각
        float _nextTargetSearch;
        float _pendingStun;           // 공격이 끝난 뒤 걸릴 빈틈(돌진이 벽에 부딪힌 경우) — 행동 불가 시간
        Coroutine _attackRoutine;
        Collider2D _passingBody;      // 돌진 중 잠깐 통과하는 몸 (끝나면 되돌린다)
        NavGrid _grid;                // 내가 있는 방의 길찾기 격자 (없으면 직선으로만 다가간다)
        readonly List<int> _usable = new List<int>();

        public EnemyData Data => _data;
        public State Current { get; private set; }
        public Transform Target { get; private set; }
        public LayerMask TargetLayers => _targetLayers;
        public LayerMask WallLayers => _wallLayers;
        /// <summary>예고 그림. 공격 데이터가 실행 중에도 표시를 이어 가고 싶을 때(포물선 투사체) 쓴다.</summary>
        public AttackTelegraph Telegraph => _telegraph;
        public Vector2 Position => _rb.position;
        /// <summary>바라보는 방향(길이 1). 예고를 시작하면 조준 방향으로 고정된다.</summary>
        public Vector2 Facing { get; private set; } = Vector2.right;
        /// <summary>공격(Attack 상태) 중에 공격 데이터가 몸을 움직이고 싶을 때 정하는 속도(돌진). FixedUpdate가 적용한다.</summary>
        public Vector2 AttackVelocity { get; set; }
        /// <summary>마지막으로 벽 층에 부딪힌 시각. 돌진이 '이번 돌진 중에 벽에 닿았나'를 본다.</summary>
        public float WallHitTime { get; private set; } = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _body = GetComponent<Collider2D>();
            if (_data == null || _telegraph == null)
            {
                Debug.LogError($"{name}: EnemyBrain의 Data·Telegraph를 인스펙터에서 연결해야 한다", this);
                enabled = false;
                return;
            }
            _cooldownUntil = new float[_data.Attacks.Length];
            Current = State.Spawn;
            _stateUntil = Time.time + _data.SpawnGrace;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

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

        // 물리 이동은 FixedUpdate에서. 추격 중에는 다가가고, 공격 중에는 공격 데이터가 정한 속도(돌진)로, 나머지는 멈춘다
        void FixedUpdate()
        {
            Vector2 v = Vector2.zero;
            if (Current == State.Chase && Target != null) v = ChaseVelocity();
            else if (Current == State.Attack) v = AttackVelocity;
            RigidbodyUtil.SetVelocity(_rb, v);
        }

        // 따라가기(D1-B2): 벽이 가리지 않으면 직선으로, 가리면 거리 지도를 따라 돌아간다.
        // 보이고 멈춤 거리 안이면 멈춘다. 원거리형은 너무 가까우면 거리 지도에서 숫자가 커지는 칸으로 물러난다(벽을 등지지 않게)
        Vector2 ChaseVelocity()
        {
            Vector2 target = Target.position;
            Vector2 to = target - Position;
            float d = to.magnitude;
            if (d > 0.01f) Facing = to / d;
            bool sees = CanSee(target);
            if (sees && _data.RetreatDistance > 0f && d < _data.RetreatDistance)
            {
                if (TryStepAlongField(target, true, out Vector2 back)) return back * _data.MoveSpeed;
                return _grid == null ? -Facing * _data.MoveSpeed : Vector2.zero;   // 격자가 없으면 그냥 뒤로, 구석이면 그 자리
            }
            if (sees && d <= _data.StopDistance) return Vector2.zero;
            if (sees) return Facing * _data.MoveSpeed;
            if (TryStepAlongField(target, false, out Vector2 step)) return step * _data.MoveSpeed;
            return Facing * _data.MoveSpeed;                                       // 격자가 없으면 예전처럼 직선
        }

        // 거리 지도에서 다음 칸 쪽 방향(길이 1). away면 플레이어에게서 멀어지는 쪽. 격자가 없거나 갈 칸이 없으면 false
        bool TryStepAlongField(Vector2 target, bool away, out Vector2 dir)
        {
            dir = Vector2.zero;
            if (_grid == null || !_grid.Contains(Position)) _grid = NavGrid.Find(Position);
            if (_grid == null) return false;
            _grid.UpdateField(target);
            if (!_grid.TryGetStep(Position, away, out Vector2 next) || (next - Position).sqrMagnitude < 0.0001f) return false;
            dir = (next - Position).normalized;
            return true;
        }

        /// <summary>내 몸 크기의 원을 point까지 밀어 봐서 벽에 안 걸리면 true(그대로 직선으로 갈 수 있다).</summary>
        bool CanSee(Vector2 point)
        {
            Vector2 to = point - Position;
            if (to.sqrMagnitude < 0.0001f) return true;
            float radius = _body != null ? _body.bounds.extents.x * 0.9f : 0.2f;
            return Physics2D.CircleCast(Position, radius, to.normalized, to.magnitude, _wallLayers).collider == null;
        }

        /// <summary>나와 point 사이에 벽이 있나(가는 선 하나로 본다). 벽 너머 공격을 막는 데 쓴다.</summary>
        public bool WallBetween(Vector2 point) => Physics2D.Linecast(Position, point, _wallLayers).collider != null;

        // 쓸 수 있는 공격(재사용 대기 끝 + 사거리 안)을 모아 그중 하나를 무작위로 고른다
        void TryStartAttack()
        {
            if (Target == null || _data.Attacks.Length == 0) return;
            float d = Vector2.Distance(Position, Target.position);
            bool wall = WallBetween(Target.position);           // 벽이 가리면 벽을 넘는 공격(포물선)만 쓸 수 있다
            _usable.Clear();
            for (int i = 0; i < _data.Attacks.Length; i++)
            {
                var atk = _data.Attacks[i];
                if (atk != null && Time.time >= _cooldownUntil[i] && atk.InRange(d) && (!wall || atk.IgnoresWalls)) _usable.Add(i);
            }
            if (_usable.Count == 0) return;
            int pick = _usable[Random.Range(0, _usable.Count)];
            _attackRoutine = StartCoroutine(AttackRoutine(pick));
        }

        // 공격 한 번의 흐름. 조준은 예고를 시작하는 순간 고정한다 → 플레이어가 보고 피할 수 있다
        IEnumerator AttackRoutine(int index)
        {
            var atk = _data.Attacks[index];
            Vector2 aimPoint = Target.position;
            Vector2 aimDir = aimPoint - Position;
            aimDir = aimDir.sqrMagnitude > 0.0001f ? aimDir.normalized : Facing;
            Facing = aimDir;

            Current = State.Telegraph;
            atk.ShowTelegraph(_telegraph, this, aimDir, aimPoint);
            yield return new WaitForSeconds(atk.Telegraph);
            _telegraph.Hide();

            Current = State.Attack;
            AttackVelocity = Vector2.zero;
            yield return atk.Perform(this, aimDir, aimPoint);
            AttackVelocity = Vector2.zero;
            RestoreBody();
            _cooldownUntil[index] = Time.time + atk.Cooldown;   // 재사용 대기는 공격이 끝난 순간부터 센다

            if (_pendingStun > 0f)                              // 돌진이 벽에 부딪힘 → 회복 대신 빈틈(행동 불가)
            {
                float s = _pendingStun;
                _pendingStun = 0f;
                _attackRoutine = null;
                Stun(s);
                yield break;
            }

            Current = State.Recover;
            yield return new WaitForSeconds(atk.Recovery);

            _attackRoutine = null;
            Current = State.Chase;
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

        // 벽 층에 부딪힌 시각을 기록한다 (돌진이 본다)
        void OnCollisionEnter2D(Collision2D collision)
        {
            if ((_wallLayers.value & (1 << collision.gameObject.layer)) != 0) WallHitTime = Time.time;
        }

        /// <summary>마비: 예고·공격을 즉시 취소하고 seconds 동안 아무것도 못 한다. (감지 파동·전기 상태 효과가 부른다)</summary>
        public void Stun(float seconds)
        {
            if (Current == State.Dead) return;
            CancelAttack();
            AttackVelocity = Vector2.zero;
            SetBodySolid(true);
            SetVisualHeight(0f);
            Current = State.Stunned;
            _stateUntil = Time.time + seconds;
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
            enabled = false;
        }

        public void SetTarget(Transform target) => Target = target;

        void CancelAttack()
        {
            if (_attackRoutine != null)
            {
                StopAllCoroutines();   // 바깥 공격 코루틴과, Unity가 따로 돌리는 안쪽 Perform까지 같이 멈춘다(두뇌의 코루틴은 공격뿐)
                _attackRoutine = null;
            }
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
        }

        // 씬 뷰에서 선택하면 멈춤 거리(노랑)와 공격 사거리(빨강)를 보여 준다
        void OnDrawGizmosSelected()
        {
            if (_data == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _data.StopDistance);
            Gizmos.color = Color.red;
            foreach (var atk in _data.Attacks)
                if (atk != null) Gizmos.DrawWireSphere(transform.position, atk.MaxRange);
        }
    }
}
