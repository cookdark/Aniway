using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(130)]
    [RequireComponent(typeof(PlayerPurification), typeof(PlayerFoodPouch))]
    public sealed class PlayerPurificationDisplay : MonoBehaviour
    {
        [SerializeField] private LineRenderer _targetLine;
        [SerializeField] private bool _showTrialHud = true;
        private PlayerPurification _purification;
        private PlayerFoodPouch _pouch;
        private PlayerInputReader _input;

        private void Awake()
        {
            _purification = GetComponent<PlayerPurification>();
            _pouch = GetComponent<PlayerFoodPouch>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void LateUpdate()
        {
            if (_targetLine == null) return;
            EnemyHealth target = _purification.Target;
            _targetLine.enabled = _purification.IsChanneling && target != null && target.IsAlive;
            if (!_targetLine.enabled) return;
            _targetLine.SetPosition(0, transform.position);
            _targetLine.SetPosition(1, target.transform.position);
        }

        private void OnDisable()
        {
            if (_targetLine != null) _targetLine.enabled = false;
        }

        private void OnGUI()
        {
            if (!_showTrialHud || Event.current.type != EventType.Repaint) return;
            float scale = DebugGui.Scale;
            string food = DebugGui.English ? "Food (F)" : "음식 (F)";
            DebugGui.Text(new Rect(20f * scale, 365f * scale, 250f * scale, 30f * scale),
                $"{food} {_pouch.Count}/{_pouch.Capacity}", Color.white, 20, TextAnchor.UpperLeft);
            DebugGui.Text(new Rect(290f * scale, 365f * scale, 400f * scale, 30f * scale),
                DebugGui.English ? $"Purify (hold {_input.KeyName("Player/Purify")})" : $"정화 ({_input.KeyName("Player/Purify")} 유지)", Color.white, 20, TextAnchor.UpperLeft);
            if (!_purification.IsChanneling) return;

            var bar = new Rect(Screen.width / 2f - 125f * scale, Screen.height * 0.8f, 250f * scale, 16f * scale);
            DebugGui.Box(bar, Color.black);
            var fill = new Rect(bar.x, bar.y, bar.width * _purification.Progress, bar.height);
            DebugGui.Box(fill, Color.cyan);
            DebugGui.TextAt(new Vector2(bar.center.x, bar.y - 14f * scale),
                DebugGui.English ? "Purifying" : "정화 중", Color.white, 20);
        }
    }
}
