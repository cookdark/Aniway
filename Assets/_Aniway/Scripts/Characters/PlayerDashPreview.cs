using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerDash))]
    public sealed class PlayerDashPreview : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private Color _dashColor = new Color(0.4f, 0.9f, 1f, 1f);

        private PlayerDash _dash;
        private Color _normalColor;
        private PlayerPartyController _party;
        private Color NormalColor => _party != null && _party.CurrentState != null
            ? _party.CurrentState.Data.BodyColor : _normalColor;

        private void Awake()
        {
            _dash = GetComponent<PlayerDash>();
            _party = GetComponent<PlayerPartyController>();
            if (_bodyRenderer == null)
            {
                Debug.LogError("PlayerDashPreview: 몸체 SpriteRenderer를 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _normalColor = _bodyRenderer.color;
        }

        private void LateUpdate()
        {
            // 움직임을 확인하는 임시 표시입니다. 실제 피해 차단 처리는 별도로 연결합니다.
            _bodyRenderer.color = _dash.IsDashing ? _dashColor : NormalColor;
        }

        private void OnDisable()
        {
            if (_bodyRenderer != null) _bodyRenderer.color = NormalColor;
        }
    }
}
