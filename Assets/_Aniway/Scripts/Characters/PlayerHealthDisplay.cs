using UnityEngine;

namespace AniWay
{
    // 적 담당의 시험 화면 도구를 재사용하고, 실제 플레이어의 상태만 읽습니다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerDash))]
    public sealed class PlayerHealthDisplay : MonoBehaviour
    {
        private PlayerHealth _health;
        private PlayerDash _dash;
        private PlayerMovement _movement;
        private PlayerInputReader _input;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _dash = GetComponent<PlayerDash>();
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _health == null || _dash == null) return;

            // 팀원 시험 대역과 같은 HP 막대·글자·그림자를 사용합니다.
            float scale = DebugGui.Scale;
            bool english = DebugGui.English;
            var bar = new Rect(20f * scale, 20f * scale, 280f * scale, 18f * scale);
            DebugGui.Box(bar, new Color(0f, 0f, 0f, 0.65f));
            Rect fill = bar;
            fill.width *= Mathf.Clamp01((float)_health.Hp / _health.MaxHp);
            DebugGui.Box(fill, new Color(0.4f, 0.95f, 0.5f));

            string hp = english
                ? $"Player HP {_health.Hp}/{_health.MaxHp}"
                : $"플레이어 HP {_health.Hp}/{_health.MaxHp}";
            DebugGui.Text(new Rect(bar.x, bar.yMax + 4f * scale, 600f * scale, 30f * scale),
                hp, Color.white, 20, TextAnchor.UpperLeft);
            DebugGui.Text(new Rect(bar.x, bar.yMax + 32f * scale, 900f * scale, 30f * scale),
                DashText(english), new Color(0.6f, 0.92f, 1f), 18, TextAnchor.UpperLeft);
        }

        private string DashText(bool english)
        {
            // 실제 몸체에는 시험 대역의 R 되살리기가 없으므로 그 안내를 넣지 않습니다.
            if (!_health.IsAlive) return english ? "Down - restart Play Mode" : "쓰러짐 - Play를 다시 시작";
            if (_dash.IsDashing) return english ? "Dashing (invulnerable)" : "대시 중(무적)";

            float remaining = _dash.CooldownRemaining;
            string text = remaining > 0f
                ? (english ? $"Dash in {remaining:0.0}s" : $"대시 {remaining:0.0}초 뒤")
                : (english ? $"Dash ready ({_input.KeyName("Player/Dash")})" : $"대시 준비({_input.KeyName("Player/Dash")})");

            // 도약 무적 중에도 대시 재사용 대기는 계속 표시합니다.
            if (_movement != null && _health.IsInvulnerable)
                text += english ? " · Invulnerable" : " · 무적";
            return text;
        }
    }
}
