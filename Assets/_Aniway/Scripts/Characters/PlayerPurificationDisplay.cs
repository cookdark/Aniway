using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(210)]
    [RequireComponent(typeof(PlayerPurification), typeof(PlayerFoodPouch))]
    public sealed class PlayerPurificationDisplay : MonoBehaviour
    {
        [SerializeField] private LineRenderer _targetLine;
        [SerializeField] private bool _showTrialHud = true;
        private PlayerPurification _purification;
        private PlayerFoodPouch _pouch;
        private PlayerInputReader _input;
        private BossPurifyChannel _bossChannel;
        private Transform _bossTarget;
        private Material _linkMaterial;
        private static readonly int LinkLength = Shader.PropertyToID("_LinkLength");
        private static readonly int LinkWidth = Shader.PropertyToID("_LinkWidth");

        private void Awake()
        {
            _purification = GetComponent<PlayerPurification>();
            _pouch = GetComponent<PlayerFoodPouch>();
            _input = GetComponent<PlayerInputReader>();

            if (_targetLine == null) return;
            _targetLine.enabled = false;
            Shader shader = Resources.Load<Shader>("PurificationLink");
            if (shader == null) return;
            _linkMaterial = new Material(shader) { name = "Purification Link" };
            _targetLine.sharedMaterial = _linkMaterial;
            _targetLine.widthMultiplier = 0.34f;
            _targetLine.textureMode = LineTextureMode.Stretch;
            _targetLine.positionCount = 2;
            _targetLine.useWorldSpace = true;
            _linkMaterial.SetFloat(LinkWidth, _targetLine.widthMultiplier);
        }

        private void LateUpdate()
        {
            if (_targetLine == null || _linkMaterial == null) return;
            EnemyHealth enemy = _purification.Target;
            Transform target = _purification.IsChanneling && enemy != null && enemy.IsAlive
                ? enemy.transform
                : _bossChannel != null && _bossChannel.IsChanneling ? _bossTarget : null;
            _targetLine.enabled = target != null;
            if (!_targetLine.enabled) return;

            Vector3 start = transform.position;
            Vector3 end = target.position;
            _targetLine.SetPosition(0, start);
            _targetLine.SetPosition(1, end);
            _linkMaterial.SetFloat(LinkLength, Vector3.Distance(start, end));
        }

        internal void ShowBossLink(BossPurifyChannel source, Transform target)
        {
            _bossChannel = source;
            _bossTarget = target;
        }

        internal void HideBossLink(BossPurifyChannel source)
        {
            if (_bossChannel != source) return;
            _bossChannel = null;
            _bossTarget = null;
            if (_targetLine != null) _targetLine.enabled = false;
        }

        private void OnDisable()
        {
            _bossChannel = null;
            _bossTarget = null;
            if (_targetLine != null) _targetLine.enabled = false;
        }

        private void OnDestroy()
        {
            if (_linkMaterial != null) Destroy(_linkMaterial);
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
