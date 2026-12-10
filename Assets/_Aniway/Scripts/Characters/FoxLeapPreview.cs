using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(175)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FoxLeapSkill))]
    public sealed class FoxLeapPreview : MonoBehaviour
    {
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private LineRenderer _landingOutline;

        private const int CircleSegments = 48;
        private FoxLeapSkill _skill;
        private Vector3 _restPosition;
        private float _hideTime;

        private void Awake()
        {
            _skill = GetComponent<FoxLeapSkill>();
            if (_visualRoot == null || _landingOutline == null)
            {
                Debug.LogError("FoxLeapPreview: 그림 부모와 착지 범위 LineRenderer를 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _restPosition = _visualRoot.localPosition;
            _landingOutline.useWorldSpace = true;
        }

        private void OnEnable()
        {
            _skill.LeapStarted += HideLanding;
            _skill.LeapEnded += ResetVisual;
            _skill.Landed += ShowLanding;
            _landingOutline.enabled = false;
        }

        private void LateUpdate()
        {
            if (_skill.IsLeaping)
            {
                float progress = Mathf.Clamp01((Time.time - _skill.LeapStartedAt) / _skill.LastLeapDuration);
                float height = Mathf.Sin(progress * Mathf.PI) * Mathf.Max(0f, _skill.Data.VisualHeight);
                _visualRoot.localPosition = _restPosition + Vector3.up * height;
            }
            if (_landingOutline.enabled && Time.time >= _hideTime) _landingOutline.enabled = false;
        }

        public void Clear()
        {
            ResetVisual();
            if (_landingOutline != null) _landingOutline.enabled = false;
        }

        private void HideLanding()
        {
            _landingOutline.enabled = false;
        }

        private void ResetVisual()
        {
            if (_visualRoot != null) _visualRoot.localPosition = _restPosition;
        }

        private void ShowLanding()
        {
            ResetVisual();
            Vector3 center = _skill.LastLandingPosition;
            _landingOutline.positionCount = CircleSegments;
            _landingOutline.loop = true;
            for (int i = 0; i < CircleSegments; i++)
            {
                float radians = 2f * Mathf.PI * i / CircleSegments;
                _landingOutline.SetPosition(i, center + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * _skill.LastLandingRadius);
            }
            _landingOutline.startColor = _landingOutline.endColor =
                _skill.AreaColor(Element.Fire, _landingOutline.startColor);
            _landingOutline.enabled = true;
            _hideTime = Time.time + Mathf.Max(0.01f, _skill.Data.LandingPreviewDuration);
        }

        private void OnDisable()
        {
            if (_skill != null)
            {
                _skill.LeapStarted -= HideLanding;
                _skill.LeapEnded -= ResetVisual;
                _skill.Landed -= ShowLanding;
            }
            ResetVisual();
            if (_landingOutline != null) _landingOutline.enabled = false;
        }
    }
}
