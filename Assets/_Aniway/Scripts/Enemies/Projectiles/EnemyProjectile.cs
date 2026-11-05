using UnityEngine;

namespace AniWay
{
    /// <summary>적 투사체 하나. Kinematic Rigidbody2D + 트리거 콜라이더로 움직이고, 플레이어 층에 닿으면 피해, 벽 층에 닿으면 사라진다.
    /// 벽은 매 물리 걸음마다 이번에 갈 거리만큼 탄 크기의 원을 쓸어 봐서(CircleCast) 직접 찾는다(D13-B) — Kinematic 몸은 움직이지 않는 벽과 닿아도 알림을 받지 못한다.
    /// Instantiate/Destroy를 반복하지 않고 ProjectilePool에서 꺼내 쓰고 돌려준다(오브젝트 풀링).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyProjectile : MonoBehaviour
    {
        ProjectileAttackData _data;
        EnemyBrain _owner;
        GameObject _source;          // 쏜 적. 적이 먼저 죽어도 투사체는 끝까지 날아가야 해서 따로 기억한다
        LayerMask _targetLayers, _wallLayers;
        Rigidbody2D _rb;
        Vector2 _dir;
        float _traveled;
        int _damage;                 // 쏠 때 계산한 피해(난이도 배율 포함)
        float _radius;               // 벽을 찾을 때 쓸어 보는 원의 반지름 = 탄 몸 크기

        /// <summary>탄 몸의 반지름(m). 프리팹에서도 읽을 수 있어 공격 전 굵은 확인이 쓴다.</summary>
        public float Radius
        {
            get
            {
                var circle = GetComponent<CircleCollider2D>();
                return circle != null ? circle.radius * Mathf.Abs(transform.lossyScale.x) : 0.1f;
            }
        }

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            var body = GetComponent<Collider2D>();
            _radius = body != null ? body.bounds.extents.x : 0.1f;
        }

        /// <summary>풀에서 꺼낸 직후 호출. 어떤 공격의 투사체인지와 출발점·방향을 받는다.</summary>
        public void Launch(ProjectileAttackData data, EnemyBrain owner, Vector2 start, Vector2 dir)
        {
            _data = data;
            _owner = owner;
            _source = owner.gameObject;
            _targetLayers = owner.TargetLayers;
            _wallLayers = owner.WallLayers;
            _damage = Mathf.RoundToInt(data.Damage * owner.DamageMultiplier);
            _dir = dir.normalized;
            _traveled = 0f;
            _rb.position = start;
            transform.position = start;
            transform.rotation = Quaternion.Euler(0f, 0f, MathUtil.AngleOf(_dir));
        }

        void FixedUpdate()
        {
            if (_data == null) return;

            // 유도: 대상 쪽으로 가고 싶은 각도를 재서, 이번 프레임에 허용된 각도만큼만 튼다
            if (_data.HomingDegreesPerSecond > 0f && _owner != null && _owner.Target != null)
            {
                Vector2 want = (Vector2)_owner.Target.position - _rb.position;
                float maxStep = _data.HomingDegreesPerSecond * Time.fixedDeltaTime;
                float turn = Mathf.Clamp(Vector2.SignedAngle(_dir, want), -maxStep, maxStep);
                _dir = MathUtil.Rotate(_dir, turn);
                transform.rotation = Quaternion.Euler(0f, 0f, MathUtil.AngleOf(_dir));
            }

            Vector2 step = _dir * (_data.Speed * Time.fixedDeltaTime);
            // 벽 판정(D13-B): 이번 걸음에 갈 거리만큼 탄 크기의 원을 미리 쓸어 본다. 벽에 걸리면 그 자리에서 사라진다(빠른 탄도 벽을 건너뛰지 않는다)
            if (Physics2D.CircleCast(_rb.position, _radius, _dir, step.magnitude, _wallLayers).collider != null)
            {
                EnemyMoveLog.BlockedShot(_data.AttackName, _rb.position);
                Finish();
                return;
            }
            _rb.MovePosition(_rb.position + step);
            _traveled += step.magnitude;
            if (_traveled >= _data.MaxDistance) Finish();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_data == null) return;
            int bit = 1 << other.gameObject.layer;                 // 층 번호 → 비트. LayerMask와 &로 포함 여부를 본다
            if ((_wallLayers.value & bit) != 0) { Finish(); return; }   // 움직이는 벽이 생기면 여기서도 잡힌다(평소의 벽은 FixedUpdate의 CircleCast가 찾는다)
            if ((_targetLayers.value & bit) == 0) return;

            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;
            target.TakeDamage(new DamageInfo
            {
                Amount = _damage,
                Element = _data.Element,
                AttackName = _data.AttackName,
                Source = _source,
            });
            Finish();
        }

        void Finish()
        {
            _data = null;
            ProjectilePool.Release(this);
        }
    }
}
