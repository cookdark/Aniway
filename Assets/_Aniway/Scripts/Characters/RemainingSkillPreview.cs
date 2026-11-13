using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class RemainingSkillPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _area, _shieldRing;
        private PlayerShield _shield;
        private TurtleShieldSkill _turtle;
        private PlayerMovement _movement;
        private RhinoChargeSkill _rhino;
        private PlatypusPulseSkill _pulse;
        private TurtleShieldBurst _burst;
        private RhinoImpactTrait _impact;
        private PlayerTraits _traits;
        private float _hideAt;
        private bool _hasTurtleShieldArt;
        private void Awake()
        {
            _shield = GetComponent<PlayerShield>();
            _hasTurtleShieldArt = AnimalFxData.Load()?.TurtleShieldCreate?.Prefab != null;
            _turtle = GetComponent<TurtleShieldSkill>();
            _movement = GetComponent<PlayerMovement>();
            if (_shieldRing != null) Circle(_shieldRing, Vector2.zero, .65f, false);
            _rhino = GetComponent<RhinoChargeSkill>();
            _pulse = GetComponent<PlatypusPulseSkill>();
            _burst = GetComponent<TurtleShieldBurst>();
            _impact = GetComponent<RhinoImpactTrait>();
            _traits = GetComponent<PlayerTraits>();
        }
        private void OnEnable()
        {
            _rhino.Slammed += ShowSlam;
            _pulse.Performed += ShowPulse;
            if (_burst != null) _burst.BurstPerformed += ShowBurst;
            if (_impact != null) _impact.ImpactTriggered += ShowImpact;
            Hide();
        }
        private void OnDisable()
        {
            if (_rhino != null) _rhino.Slammed -= ShowSlam;
            if (_pulse != null) _pulse.Performed -= ShowPulse;
            if (_burst != null) _burst.BurstPerformed -= ShowBurst;
            if (_impact != null) _impact.ImpactTriggered -= ShowImpact;
            Hide();
        }
        private void ShowBurst() => Show(_burst.LastCenter, _burst.LastRadius, new Color(0.4f, 0.7f, 1f), _burst.LastPreviewDuration);
        private void ShowImpact() => Show(_impact.LastImpactPosition, _traits.Data.ImpactRadius,
            new Color(0.95f, 0.7f, 0.4f), _traits.Data.ImpactPreviewDuration);
        private void ShowSlam() => Show(_rhino.LastSlamPosition, _rhino.LastSlamRadius, new Color(0.85f, 0.65f, 0.35f), _rhino.Data.PreviewDuration);
        private void ShowPulse() => Show(_pulse.LastCenter, _pulse.LastRadius, new Color(1f, 0.9f, 0.2f), _pulse.Data.PreviewDuration);
        private void Show(Vector2 center, float radius, Color color, float duration)
        {
            if (_area == null) return;
            Circle(_area, center, radius, true); _area.startColor = _area.endColor = color;
            _hideAt = Time.time + duration; _area.enabled = true;
        }
        private void Update()
        {
            if (_area != null && Time.time >= _hideAt) _area.enabled = false;
        }
        private void LateUpdate()
        {
            if (_shieldRing == null) return;
            bool visible = _shield != null && _turtle != null && _movement != null && _shield.HasShieldFrom(_turtle);
            _shieldRing.enabled = visible && !_hasTurtleShieldArt;
            if (!visible) return;

            // 발밑 원점 대신 보간된 몸 중앙을 따라갑니다.
            Vector2 center = _movement.VisualAttackOrigin;
            _shieldRing.transform.position = new Vector3(center.x, center.y, _shieldRing.transform.position.z);
        }

        private void Circle(LineRenderer line, Vector2 center, float radius, bool world)
        {
            line.useWorldSpace = world; line.loop = true; line.positionCount = 48;
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; line.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius); }
        }
        private void Hide()
        {
            if (_area != null) _area.enabled = false;
            if (_shieldRing != null) _shieldRing.enabled = false;
        }
    }
}
