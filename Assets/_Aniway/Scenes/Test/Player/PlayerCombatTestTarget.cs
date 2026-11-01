using UnityEngine;

namespace AniWay
{
    // 개인 시험 씬 전용 표적입니다. 팀원의 실제 적 구현을 대신하지 않습니다.
    public sealed class PlayerCombatTestTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerHealthData _healthData;
        private int _hp;
        private GUIStyle _textStyle;
        public int Hp => _hp;
        public bool IsAlive => _hp > 0;
        public Vector2 Position => transform.position;

        private void Awake()
        {
            _hp = _healthData.MaxHp;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0) return false;
            _hp = Mathf.Max(0, _hp - info.Amount);
            return true;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Camera.main == null) return;
            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label);
                _textStyle.alignment = TextAnchor.MiddleCenter;
                _textStyle.fontStyle = FontStyle.Bold;
                _textStyle.normal.textColor = new Color(1f, 0.95f, 0.5f);
            }
            float scale = Mathf.Max(1f, Screen.height / 720f);
            _textStyle.fontSize = Mathf.RoundToInt(28f * scale);
            Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 0.6f);
            if (screen.z <= 0f) return;
            // 표적 위에 여백과 배경을 두어 몸체나 격자에 글씨가 묻히지 않게 합니다.
            var rect = new Rect(screen.x - 130 * scale, Screen.height - screen.y - 24 * scale, 260 * scale, 44 * scale);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(rect, $"Target HP {_hp}", _textStyle);
        }
    }
}
