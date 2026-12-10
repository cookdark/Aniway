using UnityEngine;

namespace AniWay
{
    /// <summary>적 투사체 하나. Kinematic Rigidbody2D + 트리거 콜라이더로 움직이고, 플레이어 층에 닿으면 피해, 벽 층에 닿으면 사라진다.
    /// 벽은 매 물리 걸음마다 이번에 갈 거리만큼 탄 크기의 원을 쓸어 봐서(CircleCast) 직접 찾는다(D13-B) — Kinematic 몸은 움직이지 않는 벽과 닿아도 알림을 받지 못한다.
    /// Instantiate/Destroy를 반복하지 않고 ProjectilePool에서 꺼내 쓰고 돌려준다(오브젝트 풀링).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyProjectile : MonoBehaviour
    {
        ProjectileShot _shot;
        BossHazards _bossHazards;     // 이번 발사가 끝나면 목록에서도 빼서 재사용된 탄에 영향을 주지 않습니다.
        bool _flying;
        Rigidbody2D _rb;
        Vector2 _dir;
        float _traveled;
        FrameFx _attackArt;
        SpriteRenderer _baseVisual;
        bool _baseVisualEnabled;
        float _radius;               // 벽을 찾을 때 쓸어 보는 원의 반지름 = 탄 몸 크기

        /// <summary>탄의 시작과 종료를 연출에 알립니다. 강제로 회수하면 종료 위치가 없습니다.</summary>
        internal static event System.Action<EnemyProjectile> AnyLaunched;
        internal static event System.Action<EnemyProjectile, Vector2?> AnyFinished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AnyLaunched = null; AnyFinished = null; }

        internal GameObject Source => _shot.Source;
        internal bool HitTarget { get; private set; }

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
            _baseVisual = GetComponent<SpriteRenderer>();
            _baseVisualEnabled = _baseVisual != null && _baseVisual.enabled;
            var body = GetComponent<Collider2D>();
            _radius = body != null ? body.bounds.extents.x : 0.1f;
        }

        /// <summary>풀에서 꺼낸 직후 호출. 탄 값과 출발점·방향을 받는다.</summary>
        public void Launch(ProjectileShot shot, Vector2 start, Vector2 dir)
        {
            if (_attackArt != null && _attackArt.IsFollowing(transform)) _attackArt.Stop();
            _attackArt = null;
            if (_baseVisual != null) _baseVisual.enabled = _baseVisualEnabled;
            _shot = shot;
            HitTarget = false;
            _flying = true;
            _dir = dir.normalized;
            _traveled = 0f;
            _rb.position = start;
            transform.position = start;
            transform.rotation = Quaternion.Euler(0f, 0f, MathUtil.AngleOf(_dir));
            if (shot.Source != null)
            {
                if (shot.Source.TryGetComponent(out BossBrain boss)) _bossHazards = boss.Hazards;
                else if (shot.Source.TryGetComponent(out EnemyBrain enemy)) _bossHazards = enemy.SummonerHazards;
            }
            _bossHazards?.AddProjectile(this);
            AnyLaunched?.Invoke(this);
            if (shot.FlightArt?.Prefab != null)
            {
                ApplyFlightArt(shot.FlightArt);
                return;
            }
            _attackArt = EnemyAttackFx.Projectile(this, shot.Source, shot.Element, _dir);
            if (_attackArt != null && _baseVisual != null) _baseVisual.enabled = false;
        }

        internal void ApplyFlightArt(FxSlot art, float scaleMultiplier = 1f)
        {
            if (art == null || art.Prefab == null) return;
            if (_attackArt != null && _attackArt.IsFollowing(transform)) _attackArt.Stop();
            _attackArt = FrameFx.Spawn(art, transform.position, transform.eulerAngles.z, transform,
                scaleMultiplier: scaleMultiplier, followRotation: true);
            if (_attackArt != null && _baseVisual != null) _baseVisual.enabled = false;
        }

        void FixedUpdate()
        {
            if (!_flying) return;

            // 유도: 대상 쪽으로 가고 싶은 각도를 재서, 이번 프레임에 허용된 각도만큼만 튼다
            if (_shot.HomingDegreesPerSecond > 0f && _shot.Target != null)
            {
                Vector2 want = (Vector2)_shot.Target.position - _rb.position;
                float maxStep = _shot.HomingDegreesPerSecond * Time.fixedDeltaTime;
                float turn = Mathf.Clamp(Vector2.SignedAngle(_dir, want), -maxStep, maxStep);
                _dir = MathUtil.Rotate(_dir, turn);
                transform.rotation = Quaternion.Euler(0f, 0f, MathUtil.AngleOf(_dir));
            }

            Vector2 step = _dir * (_shot.Speed * Time.fixedDeltaTime);
            // 벽 판정(D13-B): 이번 걸음에 갈 거리만큼 탄 크기의 원을 미리 쓸어 본다. 벽에 걸리면 그 자리에서 사라진다(빠른 탄도 벽을 건너뛰지 않는다)
            RaycastHit2D wall = Physics2D.CircleCast(_rb.position, _radius, _dir, step.magnitude, _shot.WallLayers);
            if (wall.collider != null)
            {
                EnemyMoveLog.BlockedShot(_shot.AttackName, _rb.position);
                Finish(wall.point);
                return;
            }
            _rb.MovePosition(_rb.position + step);
            _traveled += step.magnitude;
            if (_traveled >= _shot.MaxDistance) Finish();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!_flying) return;
            int bit = 1 << other.gameObject.layer;                 // 층 번호 → 비트. LayerMask와 &로 포함 여부를 본다
            if ((_shot.WallLayers.value & bit) != 0)
            {
                Finish(other.ClosestPoint(_rb.position));
                return;
            }
            if ((_shot.TargetLayers.value & bit) == 0) return;

            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;
            Vector2 contact = other.ClosestPoint(_rb.position);
            var damage = new DamageInfo
            {
                Amount = _shot.Damage,
                Element = _shot.Element,
                AttackName = _shot.AttackName,
                Source = _shot.Source,
            };
            if (_shot.BossEffect != BossPlayerEffect.None)
                PlayerBossEffects.Hit(target, damage, _shot.BossEffect, _shot.BossEffectSeconds, 0f);
            else
                target.TakeDamage(damage);
            if (!_flying) return;
            HitTarget = true;
            Finish(contact);
        }

        void OnDisable()
        {
            _bossHazards?.RemoveProjectile(this);
            _bossHazards = null;
            if (!_flying) return;
            _flying = false;
            if (_attackArt != null && _attackArt.IsFollowing(transform)) _attackArt.Stop();
            _attackArt = null;
            AnyFinished?.Invoke(this, null);
        }

        void Finish(Vector2? contact = null)
        {
            _flying = false;
            if (_shot.ImpactArt?.Prefab != null)
            {
                if (_attackArt != null && _attackArt.IsFollowing(transform)) _attackArt.Stop();
                if (contact.HasValue) FrameFx.Spawn(_shot.ImpactArt, contact.Value);
            }
            else EnemyAttackFx.ProjectileEnded(_attackArt, transform, _shot.Element, _rb.position);
            _attackArt = null;
            AnyFinished?.Invoke(this, _rb.position);
            ProjectilePool.Release(this);
        }
    }
}
