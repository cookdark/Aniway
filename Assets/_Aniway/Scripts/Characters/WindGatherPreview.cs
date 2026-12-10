using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WindGatherSkill))]
    public sealed class WindGatherPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;
        private WindGatherSkill _skill;
        private float _hideAt;
        private void Awake() => _skill = GetComponent<WindGatherSkill>();
        private void OnEnable() { _skill.Performed += Show; Hide(); }
        private void OnDisable() { if (_skill != null) _skill.Performed -= Show; Hide(); }
        private void Show()
        {
            if (_outline == null || _skill.Data == null) return;
            _outline.useWorldSpace = true; _outline.loop = true; _outline.positionCount = 48;
            _outline.startColor = _outline.endColor = _skill.AreaColor(Element.Wind, new Color(0.35f, 0.75f, 1f));
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI * 2f / 48f;
                _outline.SetPosition(i, (Vector3)_skill.LastCenter + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * _skill.LastRadius);
            }
            _hideAt = Time.time + _skill.Data.PullDuration; _outline.enabled = true;
        }
        private void Update() { if (_outline != null && (!_skill.isActiveAndEnabled || Time.time >= _hideAt)) Hide(); }
        private void Hide() { if (_outline != null) _outline.enabled = false; }
    }
}
