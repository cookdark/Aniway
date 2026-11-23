using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(90)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CobraShotSkill))]
    public sealed class CobraShotPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;
        private CobraShotSkill _skill;
        private PlayerMovement _movement;
        private void Awake()
        {
            _skill = GetComponent<CobraShotSkill>();
            _movement = GetComponent<PlayerMovement>();
        }
        private void LateUpdate()
        {
            if (_outline == null) return;
            _outline.enabled = _skill.isActiveAndEnabled && _skill.IsBusy;
            if (!_outline.enabled) return;
            _outline.useWorldSpace = false; _outline.loop = false; _outline.positionCount = 2;
            Vector3 origin = _outline.transform.InverseTransformPoint(_movement.VisualAttackOrigin);
            _outline.SetPosition(0, origin);
            _outline.SetPosition(1, origin + _outline.transform.InverseTransformVector(_skill.PreparationDirection));
            _outline.startColor = _outline.endColor = _skill.AreaColor(Element.Poison, new Color(0.35f, 0.9f, 0.38f));
        }
        private void OnDisable() { if (_outline != null) _outline.enabled = false; }
    }
}
