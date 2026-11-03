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
        private void Awake() => _skill = GetComponent<CobraShotSkill>();
        private void LateUpdate()
        {
            if (_outline == null) return;
            _outline.enabled = _skill.isActiveAndEnabled && _skill.IsBusy;
            if (!_outline.enabled) return;
            _outline.useWorldSpace = false; _outline.loop = false; _outline.positionCount = 2;
            Vector3 origin = _outline.transform.InverseTransformPoint(transform.position);
            _outline.SetPosition(0, origin);
            _outline.SetPosition(1, origin + _outline.transform.InverseTransformVector(_skill.PreparationDirection));
            _outline.startColor = _outline.endColor = new Color(0.8f, 0.4f, 1f);
        }
        private void OnDisable() { if (_outline != null) _outline.enabled = false; }
    }
}
