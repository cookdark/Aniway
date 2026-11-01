using UnityEngine;

namespace AniWay
{
    // 정식 HUD가 연결되기 전 사용하는 숫자 표시입니다. 게임 입력은 읽지 않습니다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerHealth))]
    public sealed class PlayerHealthDisplay : MonoBehaviour
    {
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private GUIStyle _textStyle;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _health == null) return;
            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label);
                _textStyle.fontStyle = FontStyle.Bold;
                _textStyle.normal.textColor = Color.white;
            }
            // 720픽셀 높이를 기준으로 글씨와 상자를 함께 키워 고해상도에서도 읽기 쉽게 합니다.
            float scale = Mathf.Max(1f, Screen.height / 720f);
            _textStyle.fontSize = Mathf.RoundToInt(36f * scale);
            GUI.Box(new Rect(16 * scale, 16 * scale, 400 * scale, 120 * scale), GUIContent.none);
            GUI.Label(new Rect(28 * scale, 22 * scale, 376 * scale, 48 * scale), $"HP {_health.Hp} / {_health.MaxHp}", _textStyle);
            string state = !_health.IsAlive ? "Down" : _movement.IsInvulnerable ? "Invulnerable" : "Ready";
            GUI.Label(new Rect(28 * scale, 72 * scale, 376 * scale, 48 * scale), state, _textStyle);
        }
    }
}
