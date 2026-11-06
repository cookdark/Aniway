using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class RemainingSkillPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _area;
        [SerializeField] private LineRenderer _shieldRing;
        private RhinoChargeSkill _rhino;
        private PlatypusPulseSkill _pulse;
        private PlayerShield _shield;
        private TurtleShieldBurst _burst;
        private RhinoImpactTrait _impact;
        private PlayerTraits _traits;
        private float _hideAt;
        private void Awake()
        {
            _rhino = GetComponent<RhinoChargeSkill>();
            _pulse = GetComponent<PlatypusPulseSkill>();
            _shield = GetComponent<PlayerShield>();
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
            if (_shieldRing != null)
            {
                _shieldRing.enabled = _shield != null && _shield.Total > 0;
                if (_shieldRing.enabled) Circle(_shieldRing, Vector2.zero, 0.65f, false);
            }
        }
        private void Circle(LineRenderer line, Vector2 center, float radius, bool world)
        {
            line.useWorldSpace = world; line.loop = true; line.positionCount = 48;
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; line.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius); }
        }
        private void Hide() { if (_area != null) _area.enabled = false; if (_shieldRing != null) _shieldRing.enabled = false; }
    }
}
