using System.Collections.Generic;
using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerStatCalculator))]
    public sealed class RhinoChargeHits : MonoBehaviour
    {
        [SerializeField] private LayerMask _targetLayers;
        private readonly HashSet<IDamageable> _pathHits = new HashSet<IDamageable>();
        private readonly HashSet<IDamageable> _rooted = new HashSet<IDamageable>();
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[32];
        private DamageInfo _pathDamage;
        private int _slamDamage, _wallDamage;
        private float _radius, _wallRadius;
        public LayerMask TargetLayers => _targetLayers;
        internal event System.Action<Vector2> RootApplied;
        private PlayerSkillHitContext _skillHit;
        private PlayerStatCalculator _stats;
        private void Awake() => _stats = GetComponent<PlayerStatCalculator>();
        public void Begin(RhinoChargeData data, PlayerSkillHitContext skillHit = null)
        {
            _skillHit = skillHit;
            _pathHits.Clear(); _rooted.Clear();
            _pathDamage = new DamageInfo { Amount = _stats.CalculateSkillDamage(data.BaseDamage * data.PathMultiplier),
                Element = Element.Earth, AttackName = "대지 돌진 경로", Source = gameObject };
            // 벽 충돌 배율과 스킬 위력 버프는 곱하지 않고 증가분끼리 더합니다.
            _slamDamage = _stats.CalculateSkillDamage(data.BaseDamage * data.SlamMultiplier);
            _wallDamage = _stats.CalculateSkillDamage(data.BaseDamage * data.SlamMultiplier, data.WallDamageMultiplier);
            _radius = Mathf.Max(0f, data.SlamRadius); _wallRadius = Mathf.Max(0f, _radius + data.WallRadiusBonus);
        }
        public void Sweep(Vector2 from, Vector2 to, Vector2 size)
        {
            Vector2 offset = to - from;
            var filter = new ContactFilter2D(); filter.SetLayerMask(_targetLayers); filter.useTriggers = true;
            int count = Physics2D.BoxCast(from, size, 0f, offset.sqrMagnitude > 0.000001f ? offset.normalized : Vector2.right,
                filter, _castHits, offset.magnitude);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = _castHits[i];
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target == null || !_pathHits.Add(target)) continue;
                Vector2 contact = hit.fraction > 0f ? hit.point : hit.collider.ClosestPoint(from);
                if (Deal(target, _pathDamage))
                    StatusFx.Play(StatusFxKind.Knockback, contact, 1.28f, 0.9f, angle: MathUtil.AngleOf(-offset));
            }
        }
        public float Slam(Vector2 center, bool wall)
        {
            float radius = wall ? _wallRadius : _radius;
            var damage = _pathDamage; damage.Amount = wall ? _wallDamage : _slamDamage; damage.AttackName = "대지 돌진 내려찍기";
            HitScan.Circle(center, radius, _targetLayers, _targets);
            int hits = 0;
            foreach (var target in _targets)
                if (Deal(target, damage)) hits++;
            if (hits >= 3) AchievementRun.Record(gameObject, AchievementId.RhinoSlam);
            return radius;
        }
        private bool Deal(IDamageable target, DamageInfo info)
        {
            if (target is UnityEngine.Object obj && obj == null) return false;
            if (!target.IsAlive) return false;
            bool preparing = PlayerSkillHitContext.IsTelegraphing(target);
            if (!PlayerSkillHitContext.Deal(_skillHit, target, info)) return false;
            if (!target.IsAlive) return true;
            if (_rooted.Add(target) && target is Component component)
            {
                var receiver = component.GetComponentInParent<IStatusReceiver>();
                var combat = component.GetComponentInParent<ICombatState>();
                if (receiver != null && receiver.ApplyStatus(new StatusRequest { Effect = StatusEffect.Root, Source = gameObject })
                    && combat?.IsBoss != true)
                    RootApplied?.Invoke(target.Position);
            }
            // 경로와 내려찍기에 모두 맞아도 추가 속성은 이번 스킬에서 한 번만 적용합니다.
            if (_skillHit != null) _skillHit.Apply(target, transform.position, preparing);
            return true;
        }
    }
}
