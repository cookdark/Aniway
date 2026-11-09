using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RoadrunnerBasicAttack), typeof(PlayerMovement))]
    public sealed class RoadrunnerAttackPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;
        [SerializeField, Min(0.01f)] private float _normalLineWidth = 0.06f;
        [SerializeField, Min(0.01f)] private float _finisherLineWidth = 0.12f;

        private RoadrunnerBasicAttack _attack;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private float _hideTime;

        private void Awake()
        {
            _attack = GetComponent<RoadrunnerBasicAttack>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            if (_outline == null)
            {
                Debug.LogError("RoadrunnerAttackPreview: 찌르기 표시용 LineRenderer를 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_outline == null) return;
            _attack.AttackPerformed += Show;
            _movement.MotionStarted += HideForMotion;
            if (_party != null) _party.Swapped += HideForSwap;
            _outline.useWorldSpace = false;
            _outline.loop = false;
            Hide();
        }

        private void Show()
        {
            if (!_attack.isActiveAndEnabled || _attack.Data == null) return;
            Vector3 origin = _outline.transform.InverseTransformPoint(_movement.VisualAttackOrigin);
            Vector3 offset = (Vector3)(_attack.LastAttackDirection * _attack.LastAttackRange);
            _outline.positionCount = 2;
            _outline.SetPosition(0, origin);
            _outline.SetPosition(1, origin + _outline.transform.InverseTransformVector(offset));
            bool finisher = _attack.LastAttackIsFinisher;
            Color color = finisher ? Color.white :
                (_party != null && _party.CurrentState != null ? _party.CurrentState.Data.BodyColor : Color.cyan);
            _outline.startColor = _outline.endColor = color;
            _outline.widthMultiplier = finisher ? _finisherLineWidth : _normalLineWidth;
            _hideTime = Time.time + Mathf.Max(0.01f,
                finisher ? _attack.Data.FinisherPreviewDuration : _attack.Data.PreviewDuration);
            _outline.enabled = true;
        }

        private void Update()
        {
            if (_outline != null && (!_attack.isActiveAndEnabled || Time.time >= _hideTime)) Hide();
        }

        private void Hide()
        {
            if (_outline != null) _outline.enabled = false;
        }

        private void HideForMotion(MonoBehaviour owner) => Hide();
        private void HideForSwap(int previous, int current, bool automatic) => Hide();

        private void OnDisable()
        {
            if (_attack != null) _attack.AttackPerformed -= Show;
            if (_movement != null) _movement.MotionStarted -= HideForMotion;
            if (_party != null) _party.Swapped -= HideForSwap;
            Hide();
        }
    }
}
